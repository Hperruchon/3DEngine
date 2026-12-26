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
        SizesItem = "Drive sizes", FreeItem = "Drive free place", VoltsItem = "Drive volts";

    // The three tools of « Assembler » that open the card, by the name of their command.

    private readonly DriveWords _words = new(texts);
    private readonly Dictionary<string, double> _typed = [];
    private Page _page;
    private Page? _next;
    private Guid? _spring, _joint;
    private int _origin;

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

    public Lines Column { get; } = new(texts, "Drive");

    // The command that opened the tool, for the lit button of the bar, or null.
    public string? Open { get; private set; }

    public State Shown { get; private set; } = new(true, false, null, null, null, [], [], []);

    private bool Turns => Shown.Joint?.Kind == JointRecord.Pivot;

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
            Page.Motor => Motor(ask, actions),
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
        Page.Typed when MayUse() => (texts.Get("drive.use-motor"), () => Use(actions, new UseMotorAction(Shown.Joint!.Id, null, null, new Dictionary<string, double>(_typed), Origin))),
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

    private IEnumerable<Lines.Row> Joint(Action<NumericPad, Func<double[], WindowAction>> ask)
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

    private IEnumerable<Lines.Row> Motors(ICollection<WindowAction> actions)
        => Shown.Motors.Select(choice => new Lines.Row(ChoiceItem(choice.Key), choice.Name, texts.Get(choice.Sheet is null ? "wiring.in-library" : "wiring.in-project"),
            Right: choice.Sheet is { } own && own == Shown.Motor?.Motor.SheetId ? texts.Get("drive.now") : null,
            Run: () => Use(actions, new UseMotorAction(Shown.Joint!.Id, choice.Key, choice.Sheet, null, Origin))));

    private IEnumerable<Lines.Row> Typed(Action<NumericPad, Action<double[]>> local)
    {
        yield return new(null, texts.Get("drive.type-note"), Whole: true);
        yield return OriginRow();
        yield return Line(VoltsItem, "volts", texts.Get("drive.volts"), "V", true);
        foreach (var (key, unit) in DriveWords.MotorValues)
            yield return Line(ValueItem(key), key, _words.Name(key), unit, key is "stallTorque" or "freeSpeed");

        Lines.Row Line(string item, string key, string name, string unit, bool needed)
        {
            var known = _typed.TryGetValue(key, out var value);
            return new(item, name, Right: known ? $"{DriveWords.Number(value)} {DriveWords.Unit(unit)}" : texts.Get("drive.no-value"), Marked: needed && !known, Run: () =>
                local(new NumericPad(name, DriveWords.Unit(unit), new PadField(name, known ? SketchText.Number(value) : string.Empty)), values =>
                {
                    // No number is no value: it stays unknown.
                    if (values[0] > 0)
                        _typed[key] = values[0];
                    else
                        _typed.Remove(key);
                }));
        }
    }

    private IEnumerable<Lines.Row> Motor(Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions)
    {
        var entry = Shown.Motor!;
        foreach (var row in Why(entry.Word, entry.Reasons))
            yield return row;
        // Each voltage of the sheet has its own values.
        foreach (var (key, unit) in DriveWords.MotorValues)
        {
            var known = entry.Values.Where(value => value.Key == key).ToList();
            foreach (var value in known)
                yield return ValueRow(entry.Motor.SheetId, key, unit, value, ask);
            // One number at one voltage is enough to know where a new one goes.
            if (known.Count == 0)
                yield return ValueRow(entry.Motor.SheetId, key, unit, null, ask, entry.Values.FirstOrDefault(value => value.Key == "stallTorque")?.Condition);
        }

        yield return OriginRow();
        yield return new(SenseItem, texts.Get("drive.sense"), Right: texts.Get(entry.Motor.Reverse ? "drive.reverse" : "drive.direct"), Run: () => actions.Add(new TurnMotorAction(entry.Motor.Id)));
        yield return new(RemoveItem, texts.Get("step.remove-motor"), Run: () => actions.Add(new RemoveDriveAction(entry.Motor.Id)));
    }

    private IEnumerable<Lines.Row> Kinds(Action<NumericPad, Func<double[], WindowAction>> ask)
        => TransmissionKinds.For(Shown.Joint!.Kind).Select(kind =>
        {
            var sizes = _words.Sizes(kind);
            return new Lines.Row(KindItem(kind), _words.Kind(kind), sizes.Second is null ? sizes.First : $"{sizes.First} · {sizes.Second}", Run: () => AskSizes(kind, sizes.One, sizes.Two, false, ask));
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

    private IEnumerable<Lines.Row> Transmission(Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions)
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

    private IEnumerable<Lines.Row> SpringPage(Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions)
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
    private IEnumerable<Lines.Row> Why(string word, IReadOnlyList<string> reasons)
    {
        if (Word(word) is not { } verdict)
            return [new(null, texts.Get(Shown.Stopped ? "wiring.stopped" : "making.running"), Whole: true)];
        var rows = reasons.Select(reason => new Lines.Row(null, _words.Why(reason), Word: reason is MechanicsWords.Supposed or MechanicsWords.NoSides ? Verdict.Depends : Verdict.NotVerified, Whole: true))
            .OrderBy(row => row.Word == Verdict.Depends).Prepend(new(null, texts.Get("wiring.answer"), Word: verdict));
        return verdict == Verdict.Depends ? rows.Append(new(null, texts.Get("drive.why.motion"), Whole: true)) : rows;
    }

    private Lines.Row ValueRow(Guid sheet, string key, string unit, DataValue? value, Action<NumericPad, Func<double[], WindowAction>> ask, string? condition = null)
        => new(ValueItem(key) + (value?.Condition is { } at ? $" {at}" : null), _words.Name(key), value is null ? null : _words.From(value), Right: _words.Shown(value), Marked: value is null, Run: () =>
        {
            var pad = Pad(key, value?.Unit ?? unit, value?.Value);
            ask(pad, values => new SetDriveValueAction(sheet, key, value?.Unit ?? unit, value?.Condition ?? condition, Typed(pad, values), Origin));
        });

    // The origin goes with each number that the person types after it.
    private Lines.Row OriginRow() => new(OriginItem, texts.Get("drive.origin"), Right: _words.State(Origin), Run: () => _origin = (_origin + 1) % DriveWords.Origins.Length);

    private NumericPad Pad(string key, string unit, string? now) => new(_words.Name(key), DriveWords.Unit(unit), new PadField(_words.Name(key), now ?? string.Empty));

    // An empty field gives 0, and 0 is a value here: no play, or a screw that holds alone. So an empty field gives no number.
    private static double? Typed(NumericPad pad, double[] values) => string.IsNullOrWhiteSpace(pad.Fields[0].Text) ? null : values[0];

    private static DataValue? ValueOf(IReadOnlyList<DataValue> values, string key) => values.FirstOrDefault(value => value.Key == key);

    // The look of the list of lines, as the one of « Câbler »: a column on the left of a PC, and a sheet at the bottom of a phone. One tap on a line is one
    // step, so a finger does the same as the mouse. The tool gives the lines, and this class draws them.
    internal sealed class Lines(WindowTexts texts, string name)
    {
        // The room that the column takes from the left of the scene of a PC.
        public const float Room = 344f;

        private const float Width = 330f;

        // A line of the page. A text that is Whole takes the lines that it needs. Marked is the accent of a line that waits for the person.
        public sealed record Row(string? Item, string Text, string? Under = null, string? Right = null, Verdict? Word = null, bool Marked = false, bool Whole = false, Action? Run = null);

        // Page has its own place in its list. Back is null on the first page.
        public sealed record Sheet(string Page, string Title, Action? Back, IReadOnlyList<Row> Rows, (string Name, Action Run)? Main);

        public string BackItem { get; } = $"{name} back";

        public string CloseItem { get; } = $"{name} close";

        public string MainItem { get; } = $"{name} main";

        public Vector4? Box { get; private set; }

        // The top of the highest sheet of an upright phone, or null. The scene keeps its place above it on each page.
        public float? Ceiling { get; private set; }

        public bool Covers(double x, double y) => Box is { } box && Theme.Within(box, x, y);

        public void Hide() => Box = null;

        public void Close() => (Box, Ceiling) = (null, null);

        public string Say(Verdict word) => texts.Get(word switch
        {
            Verdict.Good => "making.good",
            Verdict.Depends => "making.depends",
            Verdict.Refused => "making.refused",
            _ => "making.not-verified",
        });

        // Head is the height of the top bar of a phone, and Under is the room of the bars at the bottom. True when the person closes the tool.
        public bool Draw(Sheet sheet, BarsState bars, float head, float under, IDictionary<string, Vector4> items)
        {
            var (display, safe, small) = (bars.Display, bars.Safe, Theme.Small(bars.Display));
            // A press that opened the page is no press on its lines.
            var fresh = Box is null;
            var least = small ? Theme.Finger : Theme.Pointer;
            var (title, foot) = (least + 12f, sheet.Main is null ? 8f : least + 16f);
            var top = safe.Y + (small ? Theme.Low(display) ? 58f : 64f : 72f);
            var room = display.Y - safe.W - under - top - 8f;
            var width = small ? MathF.Min(display.X - safe.X - safe.Z, 560f) : Width;
            Ceiling = small && !Theme.Low(display) ? safe.Y + head + MathF.Max(180f, display.Y * 0.25f) : null;
            if (Ceiling is { } ceiling)
                room = MathF.Min(room, display.Y - safe.W - under - ceiling);
            ImGui.PushFont(Theme.BarFont);
            var text = width - 32f - Theme.ScrollBar;
            var height = MathF.Min(title + foot + sheet.Rows.Sum(High) + 4f, room);
            var at = small ? new Vector2(MathF.Round((display.X - width) / 2f), display.Y - safe.W - under - height) : new Vector2(safe.X + 14f, top);
            Box = Theme.BeginBar($"###{name}{small}", at, new Vector2(width, height), 14f, Theme.Bar | 0xFF000000, front: small && fresh);
            var list = ImGui.GetWindowDrawList();
            Action? run = null;
            var start = 14f;
            if (sheet.Back is { } back)
            {
                if (Theme.Round(BackItem, "back", texts.Get("wiring.back"), at + new Vector2(6f, 6f), least, false, items) && !fresh)
                    run = back;
                start = least + 14f;
            }

            list.AddText(at + new Vector2(start, 6f + ((least - ImGui.GetTextLineHeight()) / 2f)), Theme.BarText, Theme.Fit(sheet.Title, width - start - least - 14f));
            var closed = Theme.Round(CloseItem, "close", texts.Get("space.close"), at + new Vector2(width - least - 6f, 6f), least, false, items);
            ImGui.SetCursorScreenPos(at + new Vector2(6f, title));
            ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, Theme.ScrollBar);
            ImGui.BeginChild($"Lines {sheet.Page}", new Vector2(width - 12f, height - title - foot));
            var free = !Theme.Scroll() && !fresh;
            var origin = ImGui.GetWindowPos() - new Vector2(0f, ImGui.GetScrollY());
            var wide = ImGui.GetContentRegionAvail().X;
            var y = 0f;
            foreach (var row in sheet.Rows)
            {
                var size = new Vector2(wide, High(row));
                if (Line(row, origin + new Vector2(0f, y), size, text, items) && free)
                    run = row.Run;
                y += size.Y;
            }

            ImGui.SetCursorPos(new Vector2(0f, y));
            ImGui.Dummy(Vector2.One);
            ImGui.EndChild();
            ImGui.PopStyleVar();
            if (sheet.Main is { } main)
            {
                var (place, button) = (at + new Vector2(10f, height - least - 8f), new Vector2(width - 20f, least));
                if (Theme.Press(MainItem, place, button, items) && !fresh)
                    run = main.Run;
                list.AddRectFilled(place, place + button, Theme.Accent, 9f);
                var label = Theme.Fit(main.Name, button.X - 16f);
                list.AddText(place + ((button - ImGui.CalcTextSize(label)) / 2f), Theme.OnAccent, label);
            }

            ImGui.PopFont();
            ImGui.End();
            run?.Invoke();
            return closed;

            float High(Row row) => row.Whole ? ImGui.CalcTextSize(Theme.Lines(row.Text, text - 20f), text - 20f).Y + 14f : row.Under is null ? least : small ? 54f : 46f;
        }

        private bool Line(Row row, Vector2 at, Vector2 size, float text, IDictionary<string, Vector4> items)
        {
            // A row out of sight is no place for a finger.
            var middleY = at.Y + (size.Y / 2f) - ImGui.GetWindowPos().Y;
            var pressed = row.Item is { } item && middleY > 0f && middleY < ImGui.GetWindowHeight() && Theme.Press(item, at, size, items);
            var list = ImGui.GetWindowDrawList();
            if (row.Whole)
            {
                if (row.Word is { } sign)
                    Sign(list, sign, at + new Vector2(8f, 10f));
                list.AddText(ImGui.GetFont(), ImGui.GetFontSize(), at + new Vector2(row.Word is null ? 8f : 28f, 7f), row.Word is null ? Theme.BarQuiet : Theme.BarText, Theme.Lines(row.Text, text - 20f), text - 20f);
                return pressed;
            }

            if (row.Marked)
                list.AddRectFilled(at + new Vector2(0f, 5f), at + new Vector2(3f, size.Y - 5f), Theme.Accent, 2f);
            var middle = at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f);
            var line = row.Under is null ? middle : at.Y + (size.Y / 2f) - ImGui.GetTextLineHeight();
            var right = row.Right ?? (row.Word is { } word ? Say(word) : null);
            var wide = 0f;
            ImGui.PushFont(Theme.LabelFont);
            if (right is not null)
            {
                right = Theme.Fit(right, size.X * 0.6f);
                wide = ImGui.CalcTextSize(right).X;
                list.AddText(new Vector2(at.X + size.X - wide - 8f, row.Under is null ? at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f) : line + 1f), row.Word is null ? Theme.BarQuiet : Theme.BarText, right);
                if (row.Right is null && row.Word is { } shown)
                {
                    wide += 18f;
                    Sign(list, shown, new Vector2(at.X + size.X - wide - 8f, line + 3f));
                }
            }

            if (row.Under is { } under)
                list.AddText(new Vector2(at.X + 8f, at.Y + (size.Y / 2f) + 2f), Theme.BarQuiet, Theme.Fit(under, size.X - 16f));
            ImGui.PopFont();
            list.AddText(new Vector2(at.X + 8f, line), row.Marked ? Theme.Accent : Theme.BarText, Theme.Fit(row.Text, size.X - 28f - wide));
            return pressed;
        }

        // The word always has its sign, so the state never stands by its colour.
        private static void Sign(ImDrawListPtr list, Verdict word, Vector2 at)
        {
            if (word == Verdict.Depends)
            {
                var centre = at + new Vector2(5f, 6f);
                list.AddCircle(centre, 5.5f, Theme.BarText, 0, 1.5f);
                list.PathArcTo(centre, 5.5f, MathF.PI / 2f, MathF.PI * 1.5f);
                list.PathFillConvex(Theme.BarText);
            }
            else
                Theme.Mark(list, word switch { Verdict.Good => true, Verdict.Refused => false, _ => null }, at, 10f, word switch { Verdict.Good => Theme.BarGreen, Verdict.Refused => Theme.BarRed, _ => Theme.BarText });
        }
    }
}
