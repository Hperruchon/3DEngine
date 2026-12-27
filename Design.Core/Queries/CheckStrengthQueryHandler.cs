using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Contracts.Strength;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Kernel;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Solid;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0837 (row S8.10, TASK-1674): the saved question about a whole part. No line has the word "good": nobody gives the largest bend that is permitted, and nothing judges the
// highest stress yet (row S8.14). The lines give the numbers, and each thing that stops a word has its own line.
public sealed class CheckStrengthQueryHandler : IQueryHandler, ISplitQueryHandler, ICalculationHandler
{
    // Another number makes each kept result out of date.
    private const int Method = 3;

    // The memory that one calculation may take here (docs/design/sheets/resistance.md, section B7). It is not in the key: it changes if there is an answer, and not the answer.
    internal long MostBytes { get; set; } = OperatingSystem.IsAndroid() ? GridStudy.MostBytesOnPhone : GridStudy.MostBytesOnPc;

    public string QueryName => "CheckStrength";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["strengthCheckId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["verdict"] = new("string"),
        ["lines"] = new("array"),
        ["notCounted"] = new("array"),
        ["selfChecks"] = new("array"),
    };

    public Query Create(QueryInput input) => new CheckStrengthQuery { QueryId = input.QueryId, StrengthCheckId = (Guid)input.Parameters["strengthCheckId"]! };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct) => SplitQuery.Whole(this, query, document, backend, ct);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var start = Plan(query, document, backend, ct);
        if (start.Plan is not { } plan)
            return SplitQuery.Done(QueryHandlerResult.Failure(start.Refusal!));
        return token =>
        {
            try
            {
                return QueryHandlerResult.Success(plan.Work((_, _) => token.ThrowIfCancellationRequested(), token));
            }
            catch (CalculationRefused refused)
            {
                return QueryHandlerResult.Failure(refused.Error);
            }
        };
    }

    CalculationStart ICalculationHandler.Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct) => Plan(query, document, backend, ct);

    private CalculationStart Plan(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var id = ((CheckStrengthQuery)query).StrengthCheckId;
        if (StrengthCheckResults.Find(document, id) is not { Kind: StrengthCheckRecord.Whole } check)
            return new(null, new(DiagnosticCodes.StrengthNotFound, $"No question about a whole part with id '{id}' exists in the document."));

        // The rules of the command: a text of an old or a repaired file that they refuse gives no number.
        var (faces, fault) = StrengthFaces.Read(check.HeldFaces, check.Forces, check.MotionId is not null);
        if (faces is null)
            return new(null, new(DiagnosticCodes.StrengthInvalid, fault!));
        var motion = check.MotionId is { } moves ? ((IDocumentView)document).Records<MotionRecord>().FirstOrDefault(one => one.Id == moves) : null;
        var reading = motion is null ? null : MachineReader.Begin(document, backend, motion, ct);
        var inputs = reading is null ? new CalculationInputs(QueryName, Method) : MotionInputs.Of(QueryName, Method, reading);
        inputs.Add(faces.HeldText ?? string.Empty);
        inputs.Add(faces.ForcesText ?? string.Empty);
        CalculationStart Start(Func<CalculationProgress, CancellationToken, CalculationAnswer> work) => new(new(inputs, $"strength-{id:N}", work), null);
        CalculationStart Only(string name, string reason)
        {
            inputs.Add(reason);
            return Start((_, _) => Answer([Line(name, reason)], null));
        }

        if (StrengthCheckResults.BodyOf(document, check.BodyId) is not { } body)
            return Only(StrengthWords.Part, StrengthWords.NoBody);
        if (check.MotionId is not null && motion is null)
            return Only(StrengthWords.Motion, MachineWords.Gone);
        var (solid, error) = MeasureTarget.SolidOf(document, body.Handle.Id);
        if (solid is null)
            return new(null, error);
        if (solid.Polygons.Count > CheckInterferenceQueryHandler.PieceLimit)
            return new(null, new(DiagnosticCodes.CheckWorkLimit,
                $"The body '{body.Handle.Id}' has {solid.Polygons.Count} pieces, above the limit of {CheckInterferenceQueryHandler.PieceLimit}. Give a body with fewer facets."));

        var (matter, missing) = CheckBendingQueryHandler.MatterOf(document, body);
        // A weighed part can hold more than its plastic, such as nuts. The larger of the two masses counts.
        var weighed = GetInertiaQueryHandler.TypedMass(document, body)?.Range.High / 1000;
        var place = Placements.Of(body);
        inputs.Add(body.GeometryKey.ToString());
        foreach (var number in new[] { place.Dx, place.Dy, place.Dz, place.Qw, place.Qx, place.Qy, place.Qz })
            inputs.Add(number);
        inputs.Add(missing ?? string.Empty);
        inputs.Add(weighed);
        inputs.Add(matter is { FillingIsKnown: false } ? InertiaWords.FillingUnknown : string.Empty);
        foreach (var range in new[] { matter?.Density, matter?.Stiffness, matter?.SideContraction, matter?.Strength?.InPlane, matter?.Strength?.Across, matter?.Strength?.Slip })
        {
            inputs.Add(range?.Low);
            inputs.Add(range?.High);
        }

        if (reading is null)
            return Start((tell, stop) => Static(solid, matter, missing, weighed, faces, tell, stop));
        var orders = MotionOrders.Of(reading.Motion.Orders, reading.Joints, reading.Sensors);
        var part = 1 + reading.Bodies.ToList().FindIndex(one => one.Id == body.Handle.Id);
        var isHeld = reading.Held.Contains(body.Handle.Id);
        var (joints, other) = JointFaces(document, reading, part, faces);
        inputs.Add(part);
        inputs.Add(isHeld ? "held" : "moves");
        inputs.Add(other ? "other" : "own");
        inputs.Add(joints.Count);
        foreach (var (joint, face) in joints.OrderBy(one => one.Key, StringComparer.Ordinal))
        {
            inputs.Add(joint);
            inputs.Add(face?.ToString() ?? string.Empty);
        }
        return Start((tell, stop) => InMotion(solid, matter, missing, faces, reading, orders, part, isHeld, joints, other, tell, stop));
    }

    // The face of the part at each of its joints: the one of the question, or the one of the joint. True when the question names a joint of another part.
    private static (Dictionary<string, FaceTag?> Faces, bool Other) JointFaces(Document document, MachineReading reading, int part, StrengthFaces faces)
    {
        var given = faces.Forces.ToDictionary(force => force.JointId!.Value, force => force.Face);
        var joints = reading.Joints.Where(joint => joint.JointId is not null && (joint.Link.Parent == part || joint.Link.Child == part)).ToDictionary(joint => joint.Link.Id, joint =>
        {
            if (given.GetValueOrDefault(joint.JointId!.Value) is { } face)
                return face;
            var record = JointResults.Find(document, joint.JointId.Value);
            var own = part == 0 ? null : record?.ParentBodyId == reading.Bodies[part - 1].Id ? record.Parent : record?.Child;
            return own?.Face is { } its ? new FaceTag(its.FeatureId, its.Element, its.ItemId) : null;
        });
        return (joints, given.Keys.Any(id => !reading.Joints.Any(joint => joint.JointId == id && joints.ContainsKey(joint.Link.Id))));
    }

    private CalculationAnswer Static(KernelSolid solid, CheckBendingQueryHandler.Matter? matter, string? missing, double? weighed, StrengthFaces faces, CalculationProgress tell, CancellationToken stop)
    {
        var lines = Missing(matter, missing, solid, [.. faces.Held.Select(face => face.Face), .. faces.Forces.Select(force => force.Face)]);
        if (faces.Held.Count == 0)
            lines.Add(Line(StrengthWords.Held, StrengthWords.NoHeldFace));
        var canCalculate = lines.Count == 0;
        if (faces.Forces.Count == 0)
            lines.Add(Line(StrengthWords.Load, StrengthWords.NoForce));
        if (IsOnHeld(faces, faces.Forces.Select(force => force.Face)))
            lines.Add(Line(StrengthWords.Load, StrengthWords.ForceOnHeldFace));
        if (!canCalculate)
            return Answer(lines, matter);

        var on = faces.Forces.ToDictionary(force => force.Face.ToString(), force => (FaceTag?)force.Face);
        PartLoad load = new(null, [.. faces.Forces.Select(force => new PartForce(force.Face.ToString(), new WholePart.PartFace(solid, force.Face).MiddleMm, force.ForceN, default))],
            new(0, 0, -FreeFall.Gravity), null);
        return Bend(lines, new(solid, matter!, faces.Held, on), new([load], weighed ?? 0, null), tell, stop);
    }

    private CalculationAnswer InMotion(KernelSolid solid, CheckBendingQueryHandler.Matter? matter, string? missing, StrengthFaces faces, MachineReading reading, MotionOrders orders, int part, bool isHeld,
        Dictionary<string, FaceTag?> joints, bool isOther, CalculationProgress tell, CancellationToken stop)
    {
        var machine = reading.Machine(stop);
        var lines = Missing(matter, missing, solid, [.. faces.Held.Select(face => face.Face), .. joints.Values.OfType<FaceTag>()]);
        void Add(bool isWrong, string name, string reason)
        {
            if (isWrong)
                lines.Add(Line(name, reason));
        }

        Add(reading.IsFree, StrengthWords.Motion, StrengthWords.FreeMachine);
        Add(part == 0, StrengthWords.Motion, StrengthWords.NotInTheMotion);
        Add(isHeld && faces.Held.Count == 0, StrengthWords.Held, StrengthWords.NoHeldFace);
        Add(!isHeld && faces.Held.Count > 0, StrengthWords.Held, StrengthWords.MovesAndIsHeld);
        Add(joints.Values.Contains(null), StrengthWords.Load, StrengthWords.JointWithNoFace);
        Add(isOther, StrengthWords.Load, StrengthWords.JointOfAnotherPart);
        lines.AddRange(machine.Findings.Where(finding => finding.Best == Verdict.NotVerified).Select(finding => finding.Kind).Distinct().Select(kind => Line(StrengthWords.Motion, kind)));
        var on = lines.Count == 0 ? MotionOnPart.Of(machine, orders, part, isHeld, stop) : null;
        Add(on?.Reason is not null, StrengthWords.Motion, on?.Reason ?? string.Empty);
        var canCalculate = lines.Count == 0;

        lines.AddRange(machine.Findings.Where(finding => finding.Best is not (Verdict.NotVerified or Verdict.Good)).Select(finding => finding.Kind).Distinct().Select(kind => Line(StrengthWords.Motion, kind)));
        Add(reading.Transmissions.Count > 0, StrengthWords.Motion, StrengthWords.Transmission);
        Add(reading.Floor is not null, StrengthWords.Motion, StrengthWords.Floor);
        Add(machine.Joints.Where((joint, at) => JointKinds.Of(joint.Link.Kind, @fixed: false, pivot: true, slider: true) && !machine.Motors.Any(motor => motor.Joint == at)).Any(), StrengthWords.Motion, StrengthWords.NoMotor);
        Add(IsOnHeld(faces, joints.Values.OfType<FaceTag>()), StrengthWords.Load, StrengthWords.ForceOnHeldFace);
        return canCalculate ? Bend(lines, new(solid, matter!, faces.Held, joints), on!, tell, stop) : Answer(lines, matter);
    }

    private static bool IsOnHeld(StrengthFaces faces, IEnumerable<FaceTag> pushed) => faces.Held.Select(face => face.Face).Intersect(pushed).Any();

    private static List<ResultLine> Missing(CheckBendingQueryHandler.Matter? matter, string? missing, KernelSolid solid, FaceTag[] faces)
    {
        var there = solid.Polygons.Select(polygon => polygon.Tag).ToHashSet();
        return [.. matter is null ? [Line(StrengthWords.Material, missing!)] : Array.Empty<ResultLine>(), .. faces.All(there.Contains) ? [] : new[] { Line(StrengthWords.Part, StrengthWords.FaceGone) }];
    }

    private CalculationAnswer Bend(List<ResultLine> lines, WholePart part, MotionOnPart on, CalculationProgress tell, CancellationToken stop)
    {
        var bend = part.Of(on.Loads, on.MassKg, MostBytes, (percent, done) => tell(percent, new([new(StrengthWords.Bend, Verdict.NotVerified, StrengthWords.NotEnded,
            [new(StrengthWords.GridsDone, done, "1"), new(StrengthWords.GridsInAll, 3, "1")])])), stop);
        if (bend.NeedsMemory is not null && MostBytes < GridStudy.MostBytesOnPc)
            throw new CalculationRefused(new(DiagnosticCodes.StrengthMemory,
                $"This part needs more than the {MostBytes / 1_000_000} MB that a calculation can take on this device. Open the project on the PC and start the calculation there. The project did not change."));
        if (!part.Matter.FillingIsKnown)
            lines.Add(Line(StrengthWords.Material, InertiaWords.FillingUnknown));
        return Answer([bend.Line, .. lines], part.Matter, bend);
    }

    private static CalculationAnswer Answer(IReadOnlyList<ResultLine> lines, CheckBendingQueryHandler.Matter? matter, WholePart.Bend? bend = null)
        => new([.. lines, .. Unknown(bend), Strength(matter?.Strength, bend)]) { NotCounted = StrengthWords.NotCounted, SelfChecks = bend?.Check is { } check ? [check] : [], Picture = bend?.Picture };

    // One line for each thing that takes the highest stress away, with the most loaded place that has it.
    private static IEnumerable<ResultLine> Unknown(WholePart.Bend? bend)
    {
        foreach (var (why, place) in bend?.Stress?.NotKnown ?? [])
            yield return new(StrengthWords.Stress, Verdict.NotVerified, StrengthWords.Of(why),
                why == SolidFault.BesideASupport ? [.. Place(place), new(StrengthWords.NotReadUpTo, bend!.Stress!.NotReadMm, "mm")] : Place(place));
        if (bend?.AtInstant is var (seconds, compared))
            yield return new(StrengthWords.Stress, Verdict.NotVerified, StrengthWords.OneInstant, [new(StrengthWords.Instant, seconds, "s"), new(StrengthWords.Instants, compared, "1")]);
    }

    // Does the part break? The line gives the highest stress that has a number and the low side of what the print holds, and it compares nothing. "Good" also needs the fold of a thin part and the tested
    // list (row S8.14).
    private static ResultLine Strength(LayerStrength? holds, WholePart.Bend? bend)
    {
        List<ResultNumber> numbers = [];
        if (holds is not null)
            numbers.AddRange([new(StrengthWords.InPlane, holds.InPlane.Low!.Value, "MPa"), new(StrengthWords.Across, holds.Across.Low!.Value, "MPa"), new(StrengthWords.Slip, holds.Slip.Low!.Value, "MPa")]);
        if (bend?.Stress?.Highest is { } most)
            numbers.AddRange([new(StrengthWords.StressWhereKnown, most.SizeMPa, "MPa"), new(StrengthWords.StressError, most.AtMostMPa - most.SizeMPa, "MPa"),
                new(StrengthWords.StressHigh, most.AtMostMPa, "MPa"), .. Place(most.PlaceMm)]);
        return new(StrengthWords.Strength, Verdict.NotVerified, holds is null ? StrengthWords.StrengthMissing : StrengthWords.StressNotVerified, numbers);
    }

    private static ResultNumber[] Place(Vector3D place) => [new(StrengthWords.PlaceX, place.X, "mm"), new(StrengthWords.PlaceY, place.Y, "mm"), new(StrengthWords.PlaceZ, place.Z, "mm")];

    private static ResultLine Line(string name, string reason) => new(name, Verdict.NotVerified, reason, []);
}
