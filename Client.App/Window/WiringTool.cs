using System.Globalization;
using System.Numerics;
using Client.Core.Numeric;
using Design.Contracts.Wiring;
using Design.Core.Queries;
using Design.Values;
using ImGuiNET;

namespace Client.App.Ui;

// The tool « Câbler »: the parts, the pins of one, the other part, its pin, the wire, then the answer. Each step is a list, so a finger does the same as the mouse
// and nothing needs a drag. A tap on a part in the scene is the same as its line. The tool calculates nothing: it shows the words that Show gives.
internal sealed class WiringTool(WindowTexts texts)
{
    // The room that the column takes from the left of the scene of a PC.
    public const float Room = 344f;

    public const string BackItem = "Wiring back", CloseItem = "Wiring close", MainItem = "Wiring main", SheetItem = "Wiring sheet", LengthItem = "Wiring length", ColorItem = "Wiring color",
        CutItem = "Wiring disconnect", SeenItem = "Wiring seen", MeasuredItem = "Wiring measured", RemoveItem = "Wiring remove", PlaceItem = "Wiring place", WhyItem = "Wiring why", CableItem = "Wiring cable", NoticeItem = "Wiring notice";

    private const float Width = 330f;

    private static readonly string[] Colors = ["red", "black", "yellow", "green", "blue", "white"];

    private enum Page { Parts, Library, Pins, Others, OtherPins, Wire, Answer, Path, Why, Fixes, Notice }

    private Func<Guid, Vector4?> _boxOf = _ => null;
    private Page _page, _fixFrom;
    private Guid? _part, _other, _wire, _selected, _fixing;
    private string? _pin, _otherPin;
    private int _sheet, _color, _cable;
    private double? _length;

    // Used is true for a pin with a wire. Needed is true for a pin that waits for its wire. Plug is the plug of the pin.
    public sealed record Pin(string Id, string Name, string Role, string RoleName, bool Used, bool Needed, string? Plug);

    // At is the place of the travel that a reason is about: the first point of its section and the angle of the joint.
    public sealed record Reason(string Text, Verdict Word, bool OnPath = false, (int First, double Angle)? At = null);

    // Word is null while the check runs. MayPlace is true for a part whose sheet gives its shape and that has no body.
    public sealed record Part(Guid Id, string Name, string Kind, bool Motor, Guid? Body, bool MayPlace, Verdict? Word, IReadOnlyList<Pin> Pins, string? Unseen, IReadOnlyList<Reason> Reasons);

    // Ends is the place of the two plugs, or null while the check runs or when a plug has no place.
    public sealed record Wire(Guid Id, string Label, Guid A, Guid B, string? Color, string? Length, string? Sheet, Verdict? Word, IReadOnlyList<Reason> Reasons, Guid? Cable,
        Guid? SheetId = null, IReadOnlyList<PlugSpot?>? Ends = null);

    // Row S5.10: one correction of « Corriger », with its words before and after.
    public sealed record Fix(string Name, string About, Reason Before, Reason After, string Count);

    public sealed record Choice(string Name, string Kind, string Key, Guid? Sheet);

    // Guide says what to do next. First is the part or the wire of the worst line.
    public sealed record State(bool Running, bool Stopped, bool Old, string Guide, Guid? First, IReadOnlyList<Part> Parts, IReadOnlyList<Wire> Wires, IReadOnlyList<Choice> Choices, IReadOnlyList<Choice> Sheets,
        IReadOnlyList<Choice> Cables, IReadOnlyList<Stage> Stages)
    {
        // The answer about the travel of each path. It is empty while the check runs.
        public IReadOnlyDictionary<Guid, WireMotionInfo> Motions { get; init; } = new Dictionary<Guid, WireMotionInfo>();
    }

    // Row S5.16 (TASK-1689): one step of the notice, with the name that the device keeps.
    public sealed record Stage(string Key, string Title, string About);

    // A line of the page. A text that is Whole takes the lines that it needs. Marked is the accent of a line that fits.
    private sealed record Row(string? Item, string Text, string? Under = null, string? Right = null, Verdict? Word = null, uint? Dot = null, bool Marked = false, bool Whole = false, Action? Run = null);

    public static string PartItem(Guid part) => $"Wiring part {part}";

    public static string PinItem(string pin) => $"Wiring pin {pin}";

    public static string WireItem(Guid wire) => $"Wiring wire {wire}";

    public static string ChoiceItem(string key) => $"Wiring choice {key}";

    public static string StageItem(string key) => $"Wiring step {key}";

    public static string FixItem(int number) => $"Wiring fix {number}";

    public bool Open { get; private set; }

    // The part or the wire of the page « Corriger », or null when that page does not show.
    public Guid? Fixing => Open && _page == Page.Fixes ? _fixing : null;

    // What the page « Corriger » says while there is no correction to show, or null.
    public string? FixWaits { get; private set; }

    public IReadOnlyList<Fix> Fixes { get; private set; } = [];

    public State Shown { get; private set; } = new(true, false, false, string.Empty, null, [], [], [], [], [], []);

    // The steps that the person did, from the oldest. The device keeps them, not the project.
    public List<string> Done { get; } = [];

    public Vector4? Box { get; private set; }

    // Row S5.9: the top of the highest sheet of an upright phone, or null. The scene keeps its place above it on each page.
    public float? Ceiling { get; private set; }

    // The colour of a wire has a name, so a person who does not see the colours reads it.
    public static uint Ink(string? color) => color switch
    {
        "red" => 0xFF4040E0,
        "black" => 0xFF303030,
        "yellow" => 0xFF30D0F0,
        "green" => 0xFF50B050,
        "blue" => 0xFFE08030,
        "white" => 0xFFF0F0F0,
        _ => 0xFFA0A0A0,
    };

    public void Show(State state, Func<Guid, Vector4?> box) => (Shown, _boxOf) = (state, box);

    // Waits is what the page says while the app has no answer.
    public void ShowFixes(string? waits, IReadOnlyList<Fix> fixes) => (FixWaits, Fixes) = (waits, fixes);

    // The bars wait behind an open pad of a phone, and the tool stays open.
    public void Hide() => Box = null;

    public void Close() => (Box, Ceiling, Open) = (null, null, false);

    public bool Covers(double x, double y) => Box is { } box && Theme.Within(box, x, y);

    // The part in the hand is the first part of the wire.
    public void Toggle(Guid? body)
    {
        if (Open)
        {
            Close();
            return;
        }

        (Open, _page, _part, _selected) = (true, Page.Parts, null, body);
        Touch(body);
    }

    // One step back, then the tool closes. A wire that the project refused comes back to its page.
    public void Back()
    {
        switch (_page)
        {
            case Page.Parts:
                Close();
                break;
            case Page.Why:
            case Page.Others:
                _page = Page.Pins;
                break;
            case Page.OtherPins:
                _page = Page.Others;
                break;
            case Page.Wire:
                _page = Page.OtherPins;
                break;
            case Page.Fixes:
                _page = _fixFrom;
                break;
            case Page.Path when Moving:
                Moving = false;
                break;
            case Page.Path:
                _page = Page.Answer;
                break;
            case Page.Answer when WireOf(_wire) is null && _otherPin is not null:
                _page = Page.Wire;
                break;
            default:
                _page = Page.Parts;
                break;
        }
    }

    // A suggestion only: each other pin stays possible, and the check gives the word.
    public static bool Fits(string a, string b, bool motorA, bool motorB) => One(a, b, motorB) || One(b, a, motorA);

    private static bool One(string from, string to, bool motor) => (from, to) switch
    {
        ("plus" or "plusOut" or "none", "plus" or "plusOut") => true,
        ("minus", "minus") or ("sda", "sda") or ("scl", "scl") or ("servoBus", "servoBus") or ("uartTx", "uartRx") => true,
        ("digitalOut" or "digitalBoth" or "pwmOut", "digitalIn" or "digitalBoth") => true,
        ("motorOut", "plus" or "minus") => motor,
        _ => false,
    };

    public Part? PartOf(Guid? id) => Shown.Parts.FirstOrDefault(part => part.Id == id);

    // The wire, or the worst wire of the cable.
    public Wire? WireOf(Guid? id) => id is null ? null : Shown.Wires.Where(wire => wire.Id == id || wire.Cable == id).MinBy(wire => wire.Word switch { Verdict.Refused => 0, Verdict.NotVerified => 1, Verdict.Depends => 2, _ => 3 });

    private Pin? PinOf(Guid? part, string? pin) => PartOf(part)?.Pins.FirstOrDefault(line => line.Id == pin);

    private bool FitsHand(Part part, Pin pin) => PartOf(_part) is { } hand && PinOf(_part, _pin) is { } mine && Fits(mine.Role, pin.Role, hand.Motor, part.Motor);

    private void Touch(Guid? body)
    {
        if (body is null || Shown.Parts.FirstOrDefault(part => part.Body == body) is not { } touched)
            return;
        if (_page == Page.Others && touched.Id != _part)
            (_other, _page) = (touched.Id, Page.OtherPins);
        else if (_page is Page.Parts or Page.Pins or Page.Why)
            (_part, _page) = (touched.Id, Page.Pins);
    }

    // Under is the room of the bars at the bottom.
    // Head is the height of the top bar of a phone. Local opens a pad whose value stays in the tool, and ask a pad whose value goes to the project.
    public void Draw(BarsState bars, float head, float under, Action<NumericPad, Action<double[]>> local, Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions,
        IDictionary<string, Vector4> items)
    {
        if (_selected != bars.Selection)
            Touch(_selected = bars.Selection);
        // An undo can take away the part or the wire of the page.
        var gone = _page switch
        {
            Page.Pins or Page.Others or Page.Why => PartOf(_part) is null,
            Page.OtherPins or Page.Wire => PartOf(_part) is null || PartOf(_other) is null,
            Page.Answer or Page.Path => !Shown.Running && WireOf(_wire) is null,
            Page.Fixes => PartOf(_fixing) is null && WireOf(_fixing) is null,
            _ => false,
        };
        if (gone)
            _page = Page.Parts;
        Marks(Theme.Small(bars.Display));

        var (display, safe, small) = (bars.Display, bars.Safe, Theme.Small(bars.Display));
        var fresh = Box is null;
        var (least, side) = small ? (Theme.Finger, Theme.Finger) : (Theme.Pointer, Theme.Pointer);
        var rows = Rows(local, ask, actions);
        var main = Main(actions);
        var (title, foot) = (side + 12f, main is null ? 8f : least + 16f);
        var top = safe.Y + (small ? Theme.Low(display) ? 58f : 64f : 72f);
        var room = display.Y - safe.W - under - top - 8f;
        var width = small ? MathF.Min(display.X - safe.X - safe.Z, 560f) : Width;
        Ceiling = small && !Theme.Low(display) ? safe.Y + head + MathF.Max(130f, display.Y * 0.25f) : null;
        if (Ceiling is { } ceiling)
            room = MathF.Min(room, display.Y - safe.W - under - ceiling);
        ImGui.PushFont(Theme.BarFont);
        var text = width - 12f - 20f - Theme.ScrollBar;
        float High(Row row) => row.Whole ? MathF.Max(ImGui.CalcTextSize(Theme.Lines(row.Text, text - 20f), text - 20f).Y + 14f, row.Item is null ? 0f : least) : row.Under is null ? least : small ? 54f : 46f;
        var height = MathF.Min(title + foot + rows.Sum(High) + 4f, room);
        var at = small ? new Vector2(MathF.Round((display.X - width) / 2f), display.Y - safe.W - under - height) : new Vector2(safe.X + 14f, top);
        Box = Theme.BeginBar(small ? "###WiringSheet" : "###WiringColumn", at, new Vector2(width, height), 14f, Theme.Bar | 0xFF000000, front: small && fresh);
        var list = ImGui.GetWindowDrawList();
        var start = 14f;
        if (_page != Page.Parts)
        {
            if (Theme.Round(BackItem, "back", texts.Get("wiring.back"), at + new Vector2(6f, 6f), side, false, items) && !fresh)
                Back();
            start = side + 14f;
        }

        list.AddText(at + new Vector2(start, 6f + ((side - ImGui.GetTextLineHeight()) / 2f)), Theme.BarText, Theme.Fit(Title(), width - start - side - 14f));
        var closed = Theme.Round(CloseItem, "close", texts.Get("space.close"), at + new Vector2(width - side - 6f, 6f), side, false, items);
        ImGui.SetCursorScreenPos(at + new Vector2(6f, title));
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, Theme.ScrollBar);
        // Each page has its own place in its list.
        ImGui.BeginChild($"Lines {_page}", new Vector2(width - 12f, height - title - foot));
        var free = !Theme.Scroll() && !fresh;
        var origin = ImGui.GetWindowPos() - new Vector2(0f, ImGui.GetScrollY());
        var room2 = ImGui.GetContentRegionAvail().X;
        var y = 0f;
        Action? run = null;
        foreach (var row in rows)
        {
            var size = new Vector2(room2, High(row));
            if (Line(row, origin + new Vector2(0f, y), size, text, items) && free)
                run = row.Run;
            y += size.Y;
        }

        ImGui.SetCursorPos(new Vector2(0f, y));
        ImGui.Dummy(Vector2.One);
        ImGui.EndChild();
        ImGui.PopStyleVar();
        if (main is { } button)
        {
            var (place, wide) = (at + new Vector2(10f, height - least - 8f), new Vector2(width - 20f, least));
            if (Theme.Press(MainItem, place, wide, items) && !fresh)
                run = button.Run;
            list.AddRectFilled(place, place + wide, Theme.Accent, 9f);
            var label = Theme.Fit(button.Name, wide.X - 16f);
            list.AddText(place + ((wide - ImGui.CalcTextSize(label)) / 2f), Theme.OnAccent, label);
        }

        ImGui.PopFont();
        ImGui.End();
        run?.Invoke();
        if (closed)
            Close();
    }

    private string Title() => _page switch
    {
        Page.Library => texts.Get("wiring.add"),
        Page.Pins or Page.Why => PartOf(_part)?.Name ?? string.Empty,
        Page.Others => FitCard.With(texts.Get("wiring.toward"), Start()),
        Page.OtherPins => PartOf(_other)?.Name ?? string.Empty,
        Page.Wire => texts.Get("wiring.new"),
        Page.Fixes => texts.Get("wiring.fix"),
        Page.Notice => texts.Get("wiring.notice"),
        Page.Path => texts.Get("wiring.draw"),
        Page.Answer => WireOf(_wire)?.Label ?? texts.Get("wiring.new"),
        _ => texts.Get("tool.wire"),
    };

    private string Start() => $"{PartOf(_part)?.Name} {PinOf(_part, _pin)?.Name}";

    private (string Name, Action Run)? Main(ICollection<WindowAction> actions)
    {
        if (Shown.Stopped && _page is (Page.Parts or Page.Answer or Page.Path or Page.Why))
            return (texts.Get("wiring.again"), () => actions.Add(new WiringAgainAction()));
        return _page switch
        {
            Page.Parts => (texts.Get("wiring.add"), () => _page = Page.Library),
            Page.Answer when WireOf(_wire) is { } wire && MayCorrect(wire.Reasons) => (texts.Get("wiring.fix"), () => Correct(wire.Id)),
            Page.Why when PartOf(_part) is { } part && MayCorrect(part.Reasons) => (texts.Get("wiring.fix"), () => Correct(part.Id)),
            Page.Why => (texts.Get("wiring.connect"), () => _page = Page.Pins),
            Page.Wire => (texts.Get("wiring.create"), () => Create(actions)),
            Page.Notice => (texts.Get("wiring.notice.pdf"), () => actions.Add(new ExportNoticeAction(WiringNotice.Pdf))),
            _ => null,
        };
    }

    private static bool MayCorrect(IReadOnlyList<Reason> reasons) => reasons.Any(reason => reason.Word is Verdict.Refused or Verdict.Depends);

    private void Correct(Guid subject) => (_fixing, _fixFrom, _page, FixWaits, Fixes) = (subject, _page, Page.Fixes, texts.Get("repeat.calculating"), []);

    // The plugs of the two pins, when a ready-made cable can join them.
    private (string A, string B)? Plugs() => Shown.Cables.Count > 0 && PinOf(_part, _pin)?.Plug is { } a && PinOf(_other, _otherPin)?.Plug is { } b ? (a, b) : null;

    private Choice? Cable() => Plugs() is null || _cable == 0 || _cable > Shown.Cables.Count ? null : Shown.Cables[_cable - 1];

    private void Create(ICollection<WindowAction> actions)
    {
        if (_part is not { } a || _pin is null || _other is not { } b || _otherPin is null)
            return;
        var sheet = Shown.Sheets.Count == 0 ? null : Shown.Sheets[_sheet % Shown.Sheets.Count];
        _wire = Guid.NewGuid();
        actions.Add(Cable() is { } cable && Plugs() is { } plugs ? new ConnectCableAction(_wire.Value, a, plugs.A, b, plugs.B, cable.Key, cable.Sheet, _length)
            : new ConnectAction(_wire.Value, a, _pin, b, _otherPin, sheet?.Key, sheet?.Sheet, _length, Colors[_color]));
        _page = Page.Answer;
    }

    private List<Row> Rows(Action<NumericPad, Action<double[]>> local, Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions)
    {
        var rows = new List<Row>();
        if (_page is Page.Parts or Page.Pins or Page.Answer or Page.Path or Page.Why && (Shown.Running || Shown.Stopped))
            rows.Add(new(null, texts.Get(Shown.Stopped ? "wiring.stopped" : Shown.Old ? "wiring.old" : "making.running"), Word: Shown.Stopped ? Verdict.NotVerified : null, Whole: true));
        switch (_page)
        {
            case Page.Parts:
                if (Shown.Guide.Length > 0)
                    rows.Add(new(Shown.First is null ? null : WhyItem, Shown.Guide, Word: Shown.First is null ? null : WordOf(Shown.First.Value), Whole: true, Run: () => Explain(Shown.First)));
                if (Shown.Parts.Count > 0)
                    rows.Add(new(null, texts.Get("wiring.parts"), Whole: true));
                rows.AddRange(Shown.Parts.Select(part => new Row(PartItem(part.Id), part.Name, Free(part), Word: part.Word, Run: () => (_part, _page) = (part.Id, Page.Pins))));
                if (Shown.Wires.Count > 0)
                {
                    rows.Add(new(NoticeItem, texts.Get("wiring.notice"), Progress(), Run: () => _page = Page.Notice));
                    var refused = Shown.Wires.Count(wire => wire.Word == Verdict.Refused);
                    rows.Add(new(null, FitCard.With(texts.Get(refused == 0 ? "wiring.connections" : "wiring.connections-refused"), Shown.Wires.Count, refused), Whole: true));
                }

                rows.AddRange(Shown.Wires.Select(wire => new Row(WireItem(wire.Id), wire.Label, $"{wire.Sheet ?? texts.Get("wiring.no-sheet")} · {wire.Length ?? texts.Get("wiring.no-length")}", Word: wire.Word, Dot: Ink(wire.Color),
                    Run: () => Explain(wire.Id))));
                break;
            case Page.Notice:
                rows.Add(new(null, texts.Get("wiring.notice.about"), Whole: true));
                foreach (var (format, name) in new[] { (WiringNotice.Svg, "wiring.notice.svg"), (WiringNotice.Csv, "wiring.notice.csv") })
                    rows.Add(new(StageItem(format), texts.Get(name), Run: () => actions.Add(new ExportNoticeAction(format))));
                rows.Add(new(null, Progress(), Whole: true));
                rows.AddRange(Shown.Stages.Select((stage, i) => new Row(StageItem(stage.Key), $"{i + 1}. {stage.Title}", stage.About, texts.Get(Done.Contains(stage.Key) ? "wiring.notice.done" : "wiring.notice.to-do"),
                    Marked: !Done.Contains(stage.Key), Run: () =>
                    {
                        if (!Done.Remove(stage.Key))
                            Done.Add(stage.Key);
                        actions.Add(new KeepStepsAction([.. Done]));
                    })));
                break;
            case Page.Library:
                rows.AddRange(Shown.Choices.Select(choice => new Row(ChoiceItem(choice.Key), choice.Name, choice.Kind, Run: () =>
                {
                    actions.Add(new AddPartAction(choice.Key, choice.Sheet));
                    _page = Page.Parts;
                })));
                break;
            case Page.Pins when PartOf(_part) is { } part:
                if (part.Reasons.FirstOrDefault(reason => reason.Word != Verdict.Good) is { } worst)
                    rows.Add(new(WhyItem, worst.Text, Word: worst.Word, Whole: true, Run: () => _page = Page.Why));
                rows.AddRange(part.Pins.Select(pin => new Row(PinItem(pin.Id), pin.Name, Under(pin), texts.Get(pin.Used ? "wiring.used" : "wiring.free"), Marked: pin.Needed, Run: () => (_pin, _page) = (pin.Id, Page.Others))));
                if (part.MayPlace)
                    rows.Add(new(PlaceItem, texts.Get("wiring.place"), Run: () => actions.Add(new PlacePartAction(part.Id))));
                rows.Add(new(RemoveItem, texts.Get("wiring.remove"), Run: () =>
                {
                    actions.Add(new RemovePartAction(part.Id));
                    _page = Page.Parts;
                }));
                break;
            case Page.Others:
                var others = Shown.Parts.Where(part => part.Id != _part).Select(part => (Part: part, Good: part.Pins.Any(pin => !pin.Used && FitsHand(part, pin)))).OrderByDescending(line => line.Good).ToList();
                rows.Add(new(null, texts.Get(others.Count == 0 ? "wiring.no-other" : "wiring.choose-other"), Whole: true));
                rows.AddRange(others.Select(line => new Row(PartItem(line.Part.Id), line.Part.Name, line.Good ? texts.Get("wiring.fits") : line.Part.Kind, Marked: line.Good, Run: () => (_other, _page) = (line.Part.Id, Page.OtherPins))));
                break;
            case Page.OtherPins when PartOf(_other) is { } part:
                rows.Add(new(null, FitCard.With(texts.Get("wiring.toward"), Start()), Whole: true));
                rows.AddRange(part.Pins.OrderByDescending(pin => FitsHand(part, pin)).Select(pin => new Row(PinItem(pin.Id), pin.Name, FitsHand(part, pin) ? $"{pin.RoleName} · {texts.Get("wiring.fits")}" : pin.RoleName,
                    texts.Get(pin.Used ? "wiring.used" : "wiring.free"), Marked: FitsHand(part, pin), Run: () =>
                    {
                        (_otherPin, _length, _cable, _page) = (pin.Id, null, 0, Page.Wire);
                        _color = PinOf(_part, _pin)?.Role switch { "plus" or "plusOut" => 0, "minus" => 1, _ => 2 };
                    })));
                break;
            case Page.Wire:
                rows.Add(new(null, FitCard.With(texts.Get("wiring.wire"), PartOf(_part)?.Name, PinOf(_part, _pin)?.Name, PartOf(_other)?.Name, PinOf(_other, _otherPin)?.Name), Whole: true));
                var cable = Cable();
                if (Plugs() is not null)
                    rows.Add(new(CableItem, texts.Get("wiring.cable"), Right: cable?.Name ?? texts.Get("wiring.no-cable"), Run: () => _cable = (_cable + 1) % (Shown.Cables.Count + 1)));
                if (cable is null)
                    rows.Add(new(SheetItem, texts.Get("wiring.sheet"), Right: Shown.Sheets.Count == 0 ? texts.Get("wiring.no-sheet") : Shown.Sheets[_sheet % Shown.Sheets.Count].Name, Run: () => _sheet++));
                rows.Add(new(LengthItem, texts.Get("wiring.length"), Right: _length is { } known ? FitCard.With(texts.Get("wiring.mm"), FitCard.Length(known)) : texts.Get("wiring.no-length"),
                    Run: () => local(LengthPad(), values => _length = values[0] > 0 ? values[0] : null)));
                if (cable is null)
                    rows.Add(new(ColorItem, texts.Get("wiring.color"), Right: ColorName(Colors[_color]), Dot: Ink(Colors[_color]), Run: () => _color = (_color + 1) % Colors.Length));
                rows.Add(new(null, texts.Get(cable is null ? "wiring.length-note" : "wiring.cable-note"), Whole: true));
                break;
            case Page.Answer when WireOf(_wire) is { } wire:
                // The length stands before the other reasons: it is what the person changes here.
                var why = Reasons(wire.Reasons, wire.Word).ToList();
                rows.AddRange(why.Take(2));
                // A drawn path gives the length of a wire. A cable that a person buys keeps its own.
                var cut = ToCut(wire);
                if (cut is null || wire.Cable is not null)
                    rows.Add(new(LengthItem, texts.Get("wiring.length"), Right: wire.Length ?? texts.Get("wiring.no-length"), Marked: wire.Length is null, Run: () => ask(LengthPad(), values => new WireLengthAction(wire.Id, values[0]))));
                if (MayDraw(wire))
                    rows.Add(new(DrawItem, texts.Get("wiring.draw"), Right: cut, Run: () => (_page, Point, Moving) = (Page.Path, null, false)));
                rows.AddRange(why.Skip(2));
                rows.Add(new(CutItem, texts.Get("wiring.disconnect"), wire.Cable is null ? null : texts.Get("wiring.whole-cable"), Run: () =>
                {
                    actions.Add(new DisconnectAction(wire.Id));
                    _page = Page.Parts;
                }));
                rows.Add(new(null, texts.Get("wiring.not-counted"), Whole: true));
                break;
            case Page.Path when WireOf(_wire) is { } wire:
                rows.AddRange(PathRows(wire, local, actions));
                break;
            case Page.Fixes when FixWaits is not null || Fixes.Count == 0:
                rows.Add(new(null, FixWaits ?? texts.Get("wiring.fix.none"), Whole: true));
                break;
            case Page.Fixes:
                foreach (var (i, fix) in Fixes.Index())
                {
                    rows.Add(new(null, $"{fix.Name}. {fix.About}", Whole: true));
                    rows.Add(new(null, fix.Before.Text, Word: fix.Before.Word, Whole: true));
                    rows.Add(new(null, fix.After.Text, Word: fix.After.Word, Whole: true));
                    rows.Add(new(FixItem(i), texts.Get("wiring.fix.apply"), fix.Count, Marked: true, Run: () =>
                    {
                        actions.Add(new FixAction(i));
                        _page = _fixFrom;
                    }));
                }

                rows.Add(new(null, texts.Get("wiring.not-counted"), Whole: true));
                break;
            case Page.Why when PartOf(_part) is { } part:
                rows.AddRange(Reasons(part.Reasons, part.Word));
                if (part.Unseen is { } connector)
                {
                    var plug = FitCard.With(texts.Get("wiring.plug"), connector);
                    rows.Add(new(SeenItem, texts.Get("wiring.seen"), plug, Marked: true, Run: () => actions.Add(new ConfirmOrderAction(part.Id, connector, PinOrderRecord.Marking))));
                    rows.Add(new(MeasuredItem, texts.Get("wiring.measured"), plug, Marked: true, Run: () => actions.Add(new ConfirmOrderAction(part.Id, connector, PinOrderRecord.Meter))));
                }

                rows.Add(new(null, texts.Get("wiring.not-counted"), Whole: true));
                break;
            default:
                break;
        }

        return rows;
    }

    // The word of the whole first, then why.
    private string Progress() => FitCard.With(texts.Get("wiring.notice.progress"), Shown.Stages.Count(stage => Done.Contains(stage.Key)), Shown.Stages.Count);

    private IEnumerable<Row> Reasons(IReadOnlyList<Reason> reasons, Verdict? word)
        => word is null ? [] : reasons.Select(reason => new Row(null, reason.Text, Word: reason.Word, Whole: true)).Prepend(new Row(null, texts.Get("wiring.answer"), Word: word));

    private NumericPad LengthPad() => new(texts.Get("wiring.length"), "mm", new PadField(texts.Get("wiring.length"), string.Empty));

    private Verdict? WordOf(Guid id) => PartOf(id)?.Word ?? WireOf(id)?.Word;

    private void Explain(Guid? id)
    {
        if (PartOf(id) is not null)
            (_part, _page) = (id, Page.Why);
        else
            (_wire, _otherPin, _page) = (id, null, Page.Answer);
    }

    // A part with the name of its kind does not show the word two times.
    private string Free(Part part) => part.Name.StartsWith(part.Kind, StringComparison.CurrentCulture) ? FitCard.With(texts.Get("wiring.free-pins"), part.Pins.Count(pin => !pin.Used))
        : part.Pins.Count(pin => !pin.Used) is > 0 and var free ? $"{part.Kind} · {FitCard.With(texts.Get("wiring.free-pins"), free)}" : part.Kind;

    private string Under(Pin pin) => pin.Needed ? $"{pin.RoleName} · {texts.Get("wiring.needed")}" : pin.RoleName;

    private string ColorName(string color) => texts.Get(ColorKey(color) ?? "wiring.color.white");

    public static string? ColorKey(string color) => color switch
    {
        "red" => "wiring.color.red",
        "black" => "wiring.color.black",
        "yellow" => "wiring.color.yellow",
        "green" => "wiring.color.green",
        "blue" => "wiring.color.blue",
        "white" => "wiring.color.white",
        _ => null,
    };

    private string Say(Verdict word) => texts.Get(word switch
    {
        Verdict.Good => "making.good",
        Verdict.Depends => "making.depends",
        Verdict.Refused => "making.refused",
        _ => "making.not-verified",
    });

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

    private bool Line(Row row, Vector2 at, Vector2 size, float text, IDictionary<string, Vector4> items)
    {
        // A row out of sight is no place for a finger.
        var middleY = at.Y + (size.Y / 2f) - ImGui.GetWindowPos().Y;
        var pressed = row.Item is { } item && middleY > 0f && middleY < ImGui.GetWindowHeight() && Theme.Press(item, at, size, items);
        var list = ImGui.GetWindowDrawList();
        var left = 8f;
        if (row.Whole)
        {
            if (row.Word is { } sign)
                Sign(list, sign, at + new Vector2(8f, 10f));
            left = row.Word is null ? 8f : 28f;
            list.AddText(ImGui.GetFont(), ImGui.GetFontSize(), at + new Vector2(left, 7f), row.Word is null ? Theme.BarQuiet : Theme.BarText, Theme.Lines(row.Text, text - 20f), text - 20f);
            return pressed;
        }

        if (row.Marked)
            list.AddRectFilled(at + new Vector2(0f, 5f), at + new Vector2(3f, size.Y - 5f), Theme.Accent, 2f);
        if (row.Dot is { } dot)
        {
            var centre = at + new Vector2(16f, size.Y / 2f);
            list.AddCircleFilled(centre, 6f, dot);
            list.AddCircle(centre, 6.5f, Theme.BarQuiet, 0, 1f);
            left = 30f;
        }

        var middle = at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f);
        var name = row.Under is null ? middle : at.Y + (size.Y / 2f) - ImGui.GetTextLineHeight();
        var right = row.Right ?? (row.Word is { } word ? Say(word) : null);
        var wide = 0f;
        if (right is not null)
        {
            ImGui.PushFont(Theme.LabelFont);
            right = Theme.Fit(right, size.X * 0.6f);
            wide = ImGui.CalcTextSize(right).X;
            list.AddText(new Vector2(at.X + size.X - wide - 8f, row.Under is null ? at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f) : name + 1f), row.Word is null ? Theme.BarQuiet : Theme.BarText, right);
            ImGui.PopFont();
            if (row.Right is null && row.Word is { } shown)
            {
                wide += 18f;
                Sign(list, shown, new Vector2(at.X + size.X - wide - 8f, name + 3f));
            }
        }

        list.AddText(new Vector2(at.X + left, name), row.Marked ? Theme.Accent : Theme.BarText, Theme.Fit(row.Text, size.X - left - wide - 20f));
        if (row.Under is { } under)
        {
            ImGui.PushFont(Theme.LabelFont);
            list.AddText(new Vector2(at.X + left, at.Y + (size.Y / 2f) + 2f), Theme.BarQuiet, Theme.Fit(under, size.X - left - 8f));
            ImGui.PopFont();
        }

        return pressed;
    }

    // Over the scene: the wires between the parts that have a body, one word for each two parts, and an outline on the part in the hand and on those that fit.
    private void Marks(bool small)
    {
        var list = ImGui.GetBackgroundDrawList();
        foreach (var pair in Shown.Wires.GroupBy(wire => wire.A.CompareTo(wire.B) < 0 ? (wire.A, wire.B) : (wire.B, wire.A)))
        {
            if (Centre(pair.Key.Item1) is not { } a || Centre(pair.Key.Item2) is not { } b)
                continue;
            var (wires, along) = (pair.ToList(), b - a);
            var across = along.LengthSquared() < 1f ? Vector2.UnitY : Vector2.Normalize(new Vector2(-along.Y, along.X));
            for (var i = 0; i < wires.Count; i++)
            {
                var shift = across * ((i - ((wires.Count - 1) / 2f)) * 9f);
                if (Drawing is { } drawn && WireOf(drawn)?.Id != wires[i].Id)
                    continue;
                if (PathOf(wires[i]) is { } path && Lines.TryGetValue(path.WirePathId, out var lines))
                {
                    foreach (var (from, to) in lines)
                        Theme.Cased(list, from, to, Ink(wires[i].Color), 3f);
                }
                else
                    Theme.Cased(list, a + shift, b + shift, Ink(wires[i].Color), 3f);
            }

            if (Drawing is not null)
            {
                foreach (var (from, to) in FaultLine)
                    Theme.Cased(list, from, to, Theme.Refused, 4f);
                continue;
            }

            var words = wires.Select(wire => wire.Word).ToList();
            var name = words.Contains(null) ? texts.Get("making.stale") : Say(Verdicts.Worst([.. words.OfType<Verdict>()]));
            var label = small ? name : $"{name}  {FitCard.With(texts.Get("wiring.pair"), PartOf(pair.Key.Item1)?.Name, PartOf(pair.Key.Item2)?.Name)}";
            ImGui.PushFont(Theme.LabelFont);
            var size = ImGui.CalcTextSize(label) + new Vector2(34f, 10f);
            var place = ((a + b) / 2f) + (across * ((wires.Count * 9f) + 16f)) - (size / 2f);
            list.AddRectFilled(place, place + size, Theme.Bar | 0xFF000000, 8f);
            if (!words.Contains(null))
                Sign(list, Verdicts.Worst([.. words.OfType<Verdict>()]), place + new Vector2(8f, 7f));
            list.AddText(place + new Vector2(26f, 5f), Theme.BarText, label);
            ImGui.PopFont();
        }

        if (Drawing is not null)
            PathMarks(list);
        foreach (var part in Shown.Parts)
        {
            var hand = _page is not (Page.Parts or Page.Library or Page.Answer or Page.Path) && part.Id == _part;
            if ((hand || (_page == Page.Others && part.Pins.Any(pin => !pin.Used && FitsHand(part, pin)))) && part.Body is { } body && _boxOf(body) is { } box)
                list.AddRect(new Vector2(box.X, box.Y) - new Vector2(4f), new Vector2(box.Z, box.W) + new Vector2(4f), Theme.Accent, 6f, ImDrawFlags.None, hand ? 3f : 1.5f);
        }

        Vector2? Centre(Guid part) => PartOf(part)?.Body is { } body && _boxOf(body) is { } box ? new Vector2(box.X + box.Z, box.Y + box.W) / 2f : null;
    }

    // Row S5.15 (TASK-1690, sheet electronique.md 5): the page « Dessiner le chemin ». The scene takes the touches (WindowDispatch.WirePath), and this page says what to do and what the check answers.
    public const string DrawItem = "Wiring draw", MovePointItem = "Wiring point move", ClampPointItem = "Wiring point clamp", DeletePointItem = "Wiring point delete", RemovePathItem = "Wiring path remove";

    // The wire whose path the person draws, or null.
    public Guid? Drawing => Open && _page == Page.Path ? _wire : null;

    // The point in the hand, and true when the next touch gives its new place.
    public int? Point { get; set; }

    public bool Moving { get; set; }

    // The ring of a long press has the tools of the point, and not those of the space.
    public bool RingOnPoint { get; set; }

    public IReadOnlyList<WirePathInfo> Paths { get; set; } = [];

    // The drawn wires in pixels, with the id of their path, and the points that a finger can take.
    public IReadOnlyDictionary<Guid, IReadOnlyList<(Vector2 A, Vector2 B)>> Lines { get; set; } = new Dictionary<Guid, IReadOnlyList<(Vector2, Vector2)>>();

    public IReadOnlyList<WireMarks.Mark> Points { get; set; } = [];

    // A cable has one path for all its wires.
    public WirePathInfo? PathOf(Wire wire) => Paths.FirstOrDefault(path => path.ConnectionIds.Contains(wire.Cable ?? wire.Id));

    public IEnumerable<SpaceTool>? PointTools(ICollection<WindowAction> actions) => Drawing is null || !RingOnPoint || Mark() is not { } mark ? null :
    [
        new(Space.Assemble, "wire-move", texts.Get("wiring.draw.move"), "place", 0, () => Moving = true, Ring: 0),
        new(Space.Assemble, "wire-clamp", texts.Get(ClampKey(mark)), "fix", 0, () => actions.Add(new WirePointAction(mark.Index, Remove: false)), Ring: 3),
        new(Space.Assemble, "wire-delete", texts.Get("wiring.draw.delete"), "remove", 0, () => actions.Add(new WirePointAction(mark.Index, Remove: true)), Ring: 5),
    ];

    private WireMarks.Mark? Mark() => Points.Where(mark => mark.Index == Point).Select(mark => (WireMarks.Mark?)mark).FirstOrDefault();

    private static string ClampKey(WireMarks.Mark mark) => mark.Clamp ? "wiring.draw.unclamp" : "wiring.draw.clamp";

    private bool MayDraw(Wire wire) => PartOf(wire.A)?.Body is not null && PartOf(wire.B)?.Body is not null;

    private string? ToCut(Wire wire) => PathOf(wire)?.LengthToCut is { } length ? FitCard.With(texts.Get("wiring.mm"), WindowTexts.Number(Math.Round(length, 1).ToString(System.Globalization.CultureInfo.InvariantCulture))) : null;

    private IEnumerable<Row> PathRows(Wire wire, Action<NumericPad, Action<double[]>> local, ICollection<WindowAction> actions)
    {
        var path = PathOf(wire);
        yield return new(null, texts.Get(Moving ? "wiring.draw.place" : path is not null || wire.Ends is not null ? "wiring.draw.tap" : Shown.Running ? "repeat.calculating" : "wiring.draw.no-plug"), Whole: true);
        if (path is { State: "no-room" })
            yield return new(null, texts.Get("wiring.draw.no-room"), Word: Verdict.NotVerified, Whole: true);
        if (Mark() is { } mark)
        {
            yield return new(MovePointItem, texts.Get("wiring.draw.move"), Marked: true, Run: () => Moving = true);
            yield return new(ClampPointItem, texts.Get(ClampKey(mark)), Marked: true, Run: () => actions.Add(new WirePointAction(mark.Index, Remove: false)));
            yield return new(DeletePointItem, texts.Get("wiring.draw.delete"), Marked: true, Run: () => actions.Add(new WirePointAction(mark.Index, Remove: true)));
        }

        if (ToCut(wire) is { } cut)
            yield return new(null, texts.Get("wiring.draw.cut"), Right: cut);
        // The page of the wire has the other reasons, and this page answers about the way only.
        if (path is null)
            yield break;
        foreach (var row in TravelRows(wire, path, local))
            yield return row;
            yield return new(RemovePathItem, texts.Get("wiring.draw.remove"), Run: () =>
            {
                (Point, Moving) = (null, false);
                actions.Add(new WirePathAction(wire.Id, string.Empty));
            });
    }

    // A round mark is a point, and a square one is a point that a clip holds.
    private void PathMarks(ImDrawListPtr list)
    {
        foreach (var mark in Points)
        {
            var ink = mark.Fault ? Theme.Refused : mark.Index == Point ? Theme.Accent : 0xFFFFFFFF;
            var half = new Vector2(8f);
            if (mark.Clamp)
            {
                list.AddRectFilled(mark.At - half, mark.At + half, ink, 2f);
                list.AddRect(mark.At - half, mark.At + half, 0xFF202020, 2f, ImDrawFlags.None, 2f);
            }
            else
            {
                list.AddCircleFilled(mark.At, 8f, ink);
                list.AddCircle(mark.At, 8f, 0xFF202020, 0, 2f);
            }
        }
    }

    // Row S6.4 (TASK-1694, EL-20): a wire that goes through a joint. The words come from CheckWireMotionQuery (S6.3), and this page only shows them and plays the travel.
    public const string FaultItem = "Wiring travel fault", FreeLengthItem = "Wiring travel length", TravelItem = "Wiring travel play", RestItem = "Wiring travel rest";

    private const double OneWay = 4;

    private double _travelled;

    // The place of the travel that the scene shows: the section that starts at the point First of the path, and the angle of its joint. Null: each part is at its place in the project.
    public sealed record Pose(Guid Path, int First, double Angle, bool Runs);

    public Pose? Travel { get; private set; }

    // The length that the person typed for a path. The project does not keep it. Each change gives a new object, and the check starts again.
    public IReadOnlyDictionary<Guid, double> FreeLengths { get; private set; } = new Dictionary<Guid, double>();

    // The lower stop of a joint and its travel, in degrees, or null when the joint has no known travel.
    public Func<Guid, (double Lower, double Sweep)?> TravelOf { get; set; } = _ => null;

    // The part of the wire that is refused at the angle of the scene, in pixels.
    public IReadOnlyList<(Vector2 A, Vector2 B)> FaultLine { get; set; } = [];

    public IReadOnlyList<WireMotionSection> SectionsOf(Guid path) => Shown.Motions.GetValueOrDefault(path)?.Sections ?? [];

    // The machine goes back to its place.
    public void Rest() => (Travel, _travelled, FaultLine) = (null, 0, []);

    private IEnumerable<Row> TravelRows(Wire wire, WirePathInfo path, Action<NumericPad, Action<double[]>> local)
    {
        var sections = SectionsOf(path.WirePathId);
        foreach (var (reason, i) in wire.Reasons.Where(reason => reason.OnPath).Select((reason, i) => (reason, i)))
        {
            Action? show = reason.At is { } at && sections.Any(section => section.FirstPoint == at.First) ? () => Travel = new(path.WirePathId, at.First, at.Angle, false) : null;
            yield return new(show is null ? null : $"{FaultItem} {i}", reason.Text, Word: reason.Word, Whole: true, Run: show);
        }

        if (sections.Count == 0)
            yield break;
        // The check takes one length, so a wire with two sections that move keeps its drawn lengths.
        if (sections is [{ FreeLength: { } free }])
        {
            yield return new(FreeLengthItem, texts.Get("wiring.motion.length"), FreeLengths.ContainsKey(path.WirePathId) ? null : texts.Get("wiring.motion.drawn"), FitCard.With(texts.Get("wiring.mm"), Said(free)),
                Run: () => local(new NumericPad(texts.Get("wiring.motion.length"), "mm", new PadField(texts.Get("wiring.motion.length"), string.Empty)), values =>
                {
                    if (values[0] > 0)
                        FreeLengths = new Dictionary<Guid, double>(FreeLengths) { [path.WirePathId] = values[0] };
                }));
        }

        foreach (var section in sections)
        {
            if (section.JointId is not { } joint || TravelOf(joint) is not { } way)
                continue;
            var here = Travel is { } pose && pose.Path == path.WirePathId && pose.First == section.FirstPoint ? Travel : null;
            if (here is { Runs: true })
            {
                _travelled = (_travelled + ImGui.GetIO().DeltaTime) % (2 * OneWay);
                Travel = here with { Angle = way.Lower + (way.Sweep * (1 - Math.Abs(1 - (_travelled / OneWay)))) };
            }

            yield return new($"{TravelItem} {section.FirstPoint}", texts.Get(here is { Runs: true } ? "wiring.motion.stop" : "wiring.motion.play"), Marked: true,
                Right: here is null ? null : FitCard.With(texts.Get("wiring.motion.angle"), Said(Travel!.Angle)), Run: () =>
                {
                    _travelled = here is null ? 0 : (here.Angle - way.Lower) / way.Sweep * OneWay;
                    Travel = here is { Runs: true } ? here with { Runs = false } : new(path.WirePathId, section.FirstPoint, here?.Angle ?? way.Lower, true);
                });
            if (here is not null)
                yield return new(RestItem, texts.Get("wiring.motion.rest"), Run: Rest);
        }

        yield return new(null, texts.Get("wiring.motion.life"), Whole: true);
    }

    private static string Said(double value) => WindowTexts.Number(Math.Round(value, 1).ToString(CultureInfo.InvariantCulture));
}
