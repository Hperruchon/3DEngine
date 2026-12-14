using Engine.Contracts.Joints;
using Engine.Core.Queries;

namespace ThreeDEngine.Desktop;

// ADR-0240 item 5 (phase R38b1, TASK-0553, the answer of the owner of 2026-12-14): the lines of the card "Status" of a body, from the
// joints, the bodies and the free motions of the query GetFreeMotions. The first line gives the state of the body and its free
// motions; each next line gives one parent constraint and its state, and a planar constraint that fails gives how far its face is.
// The card is presentation (ADR-0007): it reads and sends nothing, and it shows the angle in degrees.
internal static class ConstraintCard
{
    // One line of the card, and true for a constraint that fails, which the card shows in the colour of a contact.
    public sealed record Line(string Text, bool Fails);

    // Item 5: the text before the free motions are read.
    public const string ReadingText = "Reading the constraints";

    // Item 5: the lines of the card of the body. "free" for a body with no parent joint; else "fixed" or "partly fixed" with the
    // count of its moves and of its turns, then one line for each parent joint in the order of the query.
    public static IReadOnlyList<Line> Of(Guid body, IReadOnlyList<JointRecord> joints, IReadOnlyList<LiveBody> bodies, FreeMotionsInfo? motions, string unit)
    {
        ArgumentNullException.ThrowIfNull(joints);
        ArgumentNullException.ThrowIfNull(bodies);
        ArgumentNullException.ThrowIfNull(unit);
        if (motions?.Bodies.FirstOrDefault(item => item.BodyId == body) is not { } known)
            return [new Line(ReadingText, false)];

        var lines = new List<Line> { new(State(known), false) };
        foreach (var constraint in known.Constraints)
        {
            if (joints.FirstOrDefault(joint => joint.Id == constraint.JointId) is not { } joint)
                continue;
            var parent = bodies.FirstOrDefault(item => item.Id == joint.ParentBodyId) is { } found ? Name(found) : "a removed body";
            var text = $"{joint.Kind} on {parent}: {constraint.State}";
            if (constraint.Miss is { } miss)
                text += $", {Number(miss.Gap)} {unit} from its face, {Number(Math.Atan2(miss.Sin, miss.Cos) * 180 / Math.PI)}° off";
            lines.Add(new Line(text, constraint.State == ConstraintStates.Fails));
        }

        return lines;
    }

    // Item 5: the state of the body with its free motions, as "partly fixed: 2 moves, 1 turn".
    private static string State(BodyMotions body)
    {
        if (body.State != BodyMotions.PartlyFixed)
            return body.State;
        var moves = body.Motions.Count(motion => motion.Motion == FreeMotion.Move);
        var turns = body.Motions.Count(motion => motion.Motion == FreeMotion.Turn);
        var parts = new List<string>(2);
        if (moves > 0)
            parts.Add(moves == 1 ? "1 move" : $"{moves} moves");
        if (turns > 0)
            parts.Add(turns == 1 ? "1 turn" : $"{turns} turns");
        return $"{body.State}: {string.Join(", ", parts)}";
    }

    // The name of a body, as the list of the hidden bodies gives it.
    private static string Name(LiveBody body) => body.Name ?? $"{body.ShownKind} {body.ShownId.ToString()[..8]}";

    // A number with at most two decimals; -0 shows as 0.
    private static string Number(double x)
        => (Math.Round(x, 2, MidpointRounding.AwayFromZero) + 0.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
}
