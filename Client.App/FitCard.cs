using System.Globalization;
using Client.App.Ui;
using Design.Contracts.Fits;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Annex 4, "Window" (row B1.6, TASK-0669): the words of the check of the gaps. The client calculates no verdict: it gives the words and the
// numbers of CheckFits. A number never makes an answer better than it is: a gap that is too tight rounds down, and a missing length rounds up.
internal static class FitCard
{
    // The functions that a person can give with a touch. The other two need numbers that the app does not know.
    public static readonly IReadOnlyList<string> Offered = [.. FitRecord.Functions.Except([FitRecord.LockTurn, FitRecord.NeverTouch])];

    // The functions of two faces. Each other one has the two opposite faces too.
    public static bool TwoFaces(string function) => function is FitRecord.Rest or FitRecord.NeverTouch;

    public static string Name(string function, WindowTexts texts) => texts.Get(function switch
    {
        FitRecord.Rest => "fit.rest",
        FitRecord.SlideFine => "fit.slide-fine",
        FitRecord.SlideWide => "fit.slide-wide",
        FitRecord.TurnFine => "fit.turn-fine",
        FitRecord.TurnWide => "fit.turn-wide",
        FitRecord.Center => "fit.center",
        FitRecord.DropIn => "fit.drop-in",
        FitRecord.Press => "fit.press",
        FitRecord.LockTurn => "fit.lock-turn",
        FitRecord.NeverTouch => "fit.never-touch",
        _ => throw new ArgumentOutOfRangeException(nameof(function), function, "The window has no text for this function."),
    });

    // What each function that the window offers gives, in few words.
    public static string Hint(string function, WindowTexts texts) => texts.Get(function switch
    {
        FitRecord.Rest => "fit.hint-rest",
        FitRecord.SlideFine => "fit.hint-slide-fine",
        FitRecord.SlideWide => "fit.hint-slide-wide",
        FitRecord.TurnFine => "fit.hint-turn-fine",
        FitRecord.TurnWide => "fit.hint-turn-wide",
        FitRecord.Center => "fit.hint-center",
        FitRecord.DropIn => "fit.hint-drop-in",
        FitRecord.Press => "fit.hint-press",
        _ => throw new ArgumentOutOfRangeException(nameof(function), function, "The window has no text for this function."),
    });

    // What a good answer for each function says.
    private static string Good(string function, WindowTexts texts) => texts.Get(function switch
    {
        FitRecord.Rest => "fit.good-rest",
        FitRecord.SlideFine => "fit.good-slide-fine",
        FitRecord.SlideWide => "fit.good-slide-wide",
        FitRecord.TurnFine => "fit.good-turn-fine",
        FitRecord.TurnWide => "fit.good-turn-wide",
        FitRecord.Center => "fit.good-center",
        FitRecord.DropIn => "fit.good-drop-in",
        FitRecord.Press => "fit.good-press",
        FitRecord.LockTurn => "fit.good-lock-turn",
        FitRecord.NeverTouch => "fit.good-never-touch",
        _ => throw new ArgumentOutOfRangeException(nameof(function), function, "The window has no text for this function."),
    });

    public static string NameOf(Guid? id, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
        => bodies.FirstOrDefault(body => body.Id == id) is { } live ? live.Label : texts.Get("body.unnamed");

    public static AnswerCard.Answer Of(FitLine line, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
    {
        var rows = new List<AnswerCard.Row>();
        if (Numbers(line, texts) is { Length: > 0 } numbers)
            rows.Add(new(numbers, line.Verdict == Verdicts.Token(Verdict.Refused)));
        if (line.SideGaps is [var one, var two] && (line.Verdict == Verdicts.Token(Verdict.Good) || line.Reason == FitReason.Overlap))
            rows.Add(new(With(texts.Get("fit.sides"), Gap(one, line), Gap(two, line)), false));
        if (NotCounted(line, texts) is { } not)
            rows.Add(new(not, false));
        return new(Title(line, bodies, texts), Sentence(line, texts), rows);
    }

    // One line of the list: the function, the two parts, the word, and the numbers.
    public static string Row(FitLine line, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
        => line.Contacts is { } contacts
            ? With(texts.Get(contacts.Count == 1 ? "gaps.contact" : "gaps.contacts"), contacts.Count)
            : string.Join(" ", new[] { Title(line, bodies, texts) + ".", Sentence(line, texts), Numbers(line, texts), NotCounted(line, texts) }.Where(part => !string.IsNullOrEmpty(part)));

    // A pair that a person keeps and that has no line of the check: the app says nothing about it, so it is not verified.
    public static AnswerCard.Answer Kept(Guid a, Guid b, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
        => new($"{texts.Get("collision.kept")}, {With(texts.Get("fit.pair"), NameOf(a, bodies, texts), NameOf(b, bodies, texts))}", $"{texts.Get("fit.not-verified")} {texts.Get("collision.not-reported")}", []);

    // True for two parts that go one into the other with no function and no word of a person (ADR-0309 item 5).
    public static bool Collides(FitLine line) => line is { FitId: null, Contacts: null, OverlapVolume: not null, BodyIdA: not null, BodyIdB: not null } && line.Verdict == Verdicts.Token(Verdict.Refused);

    // A contact with no function that AddFit takes, or why it cannot.
    public static string Contact(FitContact contact, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
    {
        var pair = With(texts.Get("fit.pair"), NameOf(contact.BodyIdA, bodies, texts), NameOf(contact.BodyIdB, bodies, texts));
        return contact.Faces is null ? $"{pair}. {texts.Get(Why(contact.Reason))}" : pair;
    }

    // The first word is the word of the check.
    public static string Sentence(FitLine line, WindowTexts texts)
    {
        if (line.Verdict == Verdicts.Token(Verdict.Good) && line.Function is { } function)
            return $"{texts.Get("fit.good")} {Good(function, texts)}";
        if (line.Verdict == Verdicts.Token(Verdict.Refused))
        {
            var why = line switch
            {
                { OverlapVolume: { } volume } => With(texts.Get(line.FitId is null ? "fit.overlap" : "fit.overlap-elsewhere"), Up(volume)),
                { Reason: FitReason.TooTight, TooTightBy: { } by } => With(texts.Get("fit.too-tight"), Up(by)),
                { Reason: FitReason.TooWide, TooWideBy: { } by } => With(texts.Get(line.Function == FitRecord.Rest ? "fit.too-far" : "fit.too-wide"), Up(by)),
                { Overlap: { } deep } => With(texts.Get("fit.no-gap"), Up(deep)),
                _ => texts.Get("fit.overlap-unknown"),
            };
            return $"{texts.Get("fit.refused")} {why}";
        }

        // A pair that a person keeps says how much the two parts share, so it never hides a larger one.
        var shared = line is { Reason: FitReason.DeclaredOverlap, OverlapVolume: { } kept } ? " " + With(texts.Get("fit.overlap"), Up(kept)) : "";
        return $"{texts.Get("fit.not-verified")} {texts.Get(Why(line.Reason))}{shared}";
    }

    // The text of a reason with no number. A reason that this window does not know has its own text, and never a good word.
    public static string Why(string? reason) => reason switch
    {
        FitReason.NoFunction or FitReason.Contact => "fit.why-no-function",
        FitReason.EdgeOrPoint => "fit.why-edge",
        FitReason.MeshBody or FitReason.FreeForm => "fit.why-mesh",
        FitReason.LostFace => "fit.why-lost-face",
        FitReason.FaceOnTwoBodies => "fit.why-two-bodies",
        FitReason.OneBody => "fit.why-one-body",
        FitReason.BodyFault => "fit.why-body-fault",
        FitReason.RoundFace or FitReason.RoundFaceNear => "fit.why-round",
        FitReason.NoRadius => "fit.why-no-radius",
        FitReason.NotWhole => "fit.why-not-whole",
        FitReason.NoOppositeFace => "fit.why-no-opposite",
        FitReason.NotParallel => "fit.why-not-parallel",
        FitReason.NotFacing => "fit.why-not-facing",
        FitReason.NotASlot => "fit.why-not-a-slot",
        FitReason.NoRange => "fit.why-no-range",
        FitReason.NotInLine => "fit.why-not-in-line",
        FitReason.HoldNotCalculated => "fit.why-hold",
        FitReason.TurnNotCalculated => "fit.why-turn",
        FitReason.JointOpen => "fit.why-joint-open",
        FitReason.DeclaredOverlap => "fit.why-declared",
        FitReason.HiddenPart => "fit.why-hidden",
        FitReason.NearerPlace => "fit.why-nearer",
        FitReason.WorkLimit => "fit.why-work",
        _ => "fit.why-other",
    };

    public static string With(string text, params object?[] values) => string.Format(CultureInfo.CurrentUICulture, text, values);

    // A length to 0.001 mm, and 0.01 mm when the third digit is 0.
    public static string Length(double value) => Shown(Math.Round(value, 3));

    private static string Title(FitLine line, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
    {
        var pair = With(texts.Get("fit.pair"), NameOf(line.BodyIdA, bodies, texts), NameOf(line.BodyIdB, bodies, texts));
        return line switch
        {
            { Function: { } function } => $"{Name(function, texts)}, {pair}",
            { Reason: FitReason.DeclaredOverlap } => $"{texts.Get("collision.kept")}, {pair}",
            { OverlapVolume: not null } => $"{texts.Get("collision.title")}, {pair}",
            _ => pair,
        };
    }

    private static string Numbers(FitLine line, WindowTexts texts)
    {
        var parts = new List<string>();
        // "Never touch" has its minimum on each side, so the smaller side shows and not the total.
        if (line is { Function: FitRecord.NeverTouch, TotalGap: { } both })
            parts.Add(With(texts.Get("fit.nearest"), Gap(line.SideGaps?.Min() ?? both / 2, line)));
        else if (line.TotalGap is { } gap && !(line.Function == FitRecord.Rest && line.Verdict == Verdicts.Token(Verdict.Good)))
            parts.Add(With(texts.Get("fit.gap"), Gap(gap, line)));
        else if (line.NearestDistance is { } near)
            parts.Add(With(texts.Get("fit.nearest"), Length(near)));
        if (line.AxisDistance is { } axis)
            parts.Add(With(texts.Get("fit.axis"), Up(axis)));
        if (line is { GapFrom: { } from, GapTo: { } to })
            parts.Add(With(texts.Get("fit.gap-range"), Length(from), Length(to)));
        if (line.Function != FitRecord.Rest && line.Minimum is { } low)
            parts.Add(line.Maximum is { } high ? With(texts.Get("fit.range"), Least(low, line), line.Reason == FitReason.TooWide ? Down(high) : Length(high)) : With(texts.Get("fit.least"), Least(low, line)));
        return string.Join(" ", parts);
    }

    private static string? NotCounted(FitLine line, WindowTexts texts) => line.NotCounted switch
    {
        null => null,
        "the travel" => texts.Get("fit.not-counted-travel"),
        "the turn" => texts.Get("fit.not-counted-turn"),
        "the way in" => texts.Get("fit.not-counted-way-in"),
        "the movement" => texts.Get("fit.not-counted-movement"),
        "the corners" => texts.Get("fit.not-counted-corners"),
        var other => With(texts.Get("fit.not-counted"), other),
    };

    private static string Least(double low, FitLine line) => line.Reason == FitReason.TooTight ? Up(low) : Length(low);

    // A refused gap never rounds to its limit, and the limit never rounds to the gap.
    private static string Gap(double gap, FitLine line) => line.Reason switch
    {
        FitReason.TooTight or FitReason.Overlap => Down(gap),
        FitReason.TooWide => Up(gap),
        _ => Length(gap),
    };

    internal static string Down(double value) => Shown(Math.Floor(Clean(value) * 1000) / 1000);

    internal static string Up(double value) => Shown(Math.Ceiling(Clean(value) * 1000) / 1000);

    // Without the last digits of a subtraction, so 0.33 does not show as 0.329.
    private static double Clean(double value) => Math.Round(value, 7);

    private static string Shown(double value) => WindowTexts.Number((value + 0.0).ToString("0.00#", CultureInfo.InvariantCulture));
}
