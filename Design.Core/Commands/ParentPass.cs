using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;

namespace Design.Core.Commands;

// ADR-0237 (phase P11d2, TASK-0550): the place of a body from each of its parent joints. A body can have several parent joints:
// the first in the order of the log of any kind, and each later one planar (the answer Q1 B of 2026-12-13). The pass of the tree
// (JointTree.Subtree) places each body after each of its live parents. It uses + - * / and sqrt only, through JointTree and
// PlanarForms (CLAUDE.md, determinism rules 1 to 4).
internal static class ParentPass
{
    // Item 4: the state of each constraint, as GetFreeMotions gives it.
    public const string Places = Queries.ConstraintStates.Places;
    public const string Holds = Queries.ConstraintStates.Holds;
    public const string Fails = Queries.ConstraintStates.Fails;

    // The place of a body, the state of each of its parent joints in the order of the log, and, when the closed forms placed the
    // body, the count of its free turns and of its free moves (Forms is false for one parent and for a first parent that is not
    // planar, whose free motions are the motions of its kind).
    public sealed record Placed(BodyPlacement Placement, IReadOnlyList<(JointRecord Joint, string Role)> Roles, bool Forms, int FreeTurns, int FreeMoves);

    // Item 2: the parent joints that place the body: each tight joint whose child is the body and whose parent is live, in the order
    // of the log (JointTree.LogOrder). A loose joint and a joint whose parent is not live place nothing (the loose state).
    public static List<JointRecord> Parents(IEnumerable<JointRecord> joints, IReadOnlyDictionary<Guid, (int Entry, int Index)> order, IReadOnlyDictionary<Guid, BodyRecord> live, Guid body)
    {
        ArgumentNullException.ThrowIfNull(joints);
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(live);
        return [.. joints
            .Where(joint => joint.ChildBodyId == body && joint.State == JointRecord.Tight && live.ContainsKey(joint.ParentBodyId))
            .OrderBy(joint => order.GetValueOrDefault(joint.Id, JointTree.Last))];
    }

    // Items 2 and 3: the place of the body from its parents, each parent at the placement that placementOf gives. One parent places
    // the body as before. With a planar first parent, the closed forms of PlanarForms take the place of the first parent and the faces
    // of each planar parent. With a first parent of another kind, the first parent places the body, and each later parent is a check.
    public static Placed? Place(IReadOnlyList<JointRecord> parents, Func<Guid, BodyPlacement> placementOf)
    {
        ArgumentNullException.ThrowIfNull(parents);
        ArgumentNullException.ThrowIfNull(placementOf);
        if (parents.Count == 0)
            return null;

        var first = parents[0];
        var at = JointTree.Child(placementOf(first.ParentBodyId), first);
        if (parents.Count == 1)
            return new Placed(at, [(first, Places)], false, 0, 0);

        // Item 1: a later parent is planar. A record that breaks the rule is a fault of the engine; it places nothing and fails.
        var planar = parents.Where(joint => JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false)).ToList();
        if (JointKinds.Of(first.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false))
        {
            var result = PlanarForms.Place(at, [.. planar.Select(joint => Face(joint, placementOf(joint.ParentBodyId)))]);
            var roles = parents.Select(joint => (joint, planar.IndexOf(joint) is var k and >= 0 ? Name(result.Roles[k]) : Fails)).ToList();
            return new Placed(result.Placement, roles, true, result.FreeTurns, result.FreeMoves);
        }

        var checks = parents.Skip(1).Select(joint => (joint, planar.Contains(joint) && PlanarForms.Holds(at, Face(joint, placementOf(joint.ParentBodyId))) ? Holds : Fails));
        return new Placed(at, [(first, Places), .. checks], false, 0, 0);
    }

    // The face of a planar joint (PlanarForms.Face). The child face is the child connector in the frame of the child; the parent face is
    // the parent connector in the Document, with the parent at its placement. The offset is the distance of the joint.
    public static PlanarForms.Face Face(JointRecord joint, BodyPlacement parent)
    {
        ArgumentNullException.ThrowIfNull(joint);
        var child = joint.Child.Frame;
        var frame = joint.Parent.Frame;
        return new PlanarForms.Face(
            (child.Origin.X, child.Origin.Y, child.Origin.Z),
            (child.Normal.X, child.Normal.Y, child.Normal.Z),
            Placements.Apply(parent, frame.Origin.X, frame.Origin.Y, frame.Origin.Z),
            Placements.Direction(parent, frame.Normal.X, frame.Normal.Y, frame.Normal.Z),
            joint.Alignment == JointRecord.Same,
            joint.Value.Distance);
    }

    private static string Name(PlanarForms.Role role) => role switch
    {
        PlanarForms.Role.Places => Places,
        PlanarForms.Role.Holds => Holds,
        _ => Fails,
    };
}
