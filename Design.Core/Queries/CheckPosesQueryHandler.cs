using System.Globalization;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0215 (phase K28 step 2, TASK-0524): the pair check of a sequence of poses, in one query. Step 1 of K28 sent one proposal for
// each pose to the preview of a fork. On the SIXpack that path took about 20 s for one pose, and almost each pair that it gave
// was at the bound of work of the preview before the pose, so it gave no answer. This query places the bodies in memory through
// the joint tree, keeps the solid of each body that a pose does not move, and checks only the pairs that are near. Each placement uses + - * / and sqrt only, as the placements
// of SetJointValue, so each platform gives the same answer, and the query writes nothing to the log.
public sealed class CheckPosesQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "CheckPoses";
    public int SchemaVersion => 1;

    // Item 3: the margin by default, in millimetres.
    public const double DefaultMargin = 1;

    // Item 4: the most poses of one query, a cycle of a gait. One pose of the SIXpack took about 40 s, and the query holds the
    // session for each pose that it checks (R-0095).
    public const int PoseLimit = 20;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["poses"] = new("string", Required: true),
            ["bodyIds"] = new("string"),
            ["intendedPairs"] = new("string"),
            ["margin"] = new("number", Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["poses"] = new("array"),
            ["margin"] = new("number", Unit: UnitKinds.Length),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckPosesQuery
    {
        QueryId = input.QueryId,
        Poses = (string)input.Parameters["poses"]!,
        BodyIds = input.Parameters.GetValueOrDefault("bodyIds") as string,
        IntendedPairs = input.Parameters.GetValueOrDefault("intendedPairs") as string,
        Margin = input.Parameters.GetValueOrDefault("margin") as double?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => SplitQuery.Whole(this, query, document, backend, ct);

    // ADR-0276 item 4 (P0.248, TASK-0616; finding E275): the part in the serial section reads the poses, the list of the bodies,
    // the pairs, the placements of each pose and the solid or the triangles of each body at each placement that it takes. A
    // body at the placement that it had at its last part keeps that part. The joins of the tiles and the tests of the pairs come
    // after the section, in Rest. A refusal of a part stops the first part, and Rest gives it at its place in the order.
    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        var check = (CheckPosesQuery)query;
        var margin = check.Margin ?? DefaultMargin;
        if (!(margin >= 0 && double.IsFinite(margin)))
            return Refused(DiagnosticCodes.CheckPoseInvalid, $"The margin of a pose check is a finite length of zero or more, and the query gives {margin} (ADR-0215 item 3).");
        var (poses, poseError) = Parse(document, check.Poses);
        if (poses is null)
            return Refused(poseError!);
        var (ids, listError) = CheckInterferenceQueryHandler.BodyList(document, check.BodyIds);
        if (ids is null)
            return Refused(listError!);
        var (intended, pairError) = CheckInterferenceQueryHandler.Intended(check.IntendedPairs, ids);
        if (intended is null)
            return Refused(pairError!);
        // ADR-0239 item 4 (phase P11e, TASK-0552): a joint pair is checked as each other pair; only the pairs of IntendedPairs are not.
        var joined = CheckInterferenceQueryHandler.Joined(document, ids);

        var records = document.Bodies.ToDictionary(body => body.Handle.Id);
        var plan = new List<List<Item>>(poses.Count);
        var leftOut = new List<(IReadOnlyList<Guid> Waiting, IReadOnlyList<Guid> Transmissions)>(poses.Count);
        var last = new Dictionary<Guid, (BodyPlacement Placement, CheckInterferenceQueryHandler.Part Part)>();
        for (var index = 0; index < poses.Count; index++)
        {
            ct.ThrowIfCancellationRequested();
            var placed = Place(document, poses[index]);
            leftOut.Add((JointTree.WaitingAt(document, placed.Keys.ToHashSet(), asOnePiece: false), JointTree.TransmissionsLeftOut(document, poses[index].Select(item => item.Joint.Id).ToHashSet())));
            var items = new List<Item>(ids.Count);
            plan.Add(items);
            foreach (var id in ids)
            {
                var placement = placed.TryGetValue(id, out var at) ? at : Placements.Of(records[id]);
                if (last.TryGetValue(id, out var kept) && kept.Placement == placement)
                {
                    items.Add(new Item(id, placement, kept.Part, null));
                    continue;
                }

                var record = records[id] with { Placement = Placements.Stored(placement) };
                var (part, error) = CheckInterferenceQueryHandler.Prepare(document, backend, record);
                items.Add(new Item(id, placement, part, error));
                if (part is null)
                    return token => Rest(plan, leftOut, intended, joined, margin, check.WorkLimit, token);
                last[id] = (placement, part);
            }
        }

        var workLimit = check.WorkLimit;
        return token => Rest(plan, leftOut, intended, joined, margin, workLimit, token);
    }

    // ADR-0276 item 4: one body of one pose in the plan of Begin: its placement, and its part at that placement, or the refusal
    // of the part.
    private sealed record Item(Guid Id, BodyPlacement Placement, CheckInterferenceQueryHandler.Part? Part, ErrorDetail? Error);

    // ADR-0276 item 4: the part after the section. It reads the copy that Begin made, and no Document and no backend.
    private static QueryHandlerResult Rest(List<List<Item>> plan, List<(IReadOnlyList<Guid> Waiting, IReadOnlyList<Guid> Transmissions)> leftOut, HashSet<(Guid, Guid)> intended, HashSet<(Guid, Guid)> joined, double margin, long workLimit, CancellationToken ct)
    {
        var gap = Rational.FromDouble(margin);
        // Item 2: the solid of each body at its last placement. A body that the next pose does not move keeps it, with the test of
        // its shells, so a pose pays only for the bodies that it moves.
        var cache = new Dictionary<Guid, (BodyPlacement Placement, CheckInterferenceQueryHandler.Body Body)>();
        var answers = new List<PoseCheck>(plan.Count);
        for (var index = 0; index < plan.Count; index++)
        {
            ct.ThrowIfCancellationRequested();
            var limit = Math.Max(0L, Math.Min(CheckInterferenceQueryHandler.WorkLimit, workLimit));
            var (used, limited) = (0L, new List<PairIds>());
            var bodies = new List<CheckInterferenceQueryHandler.Body?>(plan[index].Count);
            foreach (var (id, placement, part, partError) in plan[index])
            {
                if (cache.TryGetValue(id, out var kept) && kept.Placement == placement)
                {
                    bodies.Add(kept.Body);
                    continue;
                }

                if (part is null)
                    return QueryHandlerResult.Failure(partError!);
                if (part.Pieces > CheckInterferenceQueryHandler.PieceLimit)
                    return QueryHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.CheckWorkLimit, $"The body '{id}' holds {part.Pieces} pieces, above the limit of {CheckInterferenceQueryHandler.PieceLimit} (ADR-0215 item 4)."));
                var (body, bodyError) = CheckInterferenceQueryHandler.Resolve(part, ct);
                if (body is null)
                    return QueryHandlerResult.Failure(bodyError!);
                var work = new NearestPoints.WorkCount(limit);
                var crossing = CheckInterferenceQueryHandler.Crossing(body, work, ct);
                used += work.Used;
                if (crossing is { Code: not DiagnosticCodes.CheckWorkLimit })
                    return QueryHandlerResult.Failure(crossing);
                if (crossing is not null)
                {
                    limited.Add(new PairIds(id, id));
                    bodies.Add(null);
                    continue;
                }

                cache[id] = (placement, body);
                bodies.Add(body);
            }

            var answer = Pose(index, bodies, intended, joined, gap, margin, limit, used, limited, ct);
            var (waiting, transmissions) = leftOut[index];
            answers.Add(waiting.Count + transmissions.Count == 0 ? answer : answer with
            {
                State = answer.State == Checked ? Verdicts.Token(Verdict.NotVerified) : answer.State,
                WaitingJoints = waiting.Count > 0 ? waiting : null,
                Transmissions = transmissions.Count > 0 ? transmissions : null,
            });
        }

        return QueryHandlerResult.Success(new PosesInfo(answers, margin));
    }

    // Items 3 to 5: the pairs of one pose, each pair once in the order of the bodies. An intended pair is not checked. A pair whose
    // boxes are apart by more than the margin on one axis is clear, because its gap is at least that distance. Item 4: each pair
    // has the limit of one check; a pair above it has no answer, and the pose goes on with the next pair. A body whose shells
    // passed the limit (null) gives no pair.
    private static PoseCheck Pose(int index, List<CheckInterferenceQueryHandler.Body?> bodies, HashSet<(Guid, Guid)> intended, HashSet<(Guid, Guid)> joined, Rational gap, double margin, long limit, long used, List<PairIds> limited, CancellationToken ct)
    {
        var (faults, near) = (new List<PairCheck>(), new List<PairCheck>());
        PairCheck? closest = null;
        var (clear, skipped, checkedPairs) = (0, 0, 0);
        for (var i = 0; i < bodies.Count; i++)
        {
            for (var j = i + 1; j < bodies.Count; j++)
            {
                ct.ThrowIfCancellationRequested();
                if (bodies[i] is not { } a || bodies[j] is not { } b)
                    continue;
                if (intended.Contains(CheckInterferenceQueryHandler.Key(a.Id, b.Id)))
                {
                    skipped++;
                    continue;
                }

                if (Apart(a.Low.X, a.High.X, b.Low.X, b.High.X, gap) || Apart(a.Low.Y, a.High.Y, b.Low.Y, b.High.Y, gap) || Apart(a.Low.Z, a.High.Z, b.Low.Z, b.High.Z, gap))
                {
                    clear++;
                    continue;
                }

                var work = new NearestPoints.WorkCount(limit);
                var pair = CheckInterferenceQueryHandler.Check(a, b, intended: false, joined.Contains(CheckInterferenceQueryHandler.Key(a.Id, b.Id)), work, ct);
                used += work.Used;
                if (pair is null)
                {
                    limited.Add(new PairIds(a.Id, b.Id));
                    continue;
                }

                checkedPairs++;
                if (pair.Fault)
                {
                    faults.Add(pair);
                    continue;
                }

                if (pair.Gap <= margin)
                    near.Add(pair);
                if (closest is null || pair.Gap < closest.Gap)
                    closest = pair;
            }
        }

        return new PoseCheck(index, limited.Count == 0 ? Checked : Limit, faults, near, closest, clear, skipped, checkedPairs, used, limited);
    }

    private const string Checked = "checked";
    private const string Limit = "limit";

    // True when the interval [lowB, highB] begins more than gap after the end of [lowA, highA], or the reverse.
    private static bool Apart(Rational lowA, Rational highA, Rational lowB, Rational highB, Rational gap)
        => lowB - highA > gap || lowA - highB > gap;

    // Item 2: the placement of each body that the values of one pose move. Each value takes the placement of the parent of its
    // joint as the pose has it, so the order of the values does not change the result: a value of a joint above another one moves
    // the whole subtree again with the values of the pose.
    internal static Dictionary<Guid, BodyPlacement> Place(Document document, IReadOnlyList<(JointRecord Joint, JointValue Value)> pose)
    {
        var joints = document.Joints.ToList();
        foreach (var (joint, value) in pose)
            joints[joints.FindIndex(other => other.Id == joint.Id)] = joint with { Value = value };
        var placed = new Dictionary<Guid, BodyPlacement>();
        var records = document.Bodies.ToDictionary(body => body.Handle.Id);
        foreach (var (joint, _) in pose)
        {
            var changed = joints.First(other => other.Id == joint.Id);
            if (changed.State != JointRecord.Tight || !records.TryGetValue(changed.ParentBodyId, out var parent) || !records.ContainsKey(changed.ChildBodyId))
                continue;
            var at = JointTree.Child(placed.TryGetValue(parent.Handle.Id, out var moved) ? moved : Placements.Of(parent), changed);
            placed[changed.ChildBodyId] = at;
            foreach (var (body, placement) in JointTree.Subtree(document, joints, changed.ChildBodyId, at))
                placed[body.Handle.Id] = placement;
        }

        return placed;
    }

    // Item 1: the text of the poses. Each value is checked as SetJointValue checks it: the joint exists and is not fixed, the value
    // has the form of the kind of the joint, and it is inside the limits of the joint.
    internal static (List<IReadOnlyList<(JointRecord Joint, JointValue Value)>>? Poses, ErrorDetail? Error) Parse(Document document, string? text)
    {
        if (text is null)
            return (null, Invalid("The query gives no poses (ADR-0215 item 1)."));
        var items = text.Split('|');
        if (items.Length > PoseLimit)
            return (null, Invalid($"The query gives {items.Length} poses, above the limit of {PoseLimit} (ADR-0215 item 4)."));
        var poses = new List<IReadOnlyList<(JointRecord Joint, JointValue Value)>>(items.Length);
        for (var index = 0; index < items.Length; index++)
        {
            var values = new List<(JointRecord Joint, JointValue Value)>();
            foreach (var item in items[index].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var fields = item.Split(':');
                if (!Guid.TryParse(fields[0], out var id))
                    return (null, Invalid($"Pose {index}: the value '{item}' does not begin with the identifier of a joint (ADR-0215 item 1)."));
                if (document.Joints.FirstOrDefault(joint => joint.Id == id) is not { } joint)
                    return (null, new ErrorDetail(DiagnosticCodes.JointNotFound, $"Pose {index}: no joint with id '{id}' exists in the document."));
                if (values.Any(value => value.Joint.Id == id))
                    return (null, Invalid($"Pose {index} gives the joint '{id}' twice (ADR-0215 item 1)."));
                var numbers = new double[fields.Length - 1];
                for (var k = 1; k < fields.Length; k++)
                {
                    if (!double.TryParse(fields[k], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[k - 1]))
                        return (null, Invalid($"Pose {index}: '{fields[k]}' in the value '{item}' is not a number (ADR-0215 item 1)."));
                }

                var (cos, sin, distance) = numbers.Length switch
                {
                    2 => ((double?)numbers[0], (double?)numbers[1], (double?)null),
                    1 => (null, null, (double?)numbers[0]),
                    _ => (null, null, null),
                };
                if (numbers.Length is not (1 or 2))
                    return (null, Invalid($"Pose {index}: the value '{item}' is not 'jointId:cos:sin' or 'jointId:distance' (ADR-0215 item 1)."));
                if (joint.State == JointRecord.Waiting)
                    return (null, Invalid($"Pose {index}: the joint '{joint.Id}' waits, so it moves nothing (ADR-0807 item 6)."));
                // ADR-0231 item 5 (phase P11c2, TASK-0543): a pose gives a turn or a distance, and a planar joint has five parts.
                if (JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: true, turningSlide: true))
                    return (null, new ErrorDetail(DiagnosticCodes.JointKindUnsupported, $"Pose {index}: the joint '{joint.Id}' is {joint.Kind}, and CheckPoses takes a pivot or a slider only (ADR-0231 item 5)."));
                // ADR-0237 item 6 (phase P11d2, TASK-0550): a pose moves the tree under the joint, so a body with several parents is refused.
                if (JointTree.SeveralParentsBelow(document, joint.ChildBodyId) is { } several)
                    return (null, new ErrorDetail(DiagnosticCodes.JointParentsUnsupported, $"Pose {index}: the joint '{joint.Id}' moves the body '{several}' has several parent joints, and CheckPoses moves a body with one parent joint only (ADR-0237 item 6)."));
                if (JointKinds.Of(joint.Kind, @fixed: true, pivot: false, slider: false, planar: false, ball: false, turningSlide: false))
                    return (null, new ErrorDetail(DiagnosticCodes.JointInvalid, $"Pose {index}: the joint '{joint.Id}' is fixed, and a fixed joint has no value (ADR-0215 item 1)."));
                var (value, refusal) = JointResults.Value(joint.Kind, "value", cos, sin, distance);
                if (refusal is not null)
                    return (null, refusal.Error);
                if (JointResults.OutsideLimits(joint.Kind, value!, joint.Limits) is { } outside)
                    return (null, outside.Error);
                values.Add((joint, value!));
            }

            poses.Add(values);
        }

        return (poses, null);
    }

    private static ErrorDetail Invalid(string message) => new(DiagnosticCodes.CheckPoseInvalid, message);

    private static Func<CancellationToken, QueryHandlerResult> Refused(ErrorDetail error) => SplitQuery.Done(QueryHandlerResult.Failure(error));

    private static Func<CancellationToken, QueryHandlerResult> Refused(string code, string message) => Refused(new ErrorDetail(code, message));
}
