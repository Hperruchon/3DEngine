using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Core.Features;
using Engine.Core.Sketch;

namespace Engine.Core.Commands;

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
    // children again from its root.
    public static Outcome After(Document document, IReadOnlySet<Guid> reshaped, IReadOnlySet<Guid> datums)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(reshaped);
        ArgumentNullException.ThrowIfNull(datums);
        if (document.Joints.Count == 0)
            return Outcome.None;

        var graph = FeatureGraph.Of(document);
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        var order = new Dictionary<Guid, int>();
        for (var i = 0; i < document.Log.Count; i++)
            order.TryAdd(document.Log[i].Command.CommandId, i);

        var all = new List<JointRecord>();
        var changed = new List<JointRecord>();
        foreach (var joint in document.Joints.OrderBy(joint => order.GetValueOrDefault(joint.Id, int.MaxValue)))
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
                Parent = Read(document, live, parent, parent != joint.ParentBodyId || reshaped.Contains(parent) || Changed(joint.Parent, datums), "parent", joint.Parent),
                Child = Read(document, live, child, child != joint.ChildBodyId || reshaped.Contains(child) || Changed(joint.Child, datums), "child", joint.Child),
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

    // Item 1: the live body at the end of the chain of consumers of the body, or the body itself when the end is not live (a
    // consumer that is not a move or a cut, or a step that an Undo reversed).
    private static Guid End(FeatureGraph graph, IReadOnlyDictionary<Guid, BodyRecord> live, Guid body)
        => KernelProjection.End(graph, body).End is { } end && live.ContainsKey(end) ? end : body;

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
            ? JointResults.Connector(document, record, side, face.FeatureId, face.Element, face.ItemId, null, none)
            : JointResults.Connector(document, record, side, null, null, null, connector.DatumId, none);
        return read ?? connector;
    }
}
