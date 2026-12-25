using System.Globalization;
using Client.App.Ui;
using Design.Contracts;
using Design.Core;
using Design.Core.Queries;
using Design.Mechanics.Bars;
using Design.Values;

namespace Client.App;

// ADR-0803 item 10 (row S4.1, TASK-1617): the card of the question "does it hold", from the answer of CheckBending. Before the answer, the card says
// what to touch. The first word is the word of the answer, so no colour carries it alone (docs/design/sheets/resistance.md, A9). Each number
// goes to the safe side when it loses its last digits.
internal static class BendingCard
{
    public static AnswerCard.Answer Of(LiveBody body, bool pushed, bool held, double forceN, QueryResult<BendingInfo>? answer, WindowTexts texts)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(texts);
        var name = body.Name ?? $"{body.ShownKind} {body.ShownId.ToString()[..8]}";
        var title = With(texts.Get("strength.title"), name);
        if (!held || answer is null)
            return new(title, texts.Get(held ? "strength.running" : pushed ? "strength.tap-held" : "strength.tap-push"), []);
        // The pad and the taps give no wrong question, so an answer with no result is a calculation that stopped.
        if (answer.Result is not { } info)
            return new(title, With(texts.Get("strength.not-verified"), texts.Get("reason.run-failed")), []);

        var rows = new List<AnswerCard.Row>();
        var refused = info.Verdict == Verdicts.Token(Verdict.Refused);
        if (refused)
            rows.Add(new(texts.Get("strength.thicker"), true));
        if (info is { BendLow: { } low, BendHigh: { } high })
            rows.Add(new(With(texts.Get("strength.bend"), Down(low, 2), Up(high, 2)), false));
        if (info.Bar is { } bar)
            rows.Add(new(With(texts.Get("strength.bar"), Near(bar.Length), Near(bar.Width), Near(bar.Thickness)), false));
        if (info.GoodForce is { } good && good < forceN)
            rows.Add(new(With(texts.Get("strength.sure"), Force(good)), false));
        rows.Add(new(texts.Get("strength.not-counted"), false));
        return new(title, Sentence(info, name, forceN, refused, texts), rows);
    }

    private static string Sentence(BendingInfo info, string name, double forceN, bool refused, WindowTexts texts)
    {
        var force = Number(forceN, "0.###");
        if (info.Verdict == Verdicts.Token(Verdict.Good))
            return With(texts.Get("strength.good"), force, Up(100 * info.StrainHigh!.Value, 3), Down(100 * info.StrainLimit!.Value, 3));
        if (refused)
            return With(texts.Get("strength.refused"), force);
        if (info.Verdict == Verdicts.Token(Verdict.Depends))
        {
            // The radius is the one that the person draws. A very thin part has no such radius.
            var corners = info is { CornerFrom: { } from, CornerTo: { } to } && Math.Ceiling(from * 100) <= Math.Floor(to * 100) ? (Up(from, 2), Down(to, 2)) : default((string From, string To)?);
            return info.Decides != HeldBar.Corner ? With(texts.Get(Decides(info.Decides)), force)
                : corners is { } round ? With(texts.Get("strength.depends-corner"), round.From, round.To) : texts.Get("strength.depends-corner-thin");
        }

        return With(texts.Get("strength.not-verified"), With(texts.Get(Why(First(info))), name));
    }

    // The reason that the card says, or null for another word.
    internal static string? First(BendingInfo? info) => info is null ? null : BendingWords.Reasons.FirstOrDefault(info.Reasons.Contains);

    private static string Decides(string? decides) => decides switch
    {
        HeldBar.Filling => "strength.depends-filling",
        HeldBar.Holder => "strength.depends-holder",
        HeldBar.Length => "strength.depends-length",
        _ => "strength.depends-material",
    };

    // The sentence of a reason. A reason with no sentence of its own says that the calculation does not know the shape.
    internal static string Why(string? reason) => reason switch
    {
        BendingWords.NoMaterial => "strength.why-no-material",
        BendingWords.LowFilling => "strength.why-low-filling",
        BendingWords.MissingValue => "strength.why-missing-value",
        BendingWords.RoundFace => "strength.why-round-face",
        BendingWords.OffPart => "strength.why-off-part",
        BendingWords.AlongBar => "strength.why-along-bar",
        BendingWords.NotOnFace => "strength.why-not-on-face",
        BendingWords.Curved => "strength.why-curved",
        BendingWords.Shoulder => "strength.why-shoulder",
        BendingWords.ThinBody => "strength.why-thin-body",
        BendingWords.Pieces => "strength.why-pieces",
        BendingWords.HeldElsewhere => "strength.why-held-elsewhere",
        HeldBar.Short => "strength.why-short",
        HeldBar.Wide => "strength.why-wide",
        HeldBar.Hole => "strength.why-hole",
        HeldBar.NotStraight or HeldBar.Askew => "strength.why-not-straight",
        HeldBar.Beside => "strength.why-beside",
        HeldBar.LargeBend => "strength.why-large-bend",
        HeldBar.Sideways or HeldBar.ThinWall => "strength.why-folds",
        _ => "strength.why-other",
    };

    private static string Down(double value, int digits) => Rounded(value, digits, Math.Floor);

    private static string Up(double value, int digits) => Rounded(value, digits, Math.Ceiling);

    private static string Rounded(double value, int digits, Func<double, double> round)
    {
        var scale = digits == 2 ? 100 : 1000;
        return Number(round(value * scale) / scale, digits == 2 ? "0.00" : "0.000");
    }

    private static string Near(double value) => Number(value, "0.#");

    // Two digits, down.
    private static string Force(double value)
    {
        var scale = 1.0;
        while (value * scale < 10)
            scale *= 10;
        while (value * scale >= 100)
            scale /= 10;
        return Number(Math.Floor(value * scale) / scale, "0.######");
    }

    private static string Number(double value, string form) => WindowTexts.Number(value.ToString(form, CultureInfo.InvariantCulture));

    private static string With(string text, params object?[] values) => string.Format(CultureInfo.CurrentUICulture, text, values);
}
