using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core.Features;
using Design.Core.Sketch;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0227 items 1 to 4 (phase K32, TASK-0539): the step of the bus that makes each joint follow its two bodies after a command.
// It runs on the Document after the changes of the handler, in the commit of the same command, so one Undo reverses the
// command and the follow together, and a replay of the log gives the same records. It uses + - * / and sqrt only, through
// JointResults.Connector and JointTree (CLAUDE.md, determinism rules 1 to 4).
internal static class JointFollow
{
    // The new record of each joint that changes, and the new record of each body that the tree of a changed joint places.
    public sealed record Outcome(IReadOnlyList<JointRecord> Joints, IReadOnlyList<BodyRecord> Bodies)
    {
        public static Outcome None { get; } = new([], []);
    }

    // Item 1: each joint names the live body at the end of the chain of consumers of each of its two bodies, as a datum names
    // its part. Item 2: the connector of a side is read again when its body is new or when the step changed the shape of its body
    // (reshaped), or when the step changed its datum. A connector whose face or datum is gone keeps its frame. A joint whose two
    // bodies end at one body keeps its record and places nothing. Item 3: the tree of each changed joint places its
    // children again from its root. ADR-0228 item 5 (phase P11c1, TASK-0540): a frame from numbers goes through the move of the
    // step that consumed its body, whose record before the step is in consumed.
    public static Outcome After(Document document, IReadOnlySet<Guid> reshaped, IReadOnlySet<Guid> datums, IReadOnlyDictionary<Guid, BodyRecord> consumed)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(reshaped);
        ArgumentNullException.ThrowIfNull(datums);
        ArgumentNullException.ThrowIfNull(consumed);
        if (document.Joints.Count == 0)
            return Outcome.None;

        var graph = FeatureGraph.Of(document);
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        // ADR-0235 item 4 (phase P18, TASK-0547): a joint of a group has the place of the command of its group.
        var order = JointTree.LogOrder(document);

        var all = new List<JointRecord>();
        var changed = new List<JointRecord>();
        foreach (var joint in document.Joints.OrderBy(joint => order.GetValueOrDefault(joint.Id, JointTree.Last)))
        {
            var parent = End(graph, live, joint.ParentBodyId);
            var child = End(graph, live, joint.ChildBodyId);
            if (parent == child)
            {
                all.Add(joint);
                continue;
            }

            var next = joint with
            {
                ParentBodyId = parent,
                ChildBodyId = child,
                Parent = Read(document, live, parent, parent != joint.ParentBodyId || reshaped.Contains(parent) || Changed(joint.Parent, datums), "parent", Numbers(graph, live, consumed, joint.ParentBodyId, parent, joint.Parent)),
                Child = Read(document, live, child, child != joint.ChildBodyId || reshaped.Contains(child) || Changed(joint.Child, datums), "child", Numbers(graph, live, consumed, joint.ChildBodyId, child, joint.Child)),
            };
            all.Add(next);
            if (next != joint)
                changed.Add(next);
        }

        if (changed.Count == 0)
            return Outcome.None;

        // Item 3: the root of each changed joint, in the order of the joints, then the bodies under each root.
        var roots = new List<Guid>();
        foreach (var joint in changed)
        {
            var root = joint.ParentBodyId;
            var seen = new HashSet<Guid> { root };
            while (JointTree.TightParentOf(all, root) is { } up && live.ContainsKey(up.ParentBodyId) && seen.Add(up.ParentBodyId))
                root = up.ParentBodyId;
            if (live.ContainsKey(root) && !roots.Contains(root))
                roots.Add(root);
        }

        var placed = new Dictionary<Guid, BodyRecord>();
        var bodies = new List<BodyRecord>();
        foreach (var root in roots)
        {
            foreach (var body in JointTree.Below(document, all, root, Placements.Of(live[root])))
            {
                if (placed.TryAdd(body.Handle.Id, body))
                    bodies.Add(body);
            }
        }

        return new Outcome(changed, bodies);
    }

    // ADR-0236 item 1 (phase P0.220, TASK-0549, finding E271 of the codebase review of 2026-12-13): a step that makes one body of
    // first and second, as a Union, an Intersect or a Subtract does, would give the joints of both to the one result. The check
    // maps second to first, as the follow maps both to the result, and gives the joint that would break the rule of the parents: a
    // later parent joint of the result that is not planar (Other is the first one, ADR-0237 item 1), or a parent joint that closes
    // a loop (Other is null). A joint
    // whose two bodies end at one body keeps its record and places nothing (ADR-0227 item 1), so it counts for neither.
    public sealed record Break(JointRecord Joint, JointRecord? Other);

    public static Break? Conflict(Document document, Guid first, Guid second)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Joints.Count == 0)
            return null;

        var graph = FeatureGraph.Of(document);
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        var order = JointTree.LogOrder(document);
        Guid Merged(Guid body) => End(graph, live, body) is var end && end == second ? first : end;

        var after = new List<(JointRecord Joint, JointRecord Merged)>();
        foreach (var joint in document.Joints.OrderBy(joint => order.GetValueOrDefault(joint.Id, JointTree.Last)))
        {
            // ADR-0807 item 5 (row S3.2, TASK-1626): a waiting joint is in no conflict, because it is no parent joint and closes no loop.
            if (joint.State == JointRecord.Waiting)
                continue;
            var (parent, child) = (Merged(joint.ParentBodyId), Merged(joint.ChildBodyId));
            if (parent != child)
                after.Add((joint, joint with { ParentBodyId = parent, ChildBodyId = child }));
        }

        // ADR-0237 item 1 (phase P11d2, TASK-0550): the result takes several parent joints when each later one is planar.
        var parents = after.Where(pair => pair.Merged.ChildBodyId == first).ToList();
        if (parents.Skip(1).FirstOrDefault(pair => !JointKinds.Of(pair.Joint.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false)) is { Joint: not null } later)
            return new Break(later.Joint, parents[0].Joint);
        var merged = after.Select(pair => pair.Merged).ToList();
        return parents.FirstOrDefault(pair => JointTree.IsAncestor(merged, first, pair.Merged.ParentBodyId)) is { Joint: not null } loop ? new Break(loop.Joint, null) : null;
    }

    // ADR-0236 item 2: the refusal of the step, which names the joint to remove first and its group, if it has one.
    public static string Refusal(Document document, Break conflict, string verb, Guid first, Guid second)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(conflict);
        string Name(JointRecord joint) => document.Groups.FirstOrDefault(group => group.Joints.Contains(joint.Id)) is { } group
            ? $"'{joint.Id}' (a joint of the group '{group.Name}')"
            : $"'{joint.Id}'";
        return conflict.Other is { } other
            ? $"To {verb} the bodies '{first}' and '{second}' would make the result the child of the joints {Name(other)} and {Name(conflict.Joint)}, and a later parent joint of a body must be planar. Remove the joint {Name(conflict.Joint)} first (ADR-0236 item 1)."
            : $"To {verb} the bodies '{first}' and '{second}' would make the joint {Name(conflict.Joint)} close a loop of joints. Remove the joint {Name(conflict.Joint)} first (ADR-0236 item 1).";
    }

    // Item 1: the live body at the end of the chain of consumers of the body, or the body itself when the end is not live (a
    // consumer that is not a move or a cut, or a step that an Undo reversed).
    private static Guid End(FeatureGraph graph, IReadOnlyDictionary<Guid, BodyRecord> live, Guid body)
        => KernelProjection.End(graph, body).End is { } end && live.ContainsKey(end) ? end : body;

    // ADR-0228 item 5 (the answer Q4 A of 2026-12-10): a frame is in the frame of its body. When the step consumed the body and
    // made the new body at, the frame goes to the frame of the new body: new⁻¹ · move · old, where move is the translation of a
    // Translate, the turn of a Rotate about the origin of the Document, and nothing for a boolean or a Hole, which keep the shape
    // in the frame of the body. A frame from numbers keeps this frame; a frame of a face or a datum is read again (item 2) and
    // keeps the direction U of this frame (item 6).
    private static JointConnector Numbers(FeatureGraph graph, IReadOnlyDictionary<Guid, BodyRecord> live, IReadOnlyDictionary<Guid, BodyRecord> consumed, Guid body, Guid at, JointConnector connector)
    {
        if (at == body || !consumed.TryGetValue(body, out var old) || !live.TryGetValue(at, out var now))
            return connector;
        var move = ShapeStepList.Of(graph.Consumer(body))?.Move?.Placement ?? BodyPlacement.Identity;
        var through = Placements.Compose(Placements.Inverse(Placements.Of(now)), Placements.Compose(move, Placements.Of(old)));
        return connector with { Frame = JointTree.Through(through, connector.Frame) };
    }

    private static bool Changed(JointConnector connector, IReadOnlySet<Guid> datums)
        => connector.DatumId is { } datum && datums.Contains(datum);

    // Item 2: the connector of a side, read again from its face or its datum on the body as AddJoint reads it, or the connector of
    // the record. A mesh frame is numbers in the frame of the STL file, so it is not read again.
    private static JointConnector Read(Document document, IReadOnlyDictionary<Guid, BodyRecord> live, Guid body, bool again, string side, JointConnector connector)
    {
        if (!again || !live.TryGetValue(body, out var record) || (connector.Face is null && connector.DatumId is null))
            return connector;
        var none = new MeshPoints(null, []);
        var (read, _) = connector.Face is { } face
            ? JointResults.Connector(document, record, side, face.FeatureId, face.Element, face.ItemId, null, none, sphere: true)
            : JointResults.Connector(document, record, side, null, null, null, connector.DatumId, none, sphere: false);
        return read is null ? connector : read with { Frame = Aligned(read.Frame, connector.Frame.U) };
    }

    // ADR-0228 item 6 (phase P11c1, TASK-0540): a frame that is read again keeps the direction U of the frame before, less its
    // part along the new normal, so a Rotate of the body does not turn the child about the normal. The rule of the frame of a
    // face (JointTree.FaceFrame) picks U from the axes of the Document, and a turn of the body can change that pick. When the
    // old U is on the line of the new normal or nearly on it, with a sine of at most 1e-6, the frame that was read stays.
    private static DatumFrame Aligned(DatumFrame frame, DatumAxis before)
    {
        var n = frame.Normal;
        var along = (before.X * n.X) + (before.Y * n.Y) + (before.Z * n.Z);
        var (ux, uy, uz) = (before.X - (along * n.X), before.Y - (along * n.Y), before.Z - (along * n.Z));
        var square = (ux * ux) + (uy * uy) + (uz * uz);
        var full = (before.X * before.X) + (before.Y * before.Y) + (before.Z * before.Z);
        if (!(square > 1e-12 * full))
            return frame;
        var length = Math.Sqrt(square);
        var u = new DatumAxis(ux / length, uy / length, uz / length);
        var v = new DatumAxis((n.Y * u.Z) - (n.Z * u.Y), (n.Z * u.X) - (n.X * u.Z), (n.X * u.Y) - (n.Y * u.X));
        return frame with { U = u, V = v };
    }
}
