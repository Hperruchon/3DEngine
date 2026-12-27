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
    private const string WeakPart = "part of the weakest motor that the motion uses";
    private const string Rotor = "largest inertia of the rotor with which the weakest motor follows";
    private const string FirstWeak = "first instant at which the motion asks more than the weakest motor gives";

    // The start of the English reason of the calculation, and its plain words. The first line that agrees counts.
    internal static readonly (string Start, string Text)[] Reasons =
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
        ("a value has no low side or no high side", "motion.why-sides"),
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
        ("an order has no time", "motion.why-no-time"),
        ("a joint turns with no stop", "motion.why-no-stop"),
        ("a body of the machine has no mass", "motion.why-mass"),
        ("the fuse opens", "motion.why-fuse"),
        ("a peak or the mean current of the motion can open the fuse", "motion.why-fuse-near"),
        ("the fuse can open when the machine stays", "motion.why-fuse-hold"),
        ("the sheet does not give the current of the fuse", "motion.why-fuse-air"),
        ("the wire can become too hot when the motion starts again", "motion.why-wire"),
        ("the wire can become too hot when the machine stays", "motion.why-wire-hold"),
        ("the sheet of the wire", "motion.why-wire-sheet"),
        ("a new and full battery is empty", "motion.why-battery"),
        ("an old battery can be empty", "motion.why-battery-old"),
        ("the least time of the battery", "motion.why-battery-sheet"),
        ("the motion needs too many instants", "motion.why-instants"),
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
        ("it depends on the ", "motion.why-depends"),
        ("another part of the machine", "motion.why-others"),
        ("the machine cannot be calculated", "motion.why-others"),
        ("no body is held", "motion.why-no-held"),
        ("a joint ", "motion.why-joint"),
        ("the value of a joint is not between", "motion.why-joint"),
        ("the contact shape of a body", "motion.why-shape"),
        ("the shape of a body", "motion.why-shape"),
        ("the file of a body", "motion.why-shape"),
        ("a round face of a body", "motion.why-shape"),
        ("one body is in another one", "motion.why-inside"),
        ("the motion names a thing", "motion.why-gone"),
        ("a body can still slide", "motion.why-loose-body"),
        ("a body that no tight joint", "motion.why-loose-body"),
        ("a moving part can touch a body", "motion.why-loose-body"),
        ("joined bodies that can move", "motion.why-loose-body"),
        ("the mass of a body", "motion.why-mass"),
        ("a body does not count in the mass", "motion.why-mass"),
        ("the motion, a motor, a spring or a transmission acts", "motion.why-not-calculated"),
        ("a spring can be one full turn away", "motion.why-turn"),
        ("a motor, a spring or a transmission has a value", "motion.why-values"),
        ("the check of a pair of bodies stopped", "motion.why-contact-large"),
        ("the motion on the floor has no numbers", "motion.why-floor-line"),
        ("the force of a shock depends", "motion.why-shock"),
        ("W-MOTION-STEP", "motion.why-no-result"),
        ("W-MOTION-OUT-OF-RANGE", "motion.why-out-of-range"),
        ("W-MOTION-NOT-SOLVED", "motion.why-no-result"),
    ];

    // The start of the name of a line, and what the card calls it. A finding of the contacts has the name of its kind and its two parts.
    private static readonly (string Start, string Text)[] Names =
    [
        ("motor ", "motion.of-motor"), ("joint ", "motion.of-joint"), ("contact", "motion.of-contact"), ("floor", "motion.of-floor"), ("motion", "motion.of-machine"),
        ("orders", "motion.of-orders"), ("sensor ", "motion.of-sensor"), ("supply of the motor ", "motion.of-supply"), ("force of a shock", "motion.of-shock"),
        ("fuse ", "motion.of-fuse"), ("heat of the wire ", "motion.of-wire"), ("time of the battery ", "motion.of-battery"),
        ("a motor, a spring or a transmission has a value", "motion.of-values"),
    ];

    // The text of a line of the circuit with its numbers.
    private static readonly (string Start, string Text)[] Numbers =
    [
        ("supply of the motor ", "motion.now-supply"), ("fuse ", "motion.now-fuse"), ("heat of the wire ", "motion.now-wire"), ("time of the battery ", "motion.now-battery"),
    ];

    // The numbers of a line of the circuit. First is what the circuit gives, and Second is what the part needs or permits. A line without them has no such text.
    // Each number is rounded to the side that looks worse. IsLimit says that the second number is the limit of the first one.
    private static readonly (string Name, string First, string Second, string? More, bool IsLimit, string Form)[] Circuit =
    [
        ("supply of the motor ", "lowest voltage of the motor against its need", "voltage that the motion needs at this instant", "highest current of the motor", false, "0.##"),
        ("fuse ", "highest current of the fuse", "rating of the fuse", null, true, "0.##"),
        ("heat of the wire ", "highest temperature of the wire", "highest temperature that is permitted", null, true, "0"),
        ("time of the battery ", "time of the battery, at least", "time that the project wants", null, false, "0"),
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
        List<(string Label, WindowAction Action)> foot = Buttons(fresh.Verdict, fresh.Result.Answer, motion.BodyOf, texts);
        if (WalkCard.Has(fresh.Result.Answer) && !kept.Any(one => one.Inputs == fresh.Result.Inputs))
            foot.Add((texts.Get(kept.Count < MotionChecks.MostKept ? "walk.keep" : "walk.replace"), new KeepRunAction()));
        return Of(title, fresh.Verdict, fresh.Result.Answer, motion.PartOf, texts, kept, motion.IsHeld) with { Foot = foot };
    }

    // « Voir » goes to the instant and to the part of the line that gives the word, and « Corriger » looks for a change that passes. A good motion needs neither.
    private static List<(string Label, WindowAction Action)> Buttons(Verdict word, CalculationAnswer answer, Func<Guid, Guid?> bodyOf, WindowTexts texts)
    {
        List<(string Label, WindowAction Action)> buttons = [];
        if (!Fails(word))
            return buttons;
        if (Worst(word, answer) is { } worst && (Value(worst, FirstWeak) ?? Value(worst, "instant") ?? Value(worst, "instant of the worst moment")) is var instant
            && (IdOf(worst) is { } id ? bodyOf(id) : null) is var body && (instant is not null || body is not null && Use(worst) is not null))
            buttons.Add((texts.Get("motion.see"), new SeeMotionAction(instant, body)));
        buttons.Add((texts.Get("wiring.fix"), new FixMotionAction()));
        return buttons;
    }

    internal static bool Fails(Verdict word) => word is Verdict.Refused or Verdict.Depends;

    // The line that gives the word comes first, and a circuit that gives less than the need is before the other lines of this word. A line that only sends to another line comes last.
    private static IEnumerable<ResultLine> Sorted(Verdict word, CalculationAnswer answer) => answer.Lines.OrderBy(line => line.Verdict != word).ThenBy(Sends).ThenBy(line => Use(line) is not > 1);

    internal static ResultLine? Worst(Verdict word, CalculationAnswer answer) => word == Verdict.Good ? null : Sorted(word, answer).FirstOrDefault();

    // The motor or the joint that a line speaks of.
    internal static Guid? IdOf(ResultLine line) => Id().Match(line.Name) is { Success: true } found ? Guid.Parse(found.Value) : null;

    internal static string WordOf(Verdict word) => word switch { Verdict.Good => "motion.word-good", Verdict.Refused => "motion.word-refused", Verdict.Depends => "motion.word-depends", _ => "motion.word-not-verified" };

    // PartOf gives the name of the part that a motor or a joint moves. IsHeld says that a body holds the machine.
    internal static AnswerCard.Answer Of(string title, Verdict word, CalculationAnswer answer, Func<Guid, string?> partOf, WindowTexts texts, IReadOnlyList<CalculationResult>? kept = null, bool isHeld = false)
    {
        var lines = Sorted(word, answer).ToList();
        var worst = Worst(word, answer);
        var why = worst is null ? texts.Get("motion.why-other") : Why(worst, answer, partOf, texts);
        var sentence = word switch
        {
            Verdict.Good => texts.Get("motion.good"),
            Verdict.Refused => BendingCard.With(texts.Get("motion.refused"), why),
            Verdict.Depends => BendingCard.With(texts.Get("motion.depends"), why),
            _ => BendingCard.With(texts.Get("strength.not-verified"), why),
        };
        if (word == Verdict.Refused && worst is not null && Value(worst, FirstWeak) is { } from)
            sentence += " " + BendingCard.With(texts.Get("motion.from"), BendingCard.Number(Math.Floor(Math.Max(0, from) * 100) / 100, "0.##"));

        // The sheet of a motor in the window has the inertia in kg.mm2. Three digits, down.
        if (word == Verdict.NotVerified && worst is not null && IdOf(worst) is { } motor && lines.FirstOrDefault(line => IdOf(line) == motor && Value(line, Rotor) is > 0) is { } open)
        {
            var inertia = Value(open, Rotor)!.Value * 1e6;
            var scale = Math.Pow(10, 2 - Math.Floor(Math.Log10(inertia)));
            sentence += " " + BendingCard.With(texts.Get("motion.rotor"), BendingCard.Number(Math.Floor(inertia * scale) / scale, "0.########"));
        }

        // One line of the circuit always shows its numbers: the worst word first, then the line that uses the most of its limit.
        var circuit = lines.Where(line => Use(line) is not null).OrderBy(line => line.Verdict switch { Verdict.Refused => 0, Verdict.Depends => 1, Verdict.NotVerified => 2, _ => 3 }).ThenByDescending(Use).FirstOrDefault();
        var rows = lines.Where(line => line != worst || line == circuit).OrderBy(line => line != circuit).Select(line => new AnswerCard.Row(Line(line, partOf, texts), line.Verdict == Verdict.Refused)).Distinct().ToList();
        // The numbers of a motion on the floor come first, and the other lines keep one place or more.
        var walk = WalkCard.Rows(answer, kept ?? [], texts).ToList();
        var most = AnswerCard.MostRows - 1 - walk.Count;
        if (rows.Count > most)
            rows = [.. rows.Take(most - 1), new(BendingCard.With(texts.Get("motion.more"), rows.Count - most + 1), rows.Skip(most - 1).Any(row => row.Fails))];
        // A held machine with no floor has no line of the floor, so the card says it.
        var hangs = isHeld && answer.Lines.All(line => Known(Names, line.Name) != "motion.of-floor" && !line.Name.StartsWith("no body is held", StringComparison.Ordinal));
        rows.Add(new((hangs ? texts.Get("motion.held") + " " : string.Empty) + NotCounted(answer.NotCounted, texts), false));
        return new(title, sentence, [.. walk, .. rows]);
    }

    private static bool Sends(ResultLine line) => line.Reason is { } reason && (reason.StartsWith("another part of the machine", StringComparison.Ordinal) || reason.StartsWith("the machine cannot be calculated", StringComparison.Ordinal));

    private static bool IsOfSheet(ResultLine line) => line.Name.StartsWith("a motor, a spring or a transmission has a value", StringComparison.Ordinal);

    // The values that the sheet of a motor does not have, with their names on the card of the motor.
    private static IEnumerable<string> Missing(string reason, WindowTexts texts)
    {
        if (Says("the sheet names no exact model"))
            yield return texts.Get("drive.model");
        if (Says("the sheet has no voltage with its blocked effort"))
        {
            yield return texts.Get("drive.stall-torque");
            yield return texts.Get("drive.stall-amps");
            yield return texts.Get("drive.free-speed");
            yield return texts.Get("drive.free-amps");
        }
        if (Says("the sheet has no rated torque"))
            yield return texts.Get("drive.rated-torque");
        if (Says("the sheet has no gear ratio"))
            yield return texts.Get("drive.gear-ratio");
        if (Says("the sheet does not say which torque breaks"))
            yield return texts.Get("drive.gear-limit");
        if (Says("the sheet has no inertia of the rotor"))
            yield return texts.Get("drive.rotor-inertia");
        if (Says("the sheet has no friction"))
        {
            yield return texts.Get("drive.hold-friction");
            yield return texts.Get("drive.slide-friction");
        }

        bool Says(string words) => reason.Contains(words, StringComparison.Ordinal);
    }

    private static string Why(ResultLine line, CalculationAnswer answer, Func<Guid, string?> partOf, WindowTexts texts)
    {
        string reason = line.Reason ?? string.Empty;
        // The line of the motor says only that a value is missing: the line of its sheet names it.
        var sheet = Known(Reasons, reason) == "motion.why-sheet" ? answer.Lines.FirstOrDefault(other => IsOfSheet(other) && Who(other, partOf, texts) == Who(line, partOf, texts)) : line;
        if (sheet is { Reason: { } absent } && IsOfSheet(sheet)
            && Missing(absent, texts).ToList() is { Count: > 0 } missing)
            return BendingCard.With(texts.Get("motion.why-missing"), Who(line, partOf, texts), string.Join(", ", missing).ToLowerInvariant());
        string text = line.Name.StartsWith("orders", StringComparison.Ordinal) ? Known(Reasons, reason) ?? "motion.why-orders"
            : reason.Contains("the numbers are too near to a limit", StringComparison.Ordinal) ? "motion.why-near"
            : Known(Reasons, reason) ?? Known(Reasons, line.Name) ?? "motion.why-other";
        if (text is "motion.why-supply" or "motion.why-other" && Known(Names, line.Name) is "motion.of-fuse" or "motion.of-wire" or "motion.of-battery")
            text = "motion.why-circuit";
        return text == "motion.why-slip" && WalkCard.Friction(line) is { } need ? BendingCard.With(texts.Get("walk.friction"), need) : BendingCard.With(texts.Get(text), Who(line, partOf, texts));
    }

    internal static string Who(ResultLine line, Func<Guid, string?> partOf, WindowTexts texts)
        => IdOf(line) is { } found && partOf(found) is { Length: > 0 } name ? name : texts.Get(Known(Names, line.Name) == "motion.of-wire" ? "motion.a-wire" : "motion.a-part");

    private static string Line(ResultLine line, Func<Guid, string?> partOf, WindowTexts texts)
    {
        string kind = Known(Names, line.Name) ?? "motion.of-other";
        var name = BendingCard.With(texts.Get(kind), Who(line, partOf, texts));
        var word = texts.Get(WordOf(line.Verdict));
        if (Shown(line) is { } shown && Known(Numbers, line.Name) is { } numbers)
            return BendingCard.With(texts.Get(numbers), name, word,
                Rounded(shown.First, shown.Row.IsLimit, shown.Row.Form), Rounded(shown.Second, !shown.Row.IsLimit, shown.Row.Form), Value(line, shown.Row.More ?? string.Empty) is { } more ? Rounded(more, true, "0.##") : string.Empty);
        return line.Verdict == Verdict.Good && Value(line, Part) is { } part ? Percent(part, Value(line, WeakPart))
            : BendingCard.With(texts.Get("motion.line"), name, word);

        string Percent(double part, double? weakest) => weakest is { } weak ? BendingCard.With(texts.Get("motion.line-part-weak"), name, word, Whole(part), Whole(weak))
            : BendingCard.With(texts.Get("motion.line-part"), name, word, Whole(part));
        static string Whole(double part) => BendingCard.Number(Math.Ceiling(part * 100), "0");
    }

    // The text and the two numbers of a line of the circuit, or null when the answer does not give them.
    private static ((string Name, string First, string Second, string? More, bool IsLimit, string Form) Row, double First, double Second)? Shown(ResultLine line)
        => Circuit.FirstOrDefault(row => line.Name.StartsWith(row.Name, StringComparison.Ordinal)) is { Name: not null } row && Value(line, row.First) is { } first && Value(line, row.Second) is { } second
            && double.IsFinite(first) && double.IsFinite(second) && (row.More is null || Value(line, row.More) is not null) ? (row, first, second) : null;

    // The small step keeps a round number as it is.
    private static string Rounded(double value, bool isUp, string form)
    {
        var steps = value * (form == "0" ? 1 : 100);
        return BendingCard.Number((isUp ? Math.Ceiling(steps - 1e-6) : Math.Floor(steps + 1e-6)) / (form == "0" ? 1 : 100), form);
    }

    // The part of its limit that a line of the circuit uses.
    private static double? Use(ResultLine line) => Shown(line) is not { } shown ? null : shown.Row.IsLimit ? shown.First / shown.Second : shown.Second / shown.First;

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
