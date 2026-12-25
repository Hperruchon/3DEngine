using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0809 (row S3.4, TASK-1629; docs/design/sheets/pieces-reliees.md, section 3.2): from a project to the numbers of the machine of one motion.
//
// The tree starts at the held bodies and follows each tight joint in the two directions. A body has one place in it, so a joint that arrives at a body of the tree closes a loop.
internal static class MachineReader
{
    public const string NoTypicalMass = "the mass has its sides and no typical value";

    // In m/s2.
    // The part that reads the project, in its section. The result reads no Document and no backend, and it does the long part.
    public static Func<CancellationToken, Machine> Begin(Document document, IGeometryBackend backend, MotionRecord motion, CancellationToken ct)
    {
        var findings = new List<MachineFinding>();
        var find = Into(findings);

        var gone = GetMotionsQueryHandler.Missing(document, motion);
        if (gone.Count > 0)
            find(MachineWords.Gone, Verdict.NotVerified, gone.Select(item => Guid.Parse(item[(item.IndexOf(':', StringComparison.Ordinal) + 1)..])));

        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        var order = JointTree.LogOrder(document);
        var joints = document.Joints.OrderBy(joint => order.GetValueOrDefault(joint.Id, JointTree.Last)).ToList();
        var (edges, others) = Edges(joints, order, live, find);
        var held = motion.HeldBodyIds.Select(body => MotionResults.BodyOf(document, body)?.Handle.Id).OfType<Guid>().Distinct().ToList();
        if (held.Count == 0)
        {
            find(MachineWords.NothingHeld, Verdict.NotVerified, []);
            return _ => new([], [], [], default, [], [], [], findings);
        }

        var tree = MachineTree.Of(held, edges, live, find);
        foreach (var (joint, agrees) in tree.Closing.Select(edge => (edge, true)).Concat(others))
        {
            // A joint between two parts that move as one piece changes nothing, when it agrees with their places.
            if (agrees && joint.Kind is JointRecord.Fixed or JointRecord.Planar && tree.AreOnePiece(joint.ParentBodyId, joint.ChildBodyId))
                continue;
            if (tree.Has(joint.ParentBodyId) || tree.Has(joint.ChildBodyId))
                find(MachineWords.Loop, Verdict.NotVerified, [joint.Id, joint.ParentBodyId, joint.ChildBodyId]);
        }

        foreach (var joint in joints.Where(joint => joint.State != JointRecord.Tight))
        {
            // Only two bodies that other joints hold in place do not need this joint.
            var still = new[] { joint.ParentBodyId, joint.ChildBodyId }.All(body => tree.Has(body) && !tree.Moves(body));
            find(joint.State == JointRecord.Waiting ? MachineWords.Waiting : MachineWords.Loose, still ? Verdict.Good : Verdict.NotVerified, [joint.Id, joint.ParentBodyId, joint.ChildBodyId]);
        }

        foreach (var joint in OrderText.Joints(motion.Orders).Where(joint => JointResults.Find(document, joint) is not null && tree.JointOf(joint) is null))
            find(MachineWords.NotInTheMachine, Verdict.NotVerified, [motion.Id, joint]);

        var drives = MachineDrives.Of(document, tree.JointOf, find);
        foreach (var spring in drives.Springs.Where(spring => IsInAnotherTurn(spring.FreePlace, tree.Joints[spring.Joint])))
            find(MachineWords.TurnNotKnown, Verdict.NotVerified, [spring.Id, tree.Joints[spring.Joint].JointId!.Value]);
        var alone = Alone(edges, live, tree, find);
        var masses = tree.Bodies.Select(body => (Body: live[body], Answer: CountsInTheMass(live[body])
            ? new GetInertiaQueryHandler().Begin(new GetInertiaQuery { BodyId = body }, document, backend, ct) : null)).ToList();
        var boxes = tree.Bodies.Where(tree.Moves).Concat(alone).ToDictionary(body => body, body => MachineReach.BoxOf(document, backend, live[body]));
        var weight = new Vector3D(motion.WeightX, motion.WeightY, motion.WeightZ).Unit() * FreeFall.Gravity;
        return token =>
        {
            // A second call starts from the same findings.
            List<MachineFinding> all = [.. findings];
            var found = Into(all);
            var parts = new List<MachinePart> { new(null, default(BodyMass), default(BodyMass), default(BodyMass), ValueState.Standard, false) };
            foreach (var (body, answer) in masses)
            {
                token.ThrowIfCancellationRequested();
                parts.Add(Part(body, answer?.Invoke(token), tree.Moves(body.Handle.Id), found));
            }

            foreach (var body in alone)
            {
                var near = tree.Bodies.Where(tree.Moves).Where(part => MachineReach.CanTouch(boxes[body], tree.ReachOf(part), boxes[part])).ToList();
                found(near.Count == 0 ? MachineWords.StandsStill : MachineWords.CanTouch, near.Count == 0 ? Verdict.Good : Verdict.NotVerified, [body, .. near]);
            }

            return new(held, parts, tree.Joints, weight, drives.Motors, drives.Springs, drives.Transmissions, all);
        };
    }

    private static Find Into(List<MachineFinding> findings) => (kind, best, ids, reasons) => findings.Add(new(kind, best, [.. ids], reasons));

    // The joint that places each body, and each later joint of a body, with true when it agrees with the place of the body.
    private static (List<JointRecord> Edges, List<(JointRecord Joint, bool Agrees)> Others) Edges(
        List<JointRecord> joints, Dictionary<Guid, (int Entry, int Index)> order, Dictionary<Guid, BodyRecord> live, Find find)
    {
        foreach (var joint in joints.Where(joint => !live.ContainsKey(joint.ParentBodyId) || !live.ContainsKey(joint.ChildBodyId)))
            find(MachineWords.LostBody, Verdict.NotVerified, [joint.Id, joint.ParentBodyId, joint.ChildBodyId]);

        var (edges, others) = (new List<JointRecord>(), new List<(JointRecord, bool)>());
        foreach (var child in joints.Select(joint => joint.ChildBodyId).Distinct().Where(live.ContainsKey))
        {
            if (ParentPass.Place(ParentPass.Parents(joints, order, live, child), body => Placements.Of(live[body])) is not { } placed)
                continue;
            var first = placed.Roles[0].Joint;
            edges.Add(first);
            others.AddRange(placed.Roles.Skip(1).Select(role => (role.Joint, role.Role != ParentPass.Fails)));
            if (first.Kind == JointRecord.Planar && !(placed.Forms && placed.FreeTurns + placed.FreeMoves == 0))
                find(MachineWords.CountedAsFixed, Verdict.Depends, [first.Id, child, first.ParentBodyId]);
        }

        return (edges, others);
    }

    // The bodies that no tight joint ties to a held body. Joined bodies that can move between them do not stand still, and nothing says how they move.
    private static List<Guid> Alone(List<JointRecord> edges, Dictionary<Guid, BodyRecord> live, MachineTree tree, Find find)
    {
        var alone = new List<Guid>();
        var seen = new HashSet<Guid>();
        foreach (var start in live.Keys.Where(body => !tree.Has(body)))
        {
            if (!seen.Add(start))
                continue;
            var group = new List<Guid> { start };
            for (var at = 0; at < group.Count; at++)
                group.AddRange(edges.Where(edge => edge.ParentBodyId == group[at] || edge.ChildBodyId == group[at]).SelectMany(edge => new[] { edge.ParentBodyId, edge.ChildBodyId }).Where(seen.Add).ToList());
            if (edges.Any(edge => group.Contains(edge.ChildBodyId) && edge.Kind is JointRecord.Pivot or JointRecord.Slider))
                find(MachineWords.NotHeld, Verdict.NotVerified, group);
            else
                alone.AddRange(group);
        }

        foreach (var body in alone.Where(body => live[body].RoleOrPrint == BodyRecord.Excluded))
            find(MachineWords.NotCounted, Verdict.Good, [body]);
        return [.. alone.Where(body => live[body].RoleOrPrint != BodyRecord.Excluded)];
    }

    // Stops that hold 0 have one natural turn. Other stops can be typed as 190 or as -170 degrees, so a free place that is nearer to them after one full turn proves nothing.
    private static bool IsInAnotherTurn(double free, MachineJoint joint)
    {
        double Apart(double place) => Math.Max(0, Math.Max(joint.Low - place, place - joint.High));
        return joint.Link.Kind == JointKind.Pivot && (joint.Low > 0 || joint.High < 0) && Math.Min(Apart(free + 2 * Math.PI), Apart(free - 2 * Math.PI)) < Apart(free);
    }

    private static bool CountsInTheMass(BodyRecord body) => body.RoleOrPrint == BodyRecord.Print;

    private static MachinePart Part(BodyRecord body, QueryHandlerResult? answer, bool moves, Find find)
    {
        var id = body.Handle.Id;
        if (body.Fault is not null)
            find(MachineWords.ShapeFault, Verdict.NotVerified, [id]);
        if (answer is null)
        {
            // The part moves with no mass, and it can have one.
            find(MachineWords.NotCounted, moves ? Verdict.Depends : Verdict.Good, [id]);
            return new(id, default(BodyMass), default(BodyMass), default(BodyMass), ValueState.Standard, moves);
        }

        var info = (InertiaInfo)answer.Result!;
        var status = info.State is { } word ? ValueStates.Read(word)!.Value : ValueState.Unknown;
        var (low, value, high) = (Mass(info.MassLow, info.InertiaLow), Mass(info.Mass, info.Inertia), Mass(info.MassHigh, info.InertiaHigh));
        if ((low ?? value ?? high) is null || status <= ValueState.Unconfirmed)
            find(MachineWords.NoMass, Verdict.NotVerified, [id], info.Reasons);
        else if (info.Reasons.Count > 0 || value is null)
            find(MachineWords.MassNotSure, Verdict.Depends, [id], [.. info.Reasons, .. value is null ? new[] { NoTypicalMass } : []]);
        return new(id, low, value, high, status, moves);

        BodyMass? Mass(double? grams, InertiaMatrix? inertia)
            => grams is { } known && inertia is { } about && info.Centre is { } centre
                ? new(known / 1000, new Vector3D(centre.X, centre.Y, centre.Z) * 1e-3, new(about.Xx, about.Yy, about.Zz, about.Xy, about.Xz, about.Yz)) : null;
    }
}

internal delegate void Find(string kind, Verdict best, IEnumerable<Guid> ids, params IReadOnlyList<string> reasons);
