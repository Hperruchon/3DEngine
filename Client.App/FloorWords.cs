using System.Globalization;
using Client.App.Ui;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Row S7.13 (TASK-1688): the plain words of the lines of CheckStance. The word itself is never changed here: a line that this list does not know has a text that says so.
internal static class FloorWords
{
    public enum Help { None, PutUnder, Shape, Material, Grip }

    public static string Surface(WindowTexts texts, string? surface) => texts.Get(surface switch { "pla" => "floor.surface.pla", "petg" => "floor.surface.petg", "steel" => "floor.surface.steel", _ => "floor.surface.unknown" });

    public const string Grip = "the grip of the floor";

    private const string Limits = "what it can take", Runs = "a small change of the start", Loads = "the load on each place", Need = "the friction that it needs";

    // The start of the name or of the reason of a line, its text, and what the button can do.
    private static readonly (string Start, string Text, Help Help)[] Known =
    [
        ("a part goes into the floor", "floor.why.into", Help.PutUnder),
        ("no part touches the floor", "floor.why.no-touch", Help.PutUnder),
        ("the faces of a body are in the floor", "floor.why.beside", Help.Shape),
        ("a body seems round", "floor.why.round", Help.Shape),
        ("nobody knows with which shape", "floor.why.shape", Help.Shape),
        ("a round face of a body has no known form", "floor.why.shape", Help.Shape),
        ("the contact shape of a body was given for another shape", "floor.why.old-shape", Help.Shape),
        ("the shape of a body has a fault", "floor.why.fault", Help.None),
        ("the file of a body holds more than one piece", "floor.why.fault", Help.None),
        ("another body is near", "floor.why.near", Help.None),
        ("a moving part can touch a body", "floor.why.near", Help.None),
        ("a body that no tight joint holds is too far", "floor.why.near", Help.None),
        ("a body near the machine with the role excluded", "floor.why.role", Help.None),
        ("a body does not count in the mass", "floor.why.role", Help.None),
        ("the mass of a body that does not count", "floor.why.role", Help.None),
        ("the mass of a body is not known", "floor.why.no-mass", Help.Material),
        ("the highest mass of a body is not known", "floor.why.mass", Help.None),
        ("the mass of a body is not sure", "floor.why.mass", Help.None),
        ("a spring", "floor.why.spring", Help.None),
        ("a motor, a spring or a transmission has a value", "floor.why.drive", Help.None),
        ("the motion, a motor", "floor.why.drive", Help.None),
        ("the hold of a joint", "floor.why.hold", Help.None),
        ("a joint", "floor.why.joint", Help.None),
        ("the value of a joint", "floor.why.joint", Help.None),
        ("a body can still slide on its face", "floor.why.joint", Help.None),
        ("joined bodies that can move", "floor.why.joint", Help.None),
        ("it tips when", "floor.why.lean", Help.None),
        ("its mass centre is outside", "floor.why.outside", Help.None),
        ("it touches the floor on one line", "floor.why.line", Help.None),
        ("its mass centre is too near", "floor.why.edge", Help.None),
        ("it rocks by", "floor.why.edge", Help.None),
        (Runs, "floor.why.edge", Help.None),
        ("a small change", "floor.why.edge", Help.None),
        ("one of the values is only supposed", "floor.why.supposed", Help.None),
        ("it can roll", "floor.why.rolls", Help.None),
        ("a place is so near to the floor", "floor.why.edge", Help.None),
    ];

    public static bool Slides(CalculationAnswer? answer) => answer?.Lines.Any(line => line.Name == Grip && line.Verdict == Verdict.Refused) == true;

    public static double? Margin(CalculationAnswer answer) => NumberOf(answer, Limits, "the margin to the nearest side");

    // The lines that give the word come first, and each text shows one time.
    public static IReadOnlyList<(Verdict Word, string Text)> Reasons(CalculationAnswer answer, Func<Guid, string> nameOf)
    {
        var good = answer.Lines[0].Verdict == Verdict.Good;
        return
        [
            .. answer.Lines.Skip(1).Where(line => good ? line.Name == Limits : line.Verdict != Verdict.Good && !line.Name.StartsWith(Loads, StringComparison.Ordinal))
                .OrderBy(line => line.Verdict != answer.Lines[0].Verdict)
                .Select(line => (line.Verdict, Text(answer, line, nameOf))).Distinct(),
        ];
    }

    // The first thing that a tap can correct, with its body or its number.
    public static (Help Help, Guid? Body, double? Need) Way(CalculationAnswer answer)
    {
        foreach (var line in answer.Lines.Skip(1).Where(line => line.Verdict != Verdict.Good))
        {
            if (line.Name == Grip && line.Verdict == Verdict.Depends && NumberOf(answer, Grip, Need) is { } need)
                return (Help.Grip, null, need);
            if (Known.FirstOrDefault(known => Is(line, known.Start)).Help is not Help.None and var help)
                return (help, BodyOf(line), null);
        }

        return (Help.None, null, null);
    }

    private static string Text(CalculationAnswer answer, ResultLine line, Func<Guid, string> nameOf)
    {
        if (line.Name == Grip)
            return NumberOf(answer, Grip, Need) is not { } need ? WindowTexts.Say("floor.why.grip")
                : WindowTexts.Say(line.Verdict == Verdict.Refused ? "floor.why.slides" : "floor.why.needs", WindowTexts.Number(need.ToString("0.00##", CultureInfo.InvariantCulture)));
        foreach (var (start, text, _) in Known)
            if (Is(line, start))
                return WindowTexts.Say(text, text == "floor.why.lean" ? DriveWords.Number(NumberOf(answer, Limits, "the floor can lean more by") ?? 0) : BodyOf(line) is { } body ? nameOf(body) : string.Empty);
        return WindowTexts.Say("floor.why.other");
    }

    private static bool Is(ResultLine line, string start)
        => line.Name.StartsWith(start, StringComparison.Ordinal) || line.Name == Limits && line.Reason?.StartsWith(start, StringComparison.Ordinal) == true;

    private static Guid? BodyOf(ResultLine line)
        => line.Name.LastIndexOf(": ", StringComparison.Ordinal) is > 0 and var at && Guid.TryParse(line.Name[(at + 2)..].Split(", ")[0], out var body) ? body : null;

    private static double? NumberOf(CalculationAnswer answer, string line, string number)
        => answer.Lines.FirstOrDefault(found => found.Name == line)?.Numbers.FirstOrDefault(found => found.Name == number)?.Value;
}
