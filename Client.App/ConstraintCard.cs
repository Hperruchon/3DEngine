using System.Globalization;
using Client.App.Ui;
using Design.Contracts.Joints;
using Design.Core.Queries;

namespace Client.App;

// ADR-0240 item 5 (phase R38b1, TASK-0553, the answer of the owner of 2026-12-14): the answer "Status" of a body, from the joints, the
// bodies and the free motions of the query GetFreeMotions. The sentence gives the state of the body and its free motions; each line gives
// one parent constraint and its state, and a planar constraint that fails gives how far its face is. The answer is presentation
// (ADR-0007): it reads and sends nothing, and it shows the angle in degrees. ADR-0601: AnswerCard draws it, in the language of the person.
internal static class ConstraintCard
{
    // The name of the tool on the ring and in the command line.
    public static string Label(WindowTexts texts) => texts.Get("status.open");

    // Item 5: the answer of the body, with one line for each parent joint in the order of the query.
    public static AnswerCard.Answer Of(Guid body, IReadOnlyList<JointRecord> joints, IReadOnlyList<LiveBody> bodies, FreeMotionsInfo? motions, string unit, WindowTexts texts)
    {
        ArgumentNullException.ThrowIfNull(joints);
        ArgumentNullException.ThrowIfNull(bodies);
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(texts);
        var title = With(texts.Get("status.title"), Name(body, bodies, texts));
        if (motions?.Bodies.FirstOrDefault(item => item.BodyId == body) is not { } known)
            return new AnswerCard.Answer(title, texts.Get("status.reading"), []);

        var rows = new List<AnswerCard.Row>();
        foreach (var constraint in known.Constraints)
        {
            if (joints.FirstOrDefault(joint => joint.Id == constraint.JointId) is not { } joint)
                continue;
            var kind = texts.Get(joint.Kind switch
            {
                JointRecord.Fixed => "status.fixed-joint",
                JointRecord.Pivot => "status.pivot",
                JointRecord.Slider => "status.slider",
                JointRecord.Planar => "status.planar",
                JointRecord.Ball => "status.ball",
                JointRecord.TurningSlide => "status.turning-slide",
                _ => throw new ArgumentException("The window has no text for this kind of a joint."),
            });
            var state = texts.Get(constraint.State switch
            {
                ConstraintStates.Fails => "status.fails",
                ConstraintStates.Holds => "status.holds",
                _ => "status.places",
            });
            var text = With(texts.Get("status.joint"), kind, Name(joint.ParentBodyId, bodies, texts), state);
            if (constraint.Miss is { } miss)
            {
                var (gap, angle) = (Number(Math.Abs(miss.Gap)), Number(Math.Atan2(miss.Sin, miss.Cos) * 180 / Math.PI));
                if (gap != "0")
                    text += With(texts.Get(miss.Gap < 0 ? "status.near" : "status.far"), gap, unit);
                if (angle != "0")
                    text += With(texts.Get("status.turned"), angle);
            }

            rows.Add(new AnswerCard.Row(text, constraint.State == ConstraintStates.Fails));
        }

        return new AnswerCard.Answer(title, State(known, texts), rows);
    }

    // Item 5: the state of the body with its free motions, as "Free motions: 2 moves, 1 turn."
    private static string State(BodyMotions body, WindowTexts texts)
    {
        if (body.State != BodyMotions.PartlyFixed)
            return texts.Get(body.State == BodyMotions.Fixed ? "status.fixed" : "status.free");
        var moves = body.Motions.Count(motion => motion.Motion == FreeMotion.Move);
        var turns = body.Motions.Count(motion => motion.Motion == FreeMotion.Turn);
        var parts = new List<string>(2);
        if (moves > 0)
            parts.Add(With(texts.Get(moves == 1 ? "status.move" : "status.moves"), moves));
        if (turns > 0)
            parts.Add(With(texts.Get(turns == 1 ? "status.turn" : "status.turns"), turns));
        return With(texts.Get("status.partly"), string.Join(", ", parts));
    }

    // The name of a body, as the list of the hidden bodies gives it.
    private static string Name(Guid id, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
        => bodies.FirstOrDefault(item => item.Id == id) is { } body ? body.Label : texts.Get("status.removed-body");

    private static string With(string text, params object[] values) => string.Format(CultureInfo.CurrentUICulture, text, values);

    // A number with at most two decimals, in the form of the language; -0 shows as 0.
    private static string Number(double x)
        => (Math.Round(x, 2, MidpointRounding.AwayFromZero) + 0.0).ToString("0.##", CultureInfo.CurrentUICulture);
}
