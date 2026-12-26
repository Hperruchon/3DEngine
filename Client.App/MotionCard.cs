using System.Text.RegularExpressions;
using Client.App.Ui;
using Design.Contracts;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Persistence;
using Design.Values;

namespace Client.App;

// Row S3.9 (TASK-1693): the card of a motion. Its word is the word of CheckMotion, the first sentence is the reason of the worst line, and each other line gives its own word.
// A reason or a line that has no plain words here says so.
// A limit: the card has no curve, because CheckMotion gives none (CalculationAnswer.Curves is empty). Draw it when the calculation gives its points.
internal static partial class MotionCard
{
    private const string Part = "part of the motor that the motion uses";
    private const string FirstWeak = "first instant at which the motion asks more than the weakest motor gives";

    // The start of the English reason of the calculation, and its plain words. The first line that agrees counts.
    private static readonly (string Start, string Text)[] Reasons =
    [
        ("no motor moves or holds this joint", "motion.why-no-motor"),
        ("the sheet of the motor has several voltages", "motion.why-voltages"),
        ("the sheet of the motor has this voltage two times", "motion.why-voltages"),
        ("the sheet of the motor has no", "motion.why-sheet"),
        ("the sheet does not say which effort", "motion.why-sheet"),
        ("the inertia of the rotor", "motion.why-sheet"),
        ("a stepper loses its place", "motion.why-sheet"),
        ("the free current of the motor", "motion.why-sheet"),
        ("several ", "motion.why-several"),
        ("a motor that moves another joint", "motion.why-transmission"),
        ("a motor turns, and no transmission", "motion.why-no-screw"),
        ("a transmission ", "motion.why-transmission"),
        ("the friction is needed", "motion.why-friction"),
        ("a protection of the stepper", "motion.why-driver"),
        ("the driver of a stepper", "motion.why-driver"),
        ("the motion asks the stepper for more", "motion.why-steps"),
        ("the stepper turns faster", "motion.why-steps"),
        ("the motor does not follow its order", "motion.why-weak"),
        ("the motor is late on the way", "motion.why-late"),
        ("the high estimate of the air", "motion.why-air"), ("the area of a moving body", "motion.why-air-area"),
        ("the motor gives more than its sheet permits", "motion.why-long"),
        ("a value is only supposed", "motion.why-supposed"),
        ("the play of the gears", "motion.why-play"),
        ("too many values are not exact", "motion.why-supposed"),
        ("the spring gets more", "motion.why-spring"),
        ("the stiffness of a spring", "motion.why-spring-unknown"),
        ("the check of the contacts is not finished", "motion.why-contact-later"),
        ("a moving body has no shape", "motion.why-contact-shape"),
        ("a joint moves the held body", "motion.why-contact"),
        ("the motion has too many places", "motion.why-contact-large"),
        ("the bodies are free at the places", "motion.why-contact"),
        ("the body ", "motion.why-touch"),
        ("a stepper is not calculated on the floor", "motion.why-floor"),
        ("the motor holds its share", "motion.why-one-leg"),
        ("a moving body comes to the floor", "motion.why-floor"),
        ("the moving bodies stay above the floor", "motion.why-floor"),
        ("this word is for a machine with no floor", "motion.why-floor"),
        ("the friction of the floor decides", "motion.why-slip"),
        ("one calculation with the middle", "motion.why-one-run"),
        ("each friction of the floor that has a run", "motion.why-one-run"),
        ("with the lowest friction of the floor", "motion.why-slip"),
        ("nothing slips", "motion.why-almost"),
        ("a shock decides", "motion.why-shock"),
        ("a body hits another one", "motion.why-shock"),
        ("bodies touch, and their friction", "motion.why-grip"),
        ("one or more of the 60 runs", "motion.why-fall-unsure"),
        ("the machine starts below the floor", "motion.why-below"),
        ("no run of 60", "motion.why-fall-unsure"),
        ("a small change of the start", "motion.why-fall-unsure"),
        ("the machine falls", "motion.why-fall"),
        ("the list waits for a sensor that is not", "motion.why-not-wired"),
        ("the list waits for a sensor", "motion.why-no-touch-time"),
        ("the sensor does not touch", "motion.why-never-touched"),
        ("the sensor touches at a place", "motion.why-sensor-joint"),
        ("the sensor touches a body", "motion.why-sensor-body"),
        ("the sensor watches a joint", "motion.why-sensor-place"),
        ("a body of the machine has no mass", "motion.why-mass"),
        ("the fuse opens", "motion.why-fuse"),
        ("the motor gets less voltage", "motion.why-volts-low"),
        ("the motor gets less than the lowest voltage", "motion.why-volts-low"),
        ("the voltage ", "motion.why-supply"),
        ("the circuit ", "motion.why-supply"),
        ("the source ", "motion.why-supply"),
        ("the sheet of the source", "motion.why-supply"),
        ("it depends on the motor, the battery", "motion.why-supply"),
        ("another motor of the circuit", "motion.why-supply"),
        ("a motor behind a regulator", "motion.why-supply"),
        ("a motor brakes and sends", "motion.why-supply"),
        ("a stepper takes its current", "motion.why-supply"),
        ("the efforts of a machine that stands", "motion.why-supply"),
    ];

    // The start of the name of a line, and what the card calls it. A finding of the contacts has the name of its kind and its two parts.
    private static readonly (string Start, string Text)[] Names =
    [
        ("motor ", "motion.of-motor"), ("joint ", "motion.of-joint"), ("contact", "motion.of-contact"), ("floor", "motion.of-floor"), ("motion", "motion.of-machine"),
        ("orders", "motion.of-orders"), ("sensor ", "motion.of-sensor"), ("supply of the motor ", "motion.of-supply"), ("force of a shock", "motion.of-shock"),
    ];

    // What each calculation of a motion leaves out, and the text of the card says it.
    private static readonly string[] Always = ["the setting of the motor", "the turning effect of a rotor", "the friction of the guides", "wear, heat", "the numbers are calculated"];

    // What some calculations leave out.
    private static readonly (string Start, string Text)[] Left =
    [
        ("the wires", "motion.left-wires"), ("the plugs", "motion.left-wires"), ("the contact of the floor", "motion.left-floor"), ("a pause between two motions", "motion.left-pause"),
        ("the air (its high estimate", "motion.left-air-small"), ("the air", "motion.left-air"),
        ("the instant of a sensor", "motion.left-sensor"),
    ];

    internal static string Title(SessionMotion motion, WindowTexts texts)
        => motion.Motion is { Name.Length: > 0 } shown ? BendingCard.With(texts.Get("motion.title"), shown.Name) : texts.Get("orders.motion");

    public static AnswerCard.Answer Of(SessionMotion motion, bool starts, CalculationRun? run, ErrorDetail? refusal, KeptResult? fresh, IReadOnlyList<CalculationResult> kept, WindowTexts texts)
    {
        var title = Title(motion, texts);
        AnswerCard.Answer Not(string text) => new(title, BendingCard.With(texts.Get("strength.not-verified"), texts.Get(text)), []);

        if (starts || run is { State: RunState.Waiting or RunState.Running })
        {
            return new(title, run?.Percent is > 0 and var done && !starts ? BendingCard.With(texts.Get("motion.percent"), done) : texts.Get("strength.running"), [])
            {
                Does = (texts.Get("motion.stop"), new StopMotionAction()),
            };
        }

        if ((refusal ?? run?.Error) is { } error)
            return Not(error.Code == DiagnosticCodes.RunBusy ? "reason.run-busy" : "reason.run-failed");
        if (run?.State == RunState.Stopped)
            return Not("motion.stopped");
        if (fresh is null)
            return new(title, texts.Get("motion.old"), []);
        List<(string Label, WindowAction Action)> foot = Buttons(fresh.Verdict, fresh.Result.Answer, texts);
        if (WalkCard.Has(fresh.Result.Answer) && !kept.Any(one => one.Inputs == fresh.Result.Inputs))
            foot.Add((texts.Get(kept.Count < MotionChecks.MostKept ? "walk.keep" : "walk.replace"), new KeepRunAction()));
        return Of(title, fresh.Verdict, fresh.Result.Answer, motion.PartOf, texts, kept) with { Foot = foot };
    }

    // « Voir » goes to the instant of the line that gives the word, and « Corriger » looks for a change that passes. A good motion needs neither.
    private static List<(string Label, WindowAction Action)> Buttons(Verdict word, CalculationAnswer answer, WindowTexts texts)
    {
        List<(string Label, WindowAction Action)> buttons = [];
        if (!Fails(word))
            return buttons;
        if (Worst(word, answer) is { } worst && (Value(worst, FirstWeak) ?? Value(worst, "instant") ?? Value(worst, "instant of the worst moment")) is { } instant)
            buttons.Add((texts.Get("motion.see"), new SeeMotionAction(instant)));
        buttons.Add((texts.Get("wiring.fix"), new FixMotionAction()));
        return buttons;
    }

    internal static bool Fails(Verdict word) => word is Verdict.Refused or Verdict.Depends;

    // The line that gives the word comes first. A line that only sends to another line comes after it.
    private static IEnumerable<ResultLine> Sorted(Verdict word, CalculationAnswer answer) => answer.Lines.OrderBy(line => line.Verdict != word).ThenBy(Sends);

    internal static ResultLine? Worst(Verdict word, CalculationAnswer answer) => word == Verdict.Good ? null : Sorted(word, answer).FirstOrDefault();

    // The motor or the joint that a line speaks of.
    internal static Guid? IdOf(ResultLine line) => Id().Match(line.Name) is { Success: true } found ? Guid.Parse(found.Value) : null;

    internal static string WordOf(Verdict word) => word switch { Verdict.Good => "motion.word-good", Verdict.Refused => "motion.word-refused", Verdict.Depends => "motion.word-depends", _ => "motion.word-not-verified" };

    // PartOf gives the name of the part that a motor or a joint moves.
    internal static AnswerCard.Answer Of(string title, Verdict word, CalculationAnswer answer, Func<Guid, string?> partOf, WindowTexts texts, IReadOnlyList<CalculationResult>? kept = null)
    {
        var lines = Sorted(word, answer).ToList();
        var worst = Worst(word, answer);
        var why = worst is null ? texts.Get("motion.why-other") : Why(worst, partOf, texts);
        var sentence = word switch
        {
            Verdict.Good => texts.Get("motion.good"),
            Verdict.Refused => BendingCard.With(texts.Get("motion.refused"), why),
            Verdict.Depends => BendingCard.With(texts.Get("motion.depends"), why),
            _ => BendingCard.With(texts.Get("strength.not-verified"), why),
        };
        if (word == Verdict.Refused && worst is not null && Value(worst, FirstWeak) is { } from)
            sentence += " " + BendingCard.With(texts.Get("motion.from"), BendingCard.Number(Math.Floor(Math.Max(0, from) * 100) / 100, "0.##"));

        var rows = lines.Where(line => line != worst).Select(line => new AnswerCard.Row(Line(line, partOf, texts), line.Verdict == Verdict.Refused)).Distinct().ToList();
        // The numbers of a motion on the floor come first, and the other lines keep one place or more.
        var walk = WalkCard.Rows(answer, kept ?? [], texts).ToList();
        var most = AnswerCard.MostRows - 1 - walk.Count;
        if (rows.Count > most)
            rows = [.. rows.Take(most - 1), new(BendingCard.With(texts.Get("motion.more"), rows.Count - most + 1), rows.Skip(most - 1).Any(row => row.Fails))];
        rows.Add(new(NotCounted(answer.NotCounted, texts), false));
        return new(title, sentence, [.. walk, .. rows]);
    }

    private static bool Sends(ResultLine line) => line.Reason is { } reason && (reason.StartsWith("another part of the machine", StringComparison.Ordinal) || reason.StartsWith("the machine cannot be calculated", StringComparison.Ordinal));

    private static string Why(ResultLine line, Func<Guid, string?> partOf, WindowTexts texts)
    {
        string reason = line.Reason ?? string.Empty;
        string text = line.Name.StartsWith("orders", StringComparison.Ordinal) ? "motion.why-orders"
            : reason.Contains("the numbers are too near to a limit", StringComparison.Ordinal) ? "motion.why-near"
            : Known(Reasons, reason) ?? "motion.why-other";
        return text == "motion.why-slip" && WalkCard.Friction(line) is { } need ? BendingCard.With(texts.Get("walk.friction"), need) : BendingCard.With(texts.Get(text), Who(line, partOf, texts));
    }

    internal static string Who(ResultLine line, Func<Guid, string?> partOf, WindowTexts texts)
        => IdOf(line) is { } found && partOf(found) is { Length: > 0 } name ? name : texts.Get("motion.a-part");

    private static string Line(ResultLine line, Func<Guid, string?> partOf, WindowTexts texts)
    {
        string kind = Known(Names, line.Name) ?? "motion.of-other";
        var name = BendingCard.With(texts.Get(kind), Who(line, partOf, texts));
        var word = texts.Get(WordOf(line.Verdict));
        return line.Verdict == Verdict.Good && Value(line, Part) is { } part ? BendingCard.With(texts.Get("motion.line-part"), name, word, BendingCard.Number(Math.Ceiling(part * 100), "0"))
            : BendingCard.With(texts.Get("motion.line"), name, word);
    }

    private static string NotCounted(IReadOnlyList<string> left, WindowTexts texts)
    {
        var named = string.Empty;
        var others = 0;
        foreach (var one in left.Where(one => !Always.Any(start => one.StartsWith(start, StringComparison.Ordinal))))
        {
            var key = Known(Left, one);
            if (key is null)
                others++;
            else if (texts.Get(key) is var text && !named.Contains(text, StringComparison.Ordinal))
                named += ", " + text;
        }
        if (others > 0)
            named += ", " + BendingCard.With(texts.Get("motion.left-others"), others);
        return BendingCard.With(texts.Get("motion.not-counted"), named);
    }

    private static string? Known((string Start, string Text)[] table, string words)
    {
        foreach (var (start, text) in table)
        {
            if (words.StartsWith(start, StringComparison.Ordinal))
                return text;
        }
        return null;
    }

    private static double? Value(ResultLine line, string name) => line.Numbers.FirstOrDefault(number => number.Name == name)?.Value;

    [GeneratedRegex("[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}", RegexOptions.IgnoreCase)]
    private static partial Regex Id();
}
