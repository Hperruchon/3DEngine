using System.Globalization;
using Client.App.Ui;
using Design.Contracts.Making;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Bars;
using Design.Values;

namespace Client.App;

// Row B5.7 (TASK-0692, docs/design/sheets/resistance.md, A9): the card of the catch, from the answer of CheckCatch. The first word of each line is its
// word, so no colour carries it alone. Each number goes to the safe side when it loses its last digits.
internal static class CatchCard
{
    // What the lid does at one angle of the slider.
    internal enum Motion
    {
        Stays,
        Depends,
        Slides,
    }

    public static AnswerCard.Answer Of(CatchChecks asked, WindowTexts texts)
    {
        ArgumentNullException.ThrowIfNull(asked);
        ArgumentNullException.ThrowIfNull(texts);
        var title = texts.Get("catch.title");
        if (asked.Stopped)
            return new(title, texts.Get("catch.stopped"), []);
        if (asked.Now is not { Answer: { } answer, Plan: { } plan } now)
            return new(title, texts.Get("strength.running"), []);

        // The first line that is not good speaks, and the load only after the others: it asks what the person puts on the lid.
        var first = answer.Lines.Where(line => line.Name != CatchWords.Contents).FirstOrDefault(line => !Good(line)) ?? answer.Lines[0];
        var rows = answer.Lines.Where(line => line != first && !(line.Name == CatchWords.Gap && Good(line)))
            .Select(line => new AnswerCard.Row(Sentence(line, now, texts), line.Verdict == Verdicts.Token(Verdict.Refused))).ToList();
        if (Line(answer, CatchWords.Contents) is not null && plan.Slit is { } slit)
            rows[^1] = rows[^1] with { Text = $"{rows[^1].Text} {With(texts.Get("catch.slits"), Up(slit, 1))}" };
        var last = SideArms.WordOfRepeatedShake == Verdict.NotVerified && Line(answer, CatchWords.Contents) is not null ? " " + texts.Get("catch.shake") : string.Empty;
        rows.Add(new(texts.Get("strength.not-counted") + last, false));
        return new(title, Sentence(first, now, texts), rows) { Does = Does(first, now, texts) };
    }

    // The word of the whole answer for the list of the checks: only a whole answer that is good is good.
    public static CheckList.Sign SignOf(CatchChecks asked) => asked.Now?.Answer?.Verdict is not { } word ? CheckList.Sign.NotVerified
        : word == Verdicts.Token(Verdict.Good) ? CheckList.Sign.Good : word == Verdicts.Token(Verdict.Refused) ? CheckList.Sign.Refused : CheckList.Sign.NotVerified;

    // True when the person must say how the part is filled before the app can say more.
    public static bool AsksFilling(CatchCheckInfo answer) => Line(answer, CatchWords.Falls)?.Reason is CatchWords.LowFilling or CatchWords.Filling;

    // The empty box at an angle of the slider, or null when nobody knows what holds the lid. With a catch the friction is not in the answer, so each
    // friction from 0 to 1 counts. The numbers lost their proof on the way to the card, so the lid stays only when the
    // answer itself is good. Over 90 degrees the lid slides again on the other side of its groove, as below it.
    public static Motion? At(CatchCheckInfo answer, float degrees)
    {
        if (Line(answer, CatchWords.Falls) is not { } falls)
            return null;
        var angle = degrees > 90 ? 180 - degrees : degrees;
        if (Number(falls, CatchWords.Slides) is { Low: { } from, High: { } to })
            return angle < from ? Motion.Stays : angle > to ? Motion.Slides : Motion.Depends;
        if (Number(falls, CatchWords.Hold) is not { Low: { } low, High: { } high } || Number(falls, CatchWords.Weight) is not { Low: { } light, High: { } heavy })
            return null;
        var lid = new LowHigh(light / FreeFall.Gravity, null, heavy / FreeFall.Gravity, ValueState.Chosen);
        var pull = Catch.PullN(lid, LowHigh.Exact(0), LowHigh.Exact(0), new(0, null, 1, ValueState.Chosen), LowHigh.Exact(angle));
        return pull.Low > high ? Motion.Slides : degrees == 0 || (Good(falls) && Catch.WordOfHold(pull, new(low, null, high, ValueState.Chosen)) == Verdict.Good) ? Motion.Stays : Motion.Depends;
    }

    private static (string, WindowAction)? Does(CatchLine line, CatchChecks.Reading now, WindowTexts texts) => line.Reason switch
    {
        CatchWords.NoCatch => (texts.Get("catch.add"), new AddCatchAction()),
        CatchWords.NoMaterial or CatchWords.NoWay when Missing(line, now) is { } body => (texts.Get("catch.choose"), new ChooseCatchMaterialAction(body)),
        _ => null,
    };

    // The lid when it has no material, or else the box.
    private static Guid? Missing(CatchLine line, CatchChecks.Reading now)
        => line.Reason == CatchWords.NoWay || now.Of(now.Plan!.Lid)?.MaterialId is null ? now.Plan!.Lid : now.Plan.Body;

    private static string Sentence(CatchLine line, CatchChecks.Reading now, WindowTexts texts)
    {
        string Say(string key, params object[] values) => With(texts.Get(key), values);
        var why = texts.Get(Decides(line.Reason));
        if (line.Verdict == Verdicts.Token(Verdict.NotVerified))
            return Say("strength.not-verified", line.Reason == CatchWords.NoMaterial && Missing(line, now) == now.Plan!.Body ? texts.Get("catch.no-material-box") : texts.Get(Why(line.Reason)));
        var word = Verdicts.Of(line.Verdict);
        CatchNumber? Of(string name) => Number(line, name);
        switch (line.Name)
        {
            case CatchWords.Falls when word == Verdict.Good:
                return Say("catch.holds", Down(Of(CatchWords.Times)!.Low!.Value, 1));
            case CatchWords.Falls when word == Verdict.Depends:
                return line.Reason == CatchWords.Filling ? texts.Get("catch.depends-filling") : line.Reason == CatchWords.LowFilling ? Say("strength.not-verified", texts.Get(Why(line.Reason))) : Say("catch.depends", why);
            case CatchWords.Falls:
                return line.Reason == CatchWords.NoCatch && Of(CatchWords.Slides) is { Low: { } from, High: { } to } ? Say("catch.slides", Near(from), Near(to))
                    : line.Reason == CatchWords.NothingBends && Of(CatchWords.Stuck) is { Low: { } stuck } ? Say("catch.nothing-bends", Down(stuck, 2)) : texts.Get("catch.weak");
            case CatchWords.Opens:
                var (opening, closing) = (Of(CatchWords.OpeningForce)!, Of(CatchWords.ClosingForce)!);
                return word == Verdict.Good && now.Plan!.Loaded?.Kind == CutForLidCommand.Clip
                    ? Say("catch.opens-closes", Down(opening.Low!.Value, 1), Up(opening.High!.Value, 1), Down(closing.Low!.Value, 1), Up(closing.High!.Value, 1))
                    : word == Verdict.Good ? Say("catch.opens", Up(opening.High!.Value, 1))
                    : word == Verdict.Depends ? Say("catch.opens-depends", why) : Say("catch.opens-refused", Down(Math.Max(opening.Low ?? 0, closing.Low ?? 0), 1));
            case CatchWords.Breaks:
                var (stretch, limit) = (Of(CatchWords.Stretch)!, Of(CatchWords.Limit)!);
                var ends = limit.Low is { } low ? Down(100 * low, 3) : "?";
                return line.Reason == CatchWords.SlitEnd ? texts.Get("catch.slit-end")
                    : word == Verdict.Good ? Say("catch.bends", Up(100 * stretch.High!.Value, 3), ends)
                    : word == Verdict.Depends ? Say("catch.bends-depends", why) : Say("catch.breaks", Down(100 * (stretch.Low ?? 0), 3), ends);
            case CatchWords.Contents:
                var sure = Of(CatchWords.SureMass)?.Low is { } mass ? Down(mass, 0) : "0";
                return Say(word == Verdict.Good ? "catch.load-good" : word == Verdict.Depends ? "catch.load" : "catch.load-refused", sure);
            default:
                return Say(word == Verdict.Depends ? "catch.gap-depends" : "catch.gap-refused");
        }
    }

    // What decides, as the start of a sentence.
    private static string Decides(string? reason) => reason switch
    {
        CatchWords.Filling => "catch.by-filling",
        CatchWords.Friction => "catch.by-friction",
        CatchWords.Bump or CatchWords.Corners => "catch.by-bump",
        CatchWords.SidePlay => "catch.by-play",
        CatchWords.Length or CatchWords.Along or CatchWords.Across => "catch.by-arms",
        _ => "catch.by-material",
    };

    private static string Why(string? reason) => reason switch
    {
        CatchWords.NoMaterial => "catch.no-material",
        CatchWords.LowFilling => "strength.why-low-filling",
        CatchWords.MissingValue => "strength.why-missing-value",
        CatchWords.NoWay => "catch.no-way",
        CatchWords.NoError or CatchWords.SidePlay => "catch.no-play",
        CatchWords.NotClosed or CatchWords.NotInPlace or CatchWords.OtherJoint => "catch.not-closed",
        CatchWords.LayersAcross => "catch.layers",
        _ => "catch.other-shape",
    };

    private static bool Good(CatchLine line) => line.Verdict == Verdicts.Token(Verdict.Good);

    private static CatchLine? Line(CatchCheckInfo answer, string name) => answer.Lines.FirstOrDefault(line => line.Name == name);

    private static CatchNumber? Number(CatchLine line, string name) => line.Numbers.FirstOrDefault(number => number.Name == name);

    private static string With(string text, params object[] values) => string.Format(CultureInfo.CurrentUICulture, text, values);

    private static string Near(double value) => WindowTexts.Number(Math.Round(value).ToString("0", CultureInfo.InvariantCulture));

    private static string Down(double value, int decimals) => Text(Catch.RoundedDown(value, decimals), decimals);

    private static string Up(double value, int decimals) => Text(-Catch.RoundedDown(-value, decimals), decimals);

    private static string Text(double value, int decimals) => WindowTexts.Number((value == 0 ? 0 : value).ToString("0." + new string('#', decimals), CultureInfo.InvariantCulture));
}
