using Design.Core.Commands;
using ImGuiNET;
using System.Numerics;
using Client.Core.Numeric;
using Design.Contracts.Data;
using Design.Contracts.Joints;
using Design.Core.Mechanics;
using Design.Core.Queries;
using Design.Values;

namespace Client.App.Ui;

// Row S3.7 (TASK-1682, screens.md 2.2 and 2.4): the card of the joint with its transmission, its motor and its springs. The tool sends the commands and shows the words of
// the queries. It calculates nothing. A number that nobody gave stays absent, so its word is « Pas vérifié » and never a number of the mock-up.
internal sealed class DriveTool(WindowTexts texts)
{
    public const string MotorItem = "Drive motor", TransmissionItem = "Drive transmission", AddSpringItem = "Drive add spring", OriginItem = "Drive origin", SenseItem = "Drive sense", RemoveItem = "Drive remove",
        SizesItem = "Drive sizes", FreeItem = "Drive free place", VoltsItem = "Drive volts", ModelItem = "Drive model", SpreadItem = "Drive spread", MoreItem = "Drive more";

    // The three tools of « Assembler » that open the card, by the name of their command.

    private readonly DriveWords _words = new(texts);
    private readonly Dictionary<string, double> _typed = [];
    private Page _page;
    private Page? _next;
    private Guid? _spring, _joint;
    private int _origin;
    private string _model = string.Empty;
    private bool _more;

    public enum Page { Joint, Motors, Typed, Motor, Kinds, Transmission, Spring }

    // Sheet is null for a sheet of the library that the project does not have.
    public sealed record Choice(string Name, string Key, Guid? Sheet);

    // Joint is null when no pivot and no slider holds the part in the hand. Running is true while the words are those of an older project.
    public sealed record State(bool Running, bool Stopped, JointRecord? Joint, MotorEntry? Motor, TransmissionEntry? Transmission, IReadOnlyList<SpringEntry> Springs, IReadOnlyList<DataSheetRecord> Sheets,
        IReadOnlyList<Choice> Motors);

    public static string ChoiceItem(string key) => $"Drive choice {key}";

    public static string KindItem(string kind) => $"Drive kind {kind}";

    public static string ValueItem(string key) => $"Drive value {key}";

    public static string SpringItem(Guid spring) => $"Drive spring {spring}";

    public ToolLines Column { get; } = new(texts, "Drive");

    // The command that opened the tool, for the lit button of the bar, or null.
    public string? Open { get; private set; }

    public State Shown { get; private set; } = new(true, false, null, null, null, [], [], []);

    private bool Turns => Shown.Joint is { } joint && JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false);

    public void Toggle(string command)
    {
        var again = Open == command;
        Close();
        if (again)
            return;
        (Open, _page, _spring, _joint) = (command, Page.Joint, null, null);
    }

    public void Close()
    {
        Column.Close();
        (Open, _next) = (null, null);
    }

    public void Show(State state)
    {
        Shown = state;
        if (state.Running)
            return;
        if (state.Joint?.Id != _joint)
        {
            // Another part came in the hand: the tool opens the page that the person asked for.
            (_joint, _page, _spring) = (state.Joint?.Id, Page.Joint, null);
            _next = state.Joint is null ? null : Open switch
            {
                "motor" => state.Motor is null ? Page.Motors : Page.Motor,
                "transmission" => state.Transmission is null ? Page.Kinds : Page.Transmission,
                _ => state.Springs is [var only] ? Page.Spring : null,
            };
            if (_next == Page.Spring)
                _spring = state.Springs[0].Spring.Id;
            _typed.Clear();
            _model = string.Empty;
        }

        // The page of a new thing opens when the project has it, and an undo closes it.
        if (_next is { } next && Has(next))
            (_page, _next) = (next, null);
        if (!Has(_page))
            _page = Page.Joint;
    }

    private bool Has(Page page) => page switch
    {
        Page.Motor => Shown.Motor is not null,
        Page.Transmission => Shown.Transmission is not null,
        Page.Spring => Spring is not null,
        _ => page == Page.Joint || Shown.Joint is not null,
    };

    private SpringEntry? Spring => Shown.Springs.FirstOrDefault(spring => spring.Spring.Id == _spring);

    // One step back, then the tool closes.
    public void Back()
    {
        if (_page == Page.Joint)
            Close();
        else
            _page = _page switch
            {
                Page.Typed => Page.Motors,
                Page.Motors when Shown.Motor is not null => Page.Motor,
                Page.Kinds when Shown.Transmission is not null => Page.Transmission,
                _ => Page.Joint,
            };
    }

    // Local opens a pad whose value stays in the tool, and ask a pad whose value goes to the project.
    public void Draw(BarsState bars, float head, float under, Action<NumericPad, Action<double[]>> local, Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions,
        IDictionary<string, Vector4> items)
    {
        var rows = _page switch
        {
            Page.Motors => Motors(actions),
            Page.Typed => Typed(local),
            Page.Motor => Motor(local, ask, actions),
            Page.Kinds => Kinds(ask),
            Page.Transmission => Transmission(ask, actions),
            Page.Spring => SpringPage(ask, actions),
            _ => Joint(ask),
        };
        if (Column.Draw(new(_page.ToString(), Title(), _page == Page.Joint ? null : Back, [.. rows], Main(actions)), bars, head, under, items))
            Close();
    }

    private string Title() => _page switch
    {
        Page.Motors => texts.Get("drive.choose-motor"),
        Page.Typed => texts.Get("drive.type-motor"),
        Page.Motor => NameOf(Shown.Motor!.Motor.SheetId),
        Page.Kinds => texts.Get("tool.transmission"),
        Page.Transmission => _words.Kind(KindOf(Shown.Transmission!.Transmission.SheetId)),
        Page.Spring => texts.Get("tool.spring"),
        _ => texts.Get("drive.joint"),
    };

    private (string, Action)? Main(ICollection<WindowAction> actions) => _page switch
    {
        Page.Motors => (texts.Get("drive.type-motor"), () => _page = Page.Typed),
        Page.Typed when MayUse() => (texts.Get("drive.use-motor"), () => Use(actions, new UseMotorAction(Shown.Joint!.Id, null, null, new Dictionary<string, double>(_typed), Origin, _model))),
        Page.Motor => (texts.Get("drive.other-motor"), () => _page = Page.Motors),
        Page.Transmission => (texts.Get("drive.change-kind"), () => _page = Page.Kinds),
        _ => null,
    };

    // The voltage, the blocked torque and the free speed make a motor. The rest can stay unknown, and the word then says it.
    private bool MayUse() => _typed.ContainsKey("volts") && _typed.ContainsKey("stallTorque") && _typed.ContainsKey("freeSpeed");

    private void Use(ICollection<WindowAction> actions, UseMotorAction action)
    {
        actions.Add(action);
        _next = Page.Motor;
    }

    private string Origin => DriveWords.Origins[_origin];

    private string NameOf(Guid sheet) => Shown.Sheets.FirstOrDefault(found => found.Id == sheet)?.Name ?? string.Empty;

    private string KindOf(Guid sheet) => Shown.Sheets.FirstOrDefault(found => found.Id == sheet) is { } found ? SessionDrives.KindOf(found.Text) : string.Empty;

    private Verdict? Word(string? word) => word is null || Shown.Running || Shown.Stopped ? null : DriveWords.Of(word);

    private IEnumerable<ToolLines.Row> Joint(Action<NumericPad, Func<double[], WindowAction>> ask)
    {
        if (Shown.Joint is not { } joint)
        {
            yield return new(null, texts.Get(Shown.Running ? "making.running" : "hint.drives"), Whole: true);
            yield break;
        }

        if (Shown.Stopped)
            yield return new(null, texts.Get("wiring.stopped"), Whole: true);
        yield return new(null, texts.Get("drive.kind"), Right: texts.Get(Turns ? "tool.pivot" : "tool.slider"));
        yield return new(null, texts.Get("drive.position"), Right: DriveWords.Place(joint.Value, Turns));
        if (joint.Limits is { } limits)
            yield return new(null, texts.Get("drive.limits"), Right: FitCard.With(texts.Get("drive.between"), DriveWords.Place(limits.Lower, Turns), DriveWords.Place(limits.Upper, Turns)));
        yield return new(TransmissionItem, texts.Get("tool.transmission"), Shown.Transmission is { } transmission ? _words.Kind(KindOf(transmission.Transmission.SheetId)) : texts.Get("drive.none"),
            Word: Word(Shown.Transmission?.Word), Run: () => _page = Shown.Transmission is null ? Page.Kinds : Page.Transmission);
        yield return new(MotorItem, texts.Get("tool.motor"), Shown.Motor is { } motor ? NameOf(motor.Motor.SheetId) : texts.Get("drive.not-chosen"), Word: Word(Shown.Motor?.Word),
            Run: () => _page = Shown.Motor is null ? Page.Motors : Page.Motor);
        foreach (var spring in Shown.Springs)
            yield return new(SpringItem(spring.Spring.Id), texts.Get("tool.spring"), _words.Shown(ValueOf(spring.Values, DriveWords.SpringValues(Turns)[0].Key)), Word: Word(spring.Word),
                Run: () => (_spring, _page) = (spring.Spring.Id, Page.Spring));
        yield return new(AddSpringItem, texts.Get("step.add-spring"), Marked: Open == "spring" && Shown.Springs.Count == 0, Run: () =>
        {
            var pad = Pad(DriveWords.SpringValues(Turns)[0].Key, DriveWords.SpringValues(Turns)[0].Unit, null);
            ask(pad, values =>
            {
                (_spring, _next) = (Guid.NewGuid(), Page.Spring);
                return new AddSpringAction(_spring.Value, joint.Id, Turns, Typed(pad, values), Origin);
            });
        });
    }

    private IEnumerable<ToolLines.Row> Motors(ICollection<WindowAction> actions)
        => Shown.Motors.Select(choice => new ToolLines.Row(ChoiceItem(choice.Key), choice.Name, texts.Get(choice.Sheet is null ? "wiring.in-library" : "wiring.in-project"),
            Right: choice.Sheet is { } own && own == Shown.Motor?.Motor.SheetId ? texts.Get("drive.now") : null,
            Run: () => Use(actions, new UseMotorAction(Shown.Joint!.Id, choice.Key, choice.Sheet, null, Origin))));

    private IEnumerable<ToolLines.Row> Typed(Action<NumericPad, Action<double[]>> local)
    {
        yield return new(null, texts.Get("drive.type-note"), Whole: true);
        yield return new(ModelItem, texts.Get("drive.model"), Right: _model, Write: text => _model = text);
        yield return OriginRow();
        yield return Line(local, VoltsItem, "volts", texts.Get("drive.volts"), "V", true);
        yield return SpreadRow(local);
        foreach (var (key, unit) in MotorValues)
            yield return Line(local, ValueItem(key), key, _words.Name(key), unit, key is "stallTorque" or "freeSpeed");
        yield return MoreRow();
    }

    private IEnumerable<(string Key, string Unit)> MotorValues => _more ? DriveWords.MotorValues.Concat(DriveWords.RareMotorValues) : DriveWords.MotorValues;

    private ToolLines.Row MoreRow() => new(MoreItem, texts.Get(_more ? "repeat.less" : "repeat.more"), Run: () => _more = !_more);

    // The spread goes with each number that the person types after it, as the origin does.
    private ToolLines.Row SpreadRow(Action<NumericPad, Action<double[]>> local) => Line(local, SpreadItem, DriveWords.Spread, texts.Get("drive.spread"), "%", false);

    // A number that stays in the tool.
    private ToolLines.Row Line(Action<NumericPad, Action<double[]>> local, string item, string key, string name, string unit, bool needed)
    {
        var known = _typed.TryGetValue(key, out var value);
        return new(item, name, Right: known ? $"{DriveWords.Number(value)} {DriveWords.Unit(unit)}".TrimEnd() : texts.Get("drive.no-value"), Marked: needed && !known, Run: () =>
        {
            var pad = new NumericPad(name, DriveWords.Unit(unit), new PadField(name, known ? SketchText.Number(value) : string.Empty));
            local(pad, values =>
            {
                // No number is no value: it stays unknown. A friction, a play and a spread can be 0, and a spread stays below 100 %.
                if (Typed(pad, values) is { } number && (number > 0 || (number == 0 && key is DriveWords.Spread or "holdFriction" or "slideFriction" or "play")) && (key != DriveWords.Spread || number < 100))
                    _typed[key] = number;
                else
                    _typed.Remove(key);
            });
        });
    }

    private IEnumerable<ToolLines.Row> Motor(Action<NumericPad, Action<double[]>> local, Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions)
    {
        var entry = Shown.Motor!;
        foreach (var row in Why(entry.Word, entry.Reasons))
            yield return row;
        // Each voltage of the sheet has its own values.
        double? spread = _typed.TryGetValue(DriveWords.Spread, out var percent) ? percent : null;
        foreach (var (key, unit) in MotorValues)
        {
            var known = entry.Values.Where(value => value.Key == key).ToList();
            foreach (var value in known)
                yield return ValueRow(entry.Motor.SheetId, key, unit, value, ask, spread: spread);
            // One number at one voltage is enough to know where a new one goes.
            if (known.Count == 0)
                yield return ValueRow(entry.Motor.SheetId, key, unit, null, ask, entry.Values.FirstOrDefault(value => value.Key == "stallTorque")?.Condition, spread);
        }

        yield return MoreRow();
        yield return OriginRow();
        yield return SpreadRow(local);
        yield return new(SenseItem, texts.Get("drive.sense"), Right: texts.Get(entry.Motor.Reverse ? "drive.reverse" : "drive.direct"), Run: () => actions.Add(new TurnMotorAction(entry.Motor.Id)));
        yield return new(RemoveItem, texts.Get("step.remove-motor"), Run: () => actions.Add(new RemoveDriveAction(entry.Motor.Id)));
    }

    private IEnumerable<ToolLines.Row> Kinds(Action<NumericPad, Func<double[], WindowAction>> ask)
        => TransmissionKinds.For(Shown.Joint!.Kind).Select(kind =>
        {
            var sizes = _words.Sizes(kind);
            return new ToolLines.Row(KindItem(kind), _words.Kind(kind), sizes.Second is null ? sizes.First : $"{sizes.First} · {sizes.Second}", Run: () => AskSizes(kind, sizes.One, sizes.Two, false, ask));
        });

    private void AskSizes(string kind, double first, double second, bool opposite, Action<NumericPad, Func<double[], WindowAction>> ask)
    {
        var sizes = _words.Sizes(kind);
        PadField[] fields = sizes.Second is { } name ? [new(sizes.First, SketchText.Number(first)), new(name, SketchText.Number(second))] : [new(sizes.First, SketchText.Number(first))];
        ask(new NumericPad(_words.Kind(kind), sizes.Unit, fields), values =>
        {
            _next = Page.Transmission;
            return new UseTransmissionAction(Shown.Joint!.Id, kind, texts.Get("tool.transmission") + " · " + _words.Kind(kind), values[0], values.Length > 1 ? values[1] : 0, opposite);
        });
    }

    private IEnumerable<ToolLines.Row> Transmission(Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions)
    {
        var (entry, record) = (Shown.Transmission!, Shown.Transmission!.Transmission);
        var kind = KindOf(record.SheetId);
        foreach (var row in Why(entry.Word, entry.Reasons))
            yield return row;
        if (TransmissionKinds.Sizes(kind, record) is var (first, second, opposite))
        {
            var sizes = _words.Sizes(kind);
            Action change = () => AskSizes(kind, first, second, opposite, ask);
            yield return new(SizesItem, sizes.First, Right: $"{DriveWords.Number(first)} {sizes.Unit}".TrimEnd(), Run: change);
            if (sizes.Second is { } name)
                yield return new(SizesItem + " 2", name, Right: $"{DriveWords.Number(second)} {sizes.Unit}".TrimEnd(), Run: change);
            yield return new(null, texts.Get("drive.per-turn"), Right: $"{DriveWords.Number(TransmissionKinds.PerTurn(kind, first, second, opposite))} {(Turns ? "°" : WindowTexts.Say("drive.unit.mm"))}");
            yield return new(SenseItem, texts.Get("drive.sense"), Right: texts.Get(opposite ? "drive.reverse" : "drive.direct"),
                Run: () => actions.Add(new UseTransmissionAction(record.DrivenJointId, kind, string.Empty, first, second, !opposite)));
        }
        else
            yield return new(null, texts.Get("drive.ratio"), Right: record.Lead is { } lead ? $"{WindowTexts.Number(lead)} {WindowTexts.Say("drive.unit.mm")}" : $"{record.RatioTop} / {record.RatioBottom}");

        foreach (var (key, unit) in DriveWords.TransmissionValues(Turns))
            yield return ValueRow(record.SheetId, key, unit, ValueOf(entry.Values, key), ask);
        yield return OriginRow();
        yield return new(RemoveItem, texts.Get("step.remove-transmission"), Run: () => actions.Add(new RemoveDriveAction(record.Id)));
    }

    private IEnumerable<ToolLines.Row> SpringPage(Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions)
    {
        var entry = Spring!;
        foreach (var row in Why(entry.Word, entry.Reasons))
            yield return row;
        var unit = Turns ? "°" : WindowTexts.Say("drive.unit.mm");
        yield return new(FreeItem, texts.Get("drive.free-place"), Right: $"{WindowTexts.Number(entry.Spring.FreePlace)} {unit}", Run: () =>
        {
            var pad = new NumericPad(texts.Get("drive.free-place"), unit, new PadField(texts.Get("drive.free-place"), entry.Spring.FreePlace));
            ask(pad, values => new FreePlaceAction(entry.Spring.Id, Typed(pad, values)));
        });
        foreach (var (key, valueUnit) in DriveWords.SpringValues(Turns))
            yield return ValueRow(entry.Spring.SheetId, key, valueUnit, ValueOf(entry.Values, key), ask);
        yield return OriginRow();
        yield return new(RemoveItem, texts.Get("step.remove-spring"), Run: () => actions.Add(new RemoveDriveAction(entry.Spring.Id)));
    }

    // The word of the thing first, then why.
    private IEnumerable<ToolLines.Row> Why(string word, IReadOnlyList<string> reasons)
    {
        if (Word(word) is not { } verdict)
            return [new(null, texts.Get(Shown.Stopped ? "wiring.stopped" : "making.running"), Whole: true)];
        var rows = reasons.Select(reason => new ToolLines.Row(null, _words.Why(reason), Word: reason is MechanicsWords.Supposed or MechanicsWords.NoSides ? Verdict.Depends : Verdict.NotVerified, Whole: true))
            .OrderBy(row => row.Word == Verdict.Depends).Prepend(new(null, texts.Get("wiring.answer"), Word: verdict));
        return verdict == Verdict.Depends ? rows.Append(new(null, texts.Get("drive.why.motion"), Whole: true)) : rows;
    }

    private ToolLines.Row ValueRow(Guid sheet, string key, string unit, DataValue? value, Action<NumericPad, Func<double[], WindowAction>> ask, string? condition = null, double? spread = null)
        => new(ValueItem(key) + (value?.Condition is { } at ? $" {at}" : null), _words.Name(key), value is null ? null : _words.From(value), Right: _words.Shown(value), Marked: value is null, Run: () =>
        {
            var pad = Pad(key, value?.Unit ?? unit, value?.Value);
            ask(pad, values => new SetDriveValueAction(sheet, key, value?.Unit ?? unit, value?.Condition ?? condition, Typed(pad, values), Origin, spread));
        });

    // The origin goes with each number that the person types after it.
    private ToolLines.Row OriginRow() => new(OriginItem, texts.Get("drive.origin"), Right: _words.State(Origin), Run: () => _origin = (_origin + 1) % DriveWords.Origins.Length);

    private NumericPad Pad(string key, string unit, string? now) => new(_words.Name(key), DriveWords.Unit(unit), new PadField(_words.Name(key), now ?? string.Empty));

    // An empty field gives 0, and 0 is a value here: no play, or a screw that holds alone. So an empty field gives no number.
    private static double? Typed(NumericPad pad, double[] values) => string.IsNullOrWhiteSpace(pad.Fields[0].Text) ? null : values[0];

    private static DataValue? ValueOf(IReadOnlyList<DataValue> values, string key) => values.FirstOrDefault(value => value.Key == key);
}
