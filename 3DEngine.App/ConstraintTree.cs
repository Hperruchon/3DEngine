using Engine.Contracts.Joints;

namespace ThreeDEngine.Desktop;

// ADR-0232 item 2 (phase R38a, TASK-0544): one row of the structure view: the body, its depth in the tree of the joints (0 for a
// body that no joint holds), and the words of its constraint, or null for a body that no joint holds.
internal sealed record ConstraintRow(Guid Body, int Depth, string? Tag);

// ADR-0232 items 2 and 3: the tree of the structure view. Each body comes under the body that holds it, in the order of the log
// of the joints, and the roots keep the order of the bodies. A joint holds its child when it is tight and its parent is live
// (TurnHandle.HolderOf, as JointTree.HolderOf in the engine), so a loose joint holds nothing. The tree is presentation: it reads
// the joints of the window and sends nothing.
internal static class ConstraintTree
{
    public const string AsPlacedWords = "as placed";
    public const string NoMotionWords = "no free motion";

    public static IReadOnlyList<ConstraintRow> Of(IReadOnlyList<JointRecord> joints, IReadOnlyList<LiveBody> bodies)
    {
        ArgumentNullException.ThrowIfNull(joints);
        ArgumentNullException.ThrowIfNull(bodies);
        var holders = bodies.ToDictionary(body => body.Id, body => TurnHandle.HolderOf(joints, bodies, body.Id));
        var rows = new List<ConstraintRow>();
        var seen = new HashSet<Guid>();

        void Walk(Guid body, int depth)
        {
            if (!seen.Add(body))
                return;
            rows.Add(new ConstraintRow(body, depth, holders[body] is { } joint ? Tag(joint, Free(joints, bodies, body)) : null));
            foreach (var child in joints.Where(joint => joint.ParentBodyId == body && holders.TryGetValue(joint.ChildBodyId, out var holder) && holder?.Id == joint.Id))
                Walk(child.ChildBodyId, depth + 1);
        }

        foreach (var body in bodies.Where(body => holders[body.Id] is null))
            Walk(body.Id, 0);
        // A tree with a loop, which the engine refuses, still shows each body once.
        foreach (var body in bodies.Where(body => !seen.Contains(body.Id)))
            Walk(body.Id, 0);
        return rows;
    }

    // Item 3: the kind, "as placed" for a joint that AddJoint made with the option asPlaced, and the free motions of the body.
    public static string Tag(JointRecord joint, (int Moves, int Turns) free)
    {
        ArgumentNullException.ThrowIfNull(joint);
        return $"{joint.Kind}{(joint.AsPlaced ? ", " + AsPlacedWords : string.Empty)} · {Motions(free.Moves, free.Turns)}";
    }

    // Item 3: the free motions of the body from the joints on its path to its root, as the query GetFreeMotions gives them:
    // a pivot gives a turn, a slider a move, a planar joint two moves and a turn, and a fixed joint none.
    public static (int Moves, int Turns) Free(IReadOnlyList<JointRecord> joints, IReadOnlyList<LiveBody> bodies, Guid body)
    {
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
