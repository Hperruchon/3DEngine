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
    // The part that reads the project, in its section. The result holds what the long part needs, with the conditions of the project (ADR-0854).
    public static MachineReading Begin(Document document, IGeometryBackend backend, MotionRecord motion, CancellationToken ct)
        => MotionConditions.On(Read(document, backend, motion, ct), MotionConditions.Of(document)) with { Sensors = MachineSensor.Of(document, motion.Orders) };

    private static MachineReading Read(Document document, IGeometryBackend backend, MotionRecord motion, CancellationToken ct)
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
        var floor = FloorResults.Of(document);
        List<FloorContact> contacts = floor is null ? [] : [.. document.Bodies.Select(body => SurfaceFriction.Between(document, body, floor.Surface))];
        if (contacts.Any(contact => !contact.ShapeIsCurrent))
            find(MachineWords.OldContactShape, Verdict.NotVerified, contacts.Where(contact => !contact.ShapeIsCurrent).Select(contact => contact.BodyId));
        // ADR-0821 item 1: with a floor, a motion that holds no body is the motion of a machine that is free. Its first body then stands for the held one.
        if (motion.HeldBodyIds.Count == 0 && floor is not null && FreeRoot(motion, edges, live) is { } root)
            held = [root];
        if (held.Count == 0)
        {
            find(MachineWords.NothingHeld, Verdict.NotVerified, []);
            return new(motion, [], [], [], default, [], [], [], floor, contacts, findings);
        }

        var tree = MachineTree.Of(held, edges, live, find);
        foreach (var (joint, agrees) in tree.Closing.Select(edge => (edge, true)).Concat(others))
        {
            // A joint between two parts that move as one piece changes nothing, when it agrees with their places.
            if (JointKinds.Of(joint.Kind, @fixed: true, pivot: false, slider: false, planar: true, ball: false, turningSlide: false) && agrees && tree.AreOnePiece(joint.ParentBodyId, joint.ChildBodyId))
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
        foreach (var spring in drives.Springs)
        {
            var joint = tree.Joints[spring.Joint];
            if (JointKinds.Of(joint.Link.Kind, @fixed: false, pivot: true, slider: false) && MachineTree.OfTurn(spring.FreePlace, joint.Now, joint.Low, joint.High) is { } best)
                find(MachineWords.TurnNotKnown, best, [spring.Id, joint.JointId!.Value]);
        }

        var isFree = motion.HeldBodyIds.Count == 0;
        // Each body of a free machine moves. MotionGround looks how near it comes to a body that is alone.
        bool Moves(Guid id) => isFree || tree.Moves(id);
        var alone = Alone(edges, live, tree, find);
        if (isFree)
            alone = [];
        var boxes = tree.Bodies.Where(tree.Moves).Concat(alone).ToDictionary(body => body, body => MachineReach.BoxOf(document, backend, live[body]));
        var weight = new Vector3D(motion.WeightX, motion.WeightY, motion.WeightZ).Unit() * FreeFall.Gravity;
        foreach (var body in alone)
        {
            var near = tree.Bodies.Where(tree.Moves).Where(part => MachineReach.CanTouch(boxes[body], tree.ReachOf(part), boxes[part])).ToList();
            find(near.Count == 0 ? MachineWords.StandsStill : MachineWords.CanTouch, near.Count == 0 ? Verdict.Good : Verdict.NotVerified, [body, .. near]);
        }

        var bodies = tree.Bodies.Select(id => new MachineBody(id, live[id].Fault is not null, Moves(id), CountsInTheMass(live[id]) ? GetInertiaQueryHandler.Read(document, backend, live[id]) : null,
            Moves(id) ? MachineReach.AirOf(document, backend, live[id]) : null));
        return new(motion, held, [.. bodies], tree.Joints, weight, drives.Motors, drives.Springs, drives.Transmissions, floor, contacts, findings);
    }

    public static Find Into(List<MachineFinding> findings) => (kind, best, ids, reasons) => findings.Add(new(kind, best, [.. ids], reasons));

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
            // ADR-0893: the calculation of a machine does not move these two kinds yet, so it never says "good" for them.
            if (JointKinds.Of(first.Kind, @fixed: false, pivot: false, slider: false, planar: false, ball: true, turningSlide: true))
                find(MachineWords.FreeCountedAsFixed, Verdict.NotVerified, [first.Id, child, first.ParentBodyId]);
            if (JointKinds.Of(first.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false) && !(placed.Forms && placed.FreeTurns + placed.FreeMoves == 0))
                find(MachineWords.CountedAsFixed, Verdict.Depends, [first.Id, child, first.ParentBodyId]);
        }

        return (edges, others);
    }

    // The first body of the only machine that the motion can speak of: the one with all the joints of the orders, or the only one of the project. Null: there is none, or there are several.
    private static Guid? FreeRoot(MotionRecord motion, List<JointRecord> edges, Dictionary<Guid, BodyRecord> live)
    {
        var parents = edges.ToDictionary(edge => edge.ChildBodyId, edge => edge.ParentBodyId);
        Guid? RootOf(Guid body)
        {
            for (var steps = 0; steps <= parents.Count; steps++)
            {
                if (!parents.TryGetValue(body, out var parent))
                    return body;
                body = parent;
            }

            return null;
        }

        var ordered = OrderText.Joints(motion.Orders).ToList();
        var roots = ordered.Count > 0 ? ordered.Select(joint => edges.FirstOrDefault(edge => edge.Id == joint) is { } edge ? RootOf(edge.ChildBodyId) : null)
            : live.Values.Where(body => body.RoleOrPrint != BodyRecord.Excluded).Select(body => RootOf(body.Handle.Id));
        return roots.Distinct().ToList() is [{ } root] ? root : null;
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
            if (edges.Any(edge => JointKinds.Of(edge.Kind, @fixed: false, pivot: true, slider: true, planar: false, ball: true, turningSlide: true) && group.Contains(edge.ChildBodyId)))
                find(MachineWords.NotHeld, Verdict.NotVerified, group);
            else
                alone.AddRange(group);
        }

        foreach (var body in alone.Where(body => live[body].RoleOrPrint == BodyRecord.Excluded))
            find(MachineWords.NotCounted, Verdict.Good, [body]);
        return [.. alone.Where(body => live[body].RoleOrPrint != BodyRecord.Excluded)];
    }

    private static bool CountsInTheMass(BodyRecord body) => body.RoleOrPrint == BodyRecord.Print;
}

internal delegate void Find(string kind, Verdict best, IEnumerable<Guid> ids, params IReadOnlyList<string> reasons);
