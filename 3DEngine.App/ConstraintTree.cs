using Engine.Contracts.Groups;
using Engine.Contracts.Joints;
using Engine.Core.Queries;

namespace ThreeDEngine.Desktop;

// ADR-0232 item 2 (phase R38a, TASK-0544): one row of the structure view: the body, its depth in the tree of the joints (0 for a
// body that no joint holds), and the words of its constraint, or null for a body that no joint holds.
// ADR-0235 item 9 (phase P18, TASK-0547): a row of a group has the identifier of the group in Body and its name in Group.
internal sealed record ConstraintRow(Guid Body, int Depth, string? Tag, string? Group = null);

// ADR-0232 items 2 and 3: the tree of the structure view. Each body comes under the body that holds it, in the order of the log
// of the joints, and the roots keep the order of the bodies. A joint holds its child when it is tight and its parent is live
// (TurnHandle.HolderOf, as JointTree.HolderOf in the engine), so a loose joint holds nothing. The tree is presentation: it reads
// the joints of the window and sends nothing.
internal static class ConstraintTree
{
    public const string AsPlacedWords = "as placed";
    public const string NoMotionWords = "no free motion";
    public const string GroupWords = "group";
    public const string RigidWords = "rigid";
    public const string ConstraintsWords = "constraints";
    public const string FailsWords = "fails";

    // ADR-0235 item 9 (phase P18, TASK-0547, the answer Q3 A of 2026-12-12): a group is a row with its members under it, a member
    // group as a row too. A body names its group by its first body (LiveBody.ShownId, as GroupRecord.Members). A joint of a group
    // does not put its child under its parent: the group shows them. A group comes at the place of its first body in the order
    // of the bodies.
    // ADR-0237 item 4 (phase P11d2, TASK-0550, the answer Q3 B of 2026-12-13): the free motions of the query GetFreeMotions, when
    // the window has them, give the count of the free motions and the state of each parent joint of a body.
    public static IReadOnlyList<ConstraintRow> Of(IReadOnlyList<JointRecord> joints, IReadOnlyList<LiveBody> bodies, IReadOnlyList<GroupRecord>? groups = null, FreeMotionsInfo? motions = null)
    {
        ArgumentNullException.ThrowIfNull(joints);
        ArgumentNullException.ThrowIfNull(bodies);
        groups ??= [];
        var holders = bodies.ToDictionary(body => body.Id, body => TurnHandle.HolderOf(joints, bodies, body.Id));
        var ofGroups = groups.SelectMany(group => group.Joints).ToHashSet();
        var byId = groups.ToDictionary(group => group.Id);
        var owners = new Dictionary<Guid, GroupRecord>();
        foreach (var group in groups)
        {
            foreach (var member in group.Members)
                owners.TryAdd(member, group);
        }

        var rows = new List<ConstraintRow>();
        var seen = new HashSet<Guid>();

        void Walk(Guid body, int depth)
        {
            if (!seen.Add(body))
                return;
            rows.Add(new ConstraintRow(body, depth, holders[body] is { } joint ? Tag(joint, Free(joints, bodies, body, motions), Parents(joints, bodies, body, motions)) : null));
            foreach (var child in joints.Where(joint => joint.ParentBodyId == body && !ofGroups.Contains(joint.Id) && holders.TryGetValue(joint.ChildBodyId, out var holder) && holder?.Id == joint.Id))
                Walk(child.ChildBodyId, depth + 1);
        }

        void WalkGroup(GroupRecord group, int depth)
        {
            if (!seen.Add(group.Id))
                return;
            rows.Add(new ConstraintRow(group.Id, depth, GroupTag(group), group.Name));
            foreach (var member in group.Members)
            {
                if (byId.TryGetValue(member, out var inner))
                    WalkGroup(inner, depth + 1);
                else if (bodies.FirstOrDefault(body => body.ShownId == member) is { } body)
                    Walk(body.Id, depth + 1);
            }
        }

        GroupRecord Outer(GroupRecord group)
        {
            var visited = new HashSet<Guid> { group.Id };
            while (owners.TryGetValue(group.Id, out var outer) && visited.Add(outer.Id))
                group = outer;
            return group;
        }

        foreach (var body in bodies)
        {
            if (owners.TryGetValue(body.ShownId, out var group))
                WalkGroup(Outer(group), 0);
            else if (holders[body.Id] is null)
                Walk(body.Id, 0);
        }
        // A tree with a loop, which the engine refuses, still shows each body once.
        foreach (var body in bodies.Where(body => !seen.Contains(body.Id)))
            Walk(body.Id, 0);
        return rows;
    }

    // ADR-0235 item 9: "group", "rigid" for a rigid group, and the count of the members, as "group, rigid · 3 members".
    public static string GroupTag(GroupRecord group)
    {
        ArgumentNullException.ThrowIfNull(group);
        return $"{GroupWords}{(group.Rigid ? ", " + RigidWords : string.Empty)} · {group.Members.Count} members";
    }

    // Item 3: the kind, "as placed" for a joint that AddJoint made with the option asPlaced, and the free motions of the body.
    // ADR-0237 item 4: a body with several parent joints adds their count, and the count of the joints that fail, as
    // "planar, 3 constraints, 1 fails · no free motion".
    public static string Tag(JointRecord joint, (int Moves, int Turns) free, (int Count, int Fails) parents = default)
    {
        ArgumentNullException.ThrowIfNull(joint);
        var several = parents.Count > 1 ? $", {parents.Count} {ConstraintsWords}{(parents.Fails > 0 ? $", {parents.Fails} {FailsWords}" : string.Empty)}" : string.Empty;
        return $"{joint.Kind}{(joint.AsPlaced ? ", " + AsPlacedWords : string.Empty)}{several} · {Motions(free.Moves, free.Turns)}";
    }

    // ADR-0237 item 4: the count of the parent joints of the body that place it (tight, with a live parent), and the count of those
    // that the query gives as "fails".
    public static (int Count, int Fails) Parents(IReadOnlyList<JointRecord> joints, IReadOnlyList<LiveBody> bodies, Guid body, FreeMotionsInfo? motions = null)
    {
        ArgumentNullException.ThrowIfNull(joints);
        ArgumentNullException.ThrowIfNull(bodies);
        var count = joints.Count(joint => joint.ChildBodyId == body && joint.State == JointRecord.Tight && bodies.Any(other => other.Id == joint.ParentBodyId));
        var fails = motions?.Bodies.FirstOrDefault(item => item.BodyId == body)?.Constraints.Count(state => state.State == ConstraintStates.Fails) ?? 0;
        return (count, fails);
    }

    // Item 3: the free motions of the body from the joints on its path to its root, as the query GetFreeMotions gives them:
    // a pivot gives a turn, a slider a move, a planar joint two moves and a turn, and a fixed joint none.
    // ADR-0237 item 4: with the query, the counts come from its motions, so a body with several parent joints has the motions
    // that its joints leave together.
    public static (int Moves, int Turns) Free(IReadOnlyList<JointRecord> joints, IReadOnlyList<LiveBody> bodies, Guid body, FreeMotionsInfo? motions = null)
    {
        if (motions?.Bodies.FirstOrDefault(item => item.BodyId == body) is { } known)
            return (known.Motions.Count(motion => motion.Motion == FreeMotion.Move), known.Motions.Count(motion => motion.Motion == FreeMotion.Turn));
        var (moves, turns) = (0, 0);
        var seen = new HashSet<Guid>();
        for (var at = body; seen.Add(at) && TurnHandle.HolderOf(joints, bodies, at) is { } joint; at = joint.ParentBodyId)
        {
            (moves, turns) = joint.Kind switch
            {
                JointRecord.Pivot => (moves, turns + 1),
                JointRecord.Slider => (moves + 1, turns),
                JointRecord.Planar => (moves + 2, turns + 1),
                _ => (moves, turns),
            };
        }

        return (moves, turns);
    }

    // Item 3: "no free motion", or the count of the moves and of the turns, as "2 moves, 1 turn".
    public static string Motions(int moves, int turns)
    {
        if (moves == 0 && turns == 0)
            return NoMotionWords;
        var parts = new List<string>();
        if (moves > 0)
            parts.Add(moves == 1 ? "1 move" : $"{moves} moves");
        if (turns > 0)
            parts.Add(turns == 1 ? "1 turn" : $"{turns} turns");
        return string.Join(", ", parts);
    }
}
