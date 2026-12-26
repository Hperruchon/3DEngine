using Client.App.Ui;
using Design.Contracts;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Solid;

namespace Client.App;

// Row S8.11 (TASK-1691): the text of the answer about a whole part. It never says "good": each answer of CheckStrength is "not verified" until row S8.14.
internal static class StrengthCard
{
    public static AnswerCard.Answer Of(LiveBody body, CalculationRun? run, ErrorDetail? refusal, bool detail, WindowTexts texts)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(texts);
        var title = BendingCard.With(texts.Get("strength.title"), body.Label);
        string NotVerified(string reason) => BendingCard.With(texts.Get("strength.not-verified"), BendingCard.With(reason, body.Label));

        if ((refusal ?? run?.Error) is { } error)
            return new(title, NotVerified(error.Code == DiagnosticCodes.StrengthMemory ? SolidTexts.Of(SolidFault.TooLarge) : texts.Get("reason.run-failed")), []);
        if (run is null or { State: RunState.Waiting or RunState.Running })
        {
            var done = run?.Partial?.Lines.SelectMany(line => line.Numbers).FirstOrDefault(number => number.Name == StrengthWords.GridsDone)?.Value;
            return new(title, done is { } grids ? BendingCard.With(texts.Get("strength.grid-of"), Math.Min(grids + 1, 3), 3) : texts.Get("strength.running"), []);
        }

        if (run.Result?.Answer.Lines is not { } lines)
            return new(title, NotVerified(texts.Get("reason.run-failed")), []);

        var reasons = lines.Where(line => line.Reason is not null).OrderBy(Rank).Select(line => Why(line, texts)).Distinct().ToList();
        var numbers = lines.SelectMany(line => line.Numbers.Select(number => (line.Name, number))).ToLookup(one => (one.Name, one.number.Name), one => one.number.Value);
        double? Value(string line, string number) => numbers[(line, number)] is var found && found.Any() ? found.First() : null;

        var rows = new List<string>();
        if (detail)
        {
            foreach (var (grid, at) in new[] { StrengthWords.Coarse, StrengthWords.Middle, StrengthWords.Fine }.Select((grid, at) => (grid, at + 1)))
            {
                if (Value(StrengthWords.Bend, grid) is { } movement)
                    rows.Add(BendingCard.With(texts.Get("strength.grid"), at, BendingCard.Number(movement, "0.####")));
            }
        }
        else
        {
            if (Value(StrengthWords.Bend, StrengthWords.Movement) is { } movement && Value(StrengthWords.Bend, StrengthWords.MovementHigh) is { } most)
                rows.Add(BendingCard.With(texts.Get("strength.bend"), BendingCard.Down(Math.Max(0, movement - (Value(StrengthWords.Bend, StrengthWords.GridError) ?? movement)), 3), BendingCard.Up(most, 3)));
            if (Value(StrengthWords.Strength, StrengthWords.StressWhereKnown) is { } stress && Value(StrengthWords.Strength, StrengthWords.StressHigh) is { } high)
                rows.Add(BendingCard.With(texts.Get("strength.most-loaded"), BendingCard.Down(Math.Max(0, (2 * stress) - high), 2), BendingCard.Up(high, 2)));
            // The other reasons, as many as the card holds with the line of what is not counted.
            rows.AddRange(reasons.Skip(1).Take(AnswerCard.MostRows - 1 - rows.Count));
        }

        rows.Add(texts.Get("strength.not-counted"));
        return new(title, NotVerified(reasons.FirstOrDefault() ?? texts.Get("strength.why-no-limit")), [.. rows.Select(row => new AnswerCard.Row(row, false))])
        {
            Does = Value(StrengthWords.Bend, StrengthWords.Coarse) is null ? null : (texts.Get(detail ? "strength.summary" : "strength.detail"), new StrengthDetailAction()),
        };
    }

    // The value of the piece that the person tapped, or what to do before a tap.
    public static string Point(BentPiece? piece, WindowTexts texts) => piece switch
    {
        null => texts.Get("strength.tap-point"),
        { Stress: { } stress } => BendingCard.With(texts.Get("strength.point"), BendingCard.Number(stress.SizeMPa, "0.##"), BendingCard.Up(stress.ErrorMPa, 2)),
        _ => BendingCard.With(texts.Get("strength.not-verified"), piece.Fault is { } fault ? Solid(fault, null, texts) : texts.Get("strength.why-other")),
    };

    // A thing that is missing comes first, then what the calculation cannot know, and then what nobody asked.
    private static int Rank(ResultLine line) => line switch
    {
        { Name: StrengthWords.Bend, Reason: StrengthWords.NoLimit } => 7,
        { Name: StrengthWords.Bend } => 1,
        { Name: StrengthWords.Strength, Reason: StrengthWords.StrengthMissing } => 3,
        { Name: StrengthWords.Strength } => 6,
        { Name: StrengthWords.Stress, Reason: StrengthWords.OneInstant } => 4,
        { Name: StrengthWords.Stress } => line.Reason == StrengthWords.Of(SolidFault.BesideASupport) ? 5 : 2,
        _ => 0,
    };

    private static string Why(ResultLine line, WindowTexts texts)
    {
        double? Value(string name) => line.Numbers.FirstOrDefault(number => number.Name == name)?.Value;
        foreach (var fault in Enum.GetValues<SolidFault>())
        {
            if (StrengthWords.Of(fault) == line.Reason)
                return Solid(fault, Value(StrengthWords.NotReadUpTo), texts);
        }

        return line switch
        {
            { Reason: StrengthWords.OneInstant } => BendingCard.With(texts.Get("strength.why-instants"), Value(StrengthWords.Instants)),
            { Reason: StrengthWords.NoHeldFace } => SolidTexts.Of(SolidFault.NotHeld),
            { Name: StrengthWords.Motion } => texts.Get("strength.why-motion"),
            _ => texts.Get(line.Reason switch
            {
                StrengthWords.NoLimit => "strength.why-no-limit",
                StrengthWords.StrengthMissing => "strength.why-strength-missing",
                StrengthWords.NoForce => "strength.why-no-force",
                StrengthWords.ForceOnHeldFace => "strength.why-force-on-held",
                StrengthWords.NoBody or StrengthWords.FaceGone or StrengthWords.FaceNotFound => "strength.why-gone",
                StrengthWords.StressNotVerified => "strength.why-not-compared",
                StrengthWords.NotClosed => "strength.why-not-closed",
                StrengthWords.LargeBend => "strength.why-large-bend",
                InertiaWords.NoMaterial => "strength.why-no-material",
                InertiaWords.FillingUnknown => "strength.depends-filling",
                BendingWords.NoMaterial or BendingWords.MissingValue or BendingWords.LowFilling => BendingCard.Why(line.Reason),
                _ => line.Name == StrengthWords.Load ? "strength.why-motion" : "strength.why-other",
            }),
        };
    }

    private static string Solid(SolidFault fault, double? notReadMm, WindowTexts texts)
        => fault != SolidFault.BesideASupport ? SolidTexts.Of(fault)
            : notReadMm is { } most ? BendingCard.With(texts.Get("strength.beside-support"), BendingCard.Up(most, 2)) : texts.Get("strength.beside-support-point");
}
