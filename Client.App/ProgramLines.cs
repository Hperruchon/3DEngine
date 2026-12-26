using Client.Core.Numeric;
using Design.Contracts.Mechanics;
using Design.Values;

namespace Client.App.Ui;

// What the four lines of « Programmer » show. Kept holds the key of each result that this PC has.
internal sealed record ProgramState(FloorRecord? Floor, MotionConditionsRecord? Conditions, IReadOnlyList<MotionTrialRecord> Trials, IReadOnlySet<string> Kept)
{
    public static readonly ProgramState None = new(null, null, [], new HashSet<string>());
}

// Row S6.1 (TASK-1700): the four folded lines under the list of the orders: Scène, Capteurs, Conditions and Essais. Closed, each one says
// what it holds. With the whole column closed, one line over the play bar says what counts for the calculation.
internal sealed class ProgramLines(WindowTexts texts)
{
    public const string SceneItem = "Program scene", SensorsItem = "Program sensors", ConditionsItem = "Program conditions", TrialsItem = "Program trials", FloorItem = "Program floor",
        GravityItem = "Program gravity", LowItem = "Program friction low", HighItem = "Program friction high", DelayItem = "Program delay", KeepItem = "Program keep";

    private static readonly MotionConditionsRecord Usual = new(9.81, 1, 1, null);

    private readonly HashSet<string> _open = [];
    private bool _floor;

    // A line with no item has nothing to press.
    public sealed record Line(string? Item, string Says, string Beside, int Depth, Action? Run = null, bool Quiet = false);

    public ProgramState State { get; set; } = ProgramState.None;

    // « Garder l'essai » is here when the card of the motion has it too.
    public bool MayKeep { get; set; }

    public static string TrialItem(int index) => $"Program trial {index}";
    public static string SensorItem(Guid id) => $"Program sensor {id:N}";

    // The floor has its own tool, « Équilibre ». The frame opens it.
    public bool TakeFloor()
    {
        var asked = _floor;
        _floor = false;
        return asked;
    }

    // « Actifs : sol, 1 condition », or null when nothing is active.
    public string? Active()
    {
        var parts = new List<string>();
        if (State.Floor is not null)
            parts.Add(texts.Get("program.active-floor"));
        if (Changed() is > 0 and var count)
            parts.Add(count == 1 ? texts.Get("program.one-condition") : WindowTexts.Say("program.conditions-count", count));
        return parts.Count == 0 ? null : WindowTexts.Say("program.active", string.Join(", ", parts));
    }

    public IEnumerable<Line> Lines(SessionMotion.Shown? motion, Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions)
    {
        var floor = State.Floor;
        yield return Head(SceneItem, "program.scene", texts.Get(floor is null ? "program.floor-unknown" : "floor.floor"));
        if (_open.Contains(SceneItem))
            yield return new(FloorItem, texts.Get(floor is null ? "program.floor-unknown" : "floor.floor"), floor is null ? string.Empty : FloorWords.Surface(texts, floor.Surface), 1, () => _floor = true);

        var sensors = motion is null ? [] : Sensors(motion);
        yield return Head(SensorsItem, "program.sensors", sensors.Count == 0 ? texts.Get("program.none") : WindowTexts.Number(sensors.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        if (_open.Contains(SensorsItem))
        {
            foreach (var sensor in sensors)
                yield return Sensor(sensor);
            if (sensors.Count == 0)
                yield return new(null, texts.Get("program.no-sensor"), string.Empty, 1, Quiet: true);
        }

        var now = State.Conditions ?? Usual;
        yield return Head(ConditionsItem, "program.conditions", Changed() switch
        {
            0 => texts.Get("program.usual"),
            1 => texts.Get("program.one-condition"),
            var count => WindowTexts.Say("program.conditions-count", count),
        });
        if (_open.Contains(ConditionsItem))
        {
            yield return Number(GravityItem, "program.gravity", texts.Get("program.gravity-unit"), now.Gravity, value => now with { Gravity = value ?? Usual.Gravity });
            yield return Number(LowItem, "program.friction-low", "×", now.FrictionLow, value => now with { FrictionLow = value ?? 1 });
            yield return Number(HighItem, "program.friction-high", "×", now.FrictionHigh, value => now with { FrictionHigh = value ?? 1 });
            yield return Number(DelayItem, "program.delay", "s", now.AcceptedDelay, value => now with { AcceptedDelay = value });
        }

        var trials = State.Trials.Where(trial => trial.MotionId == motion?.Id).ToList();
        yield return Head(TrialsItem, "program.trials", trials.Count == 0 ? texts.Get("program.none") : WindowTexts.Number(trials.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        if (!_open.Contains(TrialsItem))
            yield break;
        for (var index = 0; index < trials.Count; index++)
        {
            var trial = trials[index];
            yield return new(TrialItem(index), trial.Name, texts.Get(State.Kept.Contains(trial.ResultKey) ? "program.remove" : "program.late"), 1, () => actions.Add(new RemoveTrialAction(trial.Id)));
        }

        if (MayKeep)
            yield return new(KeepItem, texts.Get("walk.keep"), string.Empty, 1, () => actions.Add(new KeepRunAction()));
        else if (trials.Count == 0)
            yield return new(null, texts.Get("program.no-trial"), string.Empty, 1, Quiet: true);

        Line Head(string item, string name, string right) => new(item, texts.Get(name), right, 0, () =>
        {
            if (!_open.Remove(item))
                _open.Add(item);
        });

        // A sensor on a joint takes its instant from the motion. An empty first field takes the instant away, and an empty last field keeps the sensor touched.
        Line Sensor(OrderPart sensor)
        {
            if (sensor.Id == Guid.Empty || sensor.Follows)
                return new(null, sensor.Name, sensor.Follows ? texts.Get("program.sensor-follows") : string.Empty, 1);
            // One number, or "0.2 to 0.3": the second number is the third word.
            var given = sensor.Touch?.Split(' ') ?? [];
            return new(SensorItem(sensor.Id), sensor.Name, given.Length == 0 ? texts.Get("program.sensor-when") : BendingCard.With(texts.Get("program.sensor-at"), WindowTexts.Number(given[0])), 1, () =>
            {
                var pad = new NumericPad(sensor.Name, "s", new PadField(texts.Get("program.sensor-from"), Field(0), true), new PadField(texts.Get("program.sensor-until"), Field(1), true));
                ask(pad, values => new SetSensorAction(sensor.Id, IsEmpty(0) ? null : IsEmpty(1) ? Second(values[0]) : $"{Second(values[0])} to {Second(values[1])}"));
                bool IsEmpty(int at) => string.IsNullOrWhiteSpace(pad.Fields[at].Text);
            });
            string Field(int at) => given.Length > 2 * at && double.TryParse(given[2 * at], System.Globalization.CultureInfo.InvariantCulture, out var number) ? SketchText.Number(number) : string.Empty;
        }

        // An empty field gives the usual value back.
        Line Number(string item, string name, string unit, double? value, Func<double?, MotionConditionsRecord> make)
            => new(item, texts.Get(name), value is { } number ? $"{DriveWords.Number(number)} {unit}" : texts.Get("drive.no-value"), 1, () =>
            {
                var pad = new NumericPad(texts.Get(name), unit, new PadField(texts.Get(name), value is { } old ? SketchText.Number(old) : string.Empty, true));
                ask(pad, values => new SetConditionsAction(make(string.IsNullOrWhiteSpace(pad.Fields[0].Text) ? null : values[0])));
            });
    }

    // The components that the orders wait for, one time each.
    private static List<OrderPart> Sensors(SessionMotion.Shown motion)
    {
        var waited = motion.Rows.Where(row => row.At < row.List.Count).Select(row => row.List[row.At]).OfType<System.Text.Json.Nodes.JsonObject>()
            .Where(order => (string?)order["do"] == "wait").Select(OrderWords.PartOf).OfType<Guid>().ToHashSet();
        List<OrderPart> parts = [.. motion.Parts.Where(part => waited.Contains(part.Id))];
        if (parts.Count < waited.Count)
            parts.Add(new(Guid.Empty, WindowTexts.Say("orders.gone")));
        return parts;
    }

    private static string Second(double value) => value.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);

    private int Changed() => State.Conditions is not { } now ? 0
        : new[] { now.Gravity != Usual.Gravity, now.FrictionLow != 1 || now.FrictionHigh != 1, now.AcceptedDelay is not null }.Count(changed => changed);
}
