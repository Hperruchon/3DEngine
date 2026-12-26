using System.Numerics;
using System.Text.Json.Nodes;
using Client.Core.Numeric;
using ImGuiNET;

namespace Client.App.Ui;

// Row S3.8 (TASK-1687, screens.md 2.2, C20 and C21): the column « Programmer » of the space « Animer »: the one list of the orders, the field for a new line, and the page with
// all the orders as one text. A line that is not understood stays in the field with its reason. The tool sends a change, and it decides nothing.
internal sealed class OrdersTool(WindowTexts texts)
{
    public const string FieldItem = "Order field", AddItem = "Order add", CloseItem = "Order close", BackItem = "Order back", UpItem = "Order up", DownItem = "Order down", EditItem = "Order edit",
        RemoveItem = "Order remove", WaitItem = "Order wait", ReturnItem = "Order return", TextItem = "Order text", PageItem = "Order page", DoneItem = "Order done", NextItem = "Order motion";

    // The room that the column takes from the left of the scene of a PC.
    public const float Room = 344f;

    private const float Width = 330f, Indent = 14f;

    public SessionMotion.Shown? Motion { get; private set; }

    // The text of the field, and the whole text of the page. Turn gives the field a new name in ImGui, because a field that has the focus keeps its own copy of its text.
    private string _text = string.Empty, _written = string.Empty;
    private int _turn;

    // The orders that the person saw when the text of the page, or the change of a line, started.
    private string? _seen;

    // The change that waits for its answer, with the text that asked for it.
    private string? _sent;
    private int? _selected, _held, _edit;

    // The row that the list scrolls to: the one of a press, or the one of the last change when the list has it.
    private int? _reach, _changed;
    private bool _page, _focus, _next, _up;
    private IReadOnlyList<OrderFault> _faults = [];

    public bool Open { get; private set; }

    // The four folded lines under the list.
    public ProgramLines Program { get; } = new(texts);

    private Action<NumericPad, Func<double[], WindowAction>> _ask = (_, _) => { };

    public Vector4? Box { get; private set; }

    // The top of the highest sheet of an upright phone, or null. The scene keeps its place above it.
    public float? Ceiling { get; private set; }

    // True while a field of the tool has the focus.
    public bool Writes { get; private set; }

    // True while the field waits for the keys.
    public bool Asked => Open && _focus;

    public static string RowItem(int row) => $"Order row {row}";

    public static string ChoiceItem(int choice) => $"Order choice {choice}";

    public bool Covers(double x, double y) => Box is { } box && Theme.Within(box, x, y);

    public void Hide() => (Box, Writes) = (null, false);

    public void Toggle() => (Open, Box) = (!Open, null);

    // The tool opens at its field. The page keeps its own field.
    public void Ask() => (Open, _focus) = (true, true);

    public void Close() => (Open, Box, Ceiling, Writes, _up, _focus) = (false, null, null, false, false, false);

    // Back leaves the text of the page, then it closes the tool. X keeps the text.
    public void Back()
    {
        if (!_page)
            Close();
        (_page, _faults) = (false, []);
    }

    // True one time after a press on the name of the motion.
    public bool TakeNext()
    {
        var next = _next;
        _next = false;
        return next;
    }

    public void Show(SessionMotion.Shown? shown)
    {
        if (shown?.Orders != Motion?.Orders || shown?.Id != Motion?.Id)
            (_selected, _held, _reach, _changed) = (_held, null, _changed, null);
        Motion = shown;
    }

    // What came of the change: the reason that it was refused, or the row that the change made.
    public void Answer(string? refusal, int? row)
    {
        var (sent, edit) = (_sent, _edit);
        _sent = null;
        if (refusal is not null)
        {
            (_faults, _edit) = ([new(0, refusal, [])], null);
            return;
        }

        _held = _selected is null && edit is null ? null : row;
        _changed = row;
        _faults = [];
        if (_page)
            _page = false;
        else if (sent == _text && sent.Length > 0)
        {
            _edit = null;
            Write(string.Empty, true);
        }
    }

    // Head is the height of the top bar of a phone, and Under is the room of the bars at the bottom.
    public void Draw(BarsState bars, float head, float under, Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        _ask = ask;
        var (display, safe, small) = (bars.Display, bars.Safe, Theme.Small(bars.Display));
        // A press that opened the tool is no press on its lines.
        var fresh = Box is null;
        var least = small ? Theme.Finger : Theme.Pointer;
        var top = safe.Y + (small ? Theme.Low(display) ? 58f : 64f : 72f);
        var room = display.Y - safe.W - under - top - 8f;
        var width = small ? MathF.Min(display.X - safe.X - safe.Z, 560f) : Width;
        Ceiling = small && !Theme.Low(display) ? safe.Y + head + MathF.Max(180f, display.Y * 0.25f) : null;
        if (Ceiling is { } ceiling)
            room = MathF.Min(room, display.Y - safe.W - under - ceiling);
        // The keys of a phone cover the lower part, so the sheet is at the top while the person writes. It keeps its place under a finger, and in the frame of the release.
        _up = small && (ImGui.IsMouseDown(ImGuiMouseButton.Left) || ImGui.IsMouseReleased(ImGuiMouseButton.Left) ? _up : Writes || _focus || (_up && _sent is not null));
        if (_up)
            room = MathF.Min(room, display.Y * 0.5f);
        ImGui.PushFont(Theme.BarFont);
        var inside = width - 20f;
        var foot = Foot(inside, least);
        var body = _page ? room : least + 12f + foot + Rows(null, inside - Theme.ScrollBar, least, items, false, actions) + 4f;
        var size = new Vector2(width, MathF.Min(body, room));
        var at = small ? new Vector2(MathF.Round((display.X - width) / 2f), _up ? safe.Y + 4f : display.Y - safe.W - under - size.Y) : new Vector2(safe.X + 14f, top);
        Box = Theme.BeginBar($"###Orders{small}", at, size, 14f, Theme.Bar | 0xFF000000, front: small && fresh);
        var list = ImGui.GetWindowDrawList();
        var start = 14f;
        if (_page)
        {
            if (Theme.Round(BackItem, "back", texts.Get("wiring.back"), at + new Vector2(6f, 6f), least, false, items) && !fresh)
                Back();
            start = least + 14f;
        }

        list.AddText(at + new Vector2(start, 6f + ((least - ImGui.GetTextLineHeight()) / 2f)), Theme.BarText, Theme.Fit(texts.Get(_page ? "orders.as-text" : "orders.title"), width - start - least - 14f));
        var closed = Theme.Round(CloseItem, "close", texts.Get("space.close"), at + new Vector2(width - least - 6f, 6f), least, false, items) && !fresh;
        var (place, middle) = (at + new Vector2(10f, least + 12f), new Vector2(inside, size.Y - least - 12f - foot));
        Writes = false;
        if (_page)
        {
            Input(() => ImGui.InputTextMultiline($"##orders{_turn}", ref _written, 65536u, middle), PageItem, place, middle, items);
        }
        else
        {
            ImGui.SetCursorScreenPos(place);
            ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, Theme.ScrollBar);
            ImGui.BeginChild("Orders", middle);
            var free = !Theme.Scroll() && !fresh;
            var high = Rows(ImGui.GetWindowPos() - new Vector2(0f, ImGui.GetScrollY()), inside - Theme.ScrollBar, least, items, free, actions);
            ImGui.SetCursorPos(new Vector2(0f, high));
            ImGui.Dummy(Vector2.One);
            ImGui.EndChild();
            ImGui.PopStyleVar();
        }

        DrawFoot(at + new Vector2(10f, size.Y - foot), inside, least, small, !fresh, actions, items);
        ImGui.PopFont();
        ImGui.End();
        if (closed)
            Close();
    }

    // The lines of the list from a place, or only their height when the place is null.
    private float Rows(Vector2? origin, float width, float least, IDictionary<string, Vector4> items, bool free, ICollection<WindowAction> actions)
    {
        var y = 0f;
        var draws = origin is not null;
        var at = origin ?? default;
        var rows = Motion?.Rows ?? [];
        if (Motion is { Count: > 1 } shown && Icon(NextItem, "rows", shown.Name))
            _next = true;
        if (rows.Count == 0)
            Note(texts.Get("orders.none"), Theme.BarQuiet, 8f);
        else if (Motion!.Course.Watching)
            Note(texts.Get("orders.watching"), Theme.BarQuiet, 8f);
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var left = 8f + (Indent * row.Depth);
            var high = MathF.Max(least, ImGui.CalcTextSize(row.Text, width - left - 8f).Y + 14f);
            var on = _selected == index;
            if (draws)
            {
                var pressed = Press(RowItem(index), new Vector2(0f, y), new Vector2(width, high));
                var list = ImGui.GetWindowDrawList();
                if (on)
                    list.AddRectFilled(at + new Vector2(0f, y + 5f), at + new Vector2(3f, y + high - 5f), Theme.Accent, 2f);
                list.AddText(ImGui.GetFont(), ImGui.GetFontSize(), at + new Vector2(left, y + ((high - ImGui.CalcTextSize(row.Text, width - left - 8f).Y) / 2f)), on ? Theme.Accent : Theme.BarText, row.Text, width - left - 8f);
                if (pressed)
                    (_selected, _reach, on) = (on ? null : index, index, !on);
            }

            var from = y;
            y += high;
            if (Motion!.Course.Refused.TryGetValue(index, out var reason))
                Note(reason, Theme.BarRed, left);
            if (!on)
            {
                Reach(index, from);
                continue;
            }

            if (draws)
            {
                // A block changes in the text of all the orders. Each other line changes in the field.
                var block = row.List[row.At] is JsonArray { Count: > 1 } || (row.List[row.At] is JsonArray one ? one[0] : row.List[row.At]) is JsonObject order && (order["lines"] ?? order["orders"]) is not null;
                (string Item, string Icon, string Name, Action Run)[] buttons =
                [
                    (UpItem, "up", texts.Get("orders.up"), () => Send(new MoveOrder(index, true), actions)),
                    (DownItem, "down", texts.Get("orders.down"), () => Send(new MoveOrder(index, false), actions)),
                    .. block ? Array.Empty<(string, string, string, Action)>() : [(EditItem, "draw", texts.Get("orders.edit"), () => Edit(index, row.Text))],
                    (RemoveItem, "remove", texts.Get("orders.remove"), () => Send(new RemoveOrder(index), actions)),
                ];
                for (var button = 0; button < buttons.Length; button++)
                {
                    var spot = new Vector2(left + (button * (least + 6f)), y);
                    if (Visible(spot.Y, least) && Theme.Round(buttons[button].Item, buttons[button].Icon, buttons[button].Name, at + spot, least, false, items) && free)
                        buttons[button].Run();
                }
            }

            y += least;
            Reach(index, from);
        }

        if (Motion is { Joints.Count: > 0 } known)
        {
            if (rows.Count > 0 && Icon(WaitItem, "pause", texts.Get("orders.add-wait")))
                Write(WindowTexts.Say("orders.wait", OrderWords.Amount("1", "s")), true);
            if (known.Return is { } back && Icon(ReturnItem, "undo", texts.Get("orders.add-return")))
                Write(back, true);
            if (Icon(TextItem, "draw", texts.Get("orders.write-all")))
                (_page, _written, _seen, _faults, _turn, _edit) = (true, OrderWords.Text(rows), known.Orders, [], _turn + 1, null);
        }

        y += 6f;
        foreach (var line in Program.Lines(Motion, _ask, actions).ToList())
            Folded(line);
        return y;

        void Folded(ProgramLines.Line line)
        {
            var left = 8f + (Indent * line.Depth);
            var end = width - 8f - ImGui.CalcTextSize(line.Beside).X;
            var room = MathF.Max(80f, end - left - 8f);
            var high = MathF.Max(line.Item is null ? 0f : least, ImGui.CalcTextSize(line.Says, room).Y + 10f);
            if (draws)
            {
                var pressed = line.Item is { } item && Press(item, new Vector2(0f, y), new Vector2(width, high));
                var list = ImGui.GetWindowDrawList();
                if (line.Depth == 0)
                    list.AddLine(at + new Vector2(8f, y), at + new Vector2(width - 8f, y), Theme.BarQuiet & 0x40FFFFFF);
                var middle = y + (high / 2f);
                list.AddText(ImGui.GetFont(), ImGui.GetFontSize(), at + new Vector2(left, middle - (ImGui.CalcTextSize(line.Says, room).Y / 2f)), line.Quiet ? Theme.BarQuiet : Theme.BarText, line.Says, room);
                list.AddText(at + new Vector2(end, middle - (ImGui.GetFontSize() / 2f)), Theme.BarQuiet, line.Beside);
                if (pressed)
                    line.Run?.Invoke();
            }

            y += high;
        }

        bool Icon(string item, string icon, string name)
        {
            var spot = y;
            y += least;
            return draws && Visible(spot, least) && Theme.Line(item, icon, name, at + new Vector2(0f, spot), new Vector2(width, least), Theme.BarText, false, items) && free;
        }

        void Note(string text, uint colour, float left)
        {
            if (draws)
                ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), ImGui.GetFontSize(), at + new Vector2(left, y + 3f), colour, text, width - left - 8f);
            y += ImGui.CalcTextSize(text, width - left - 8f).Y + 10f;
        }

        bool Press(string item, Vector2 spot, Vector2 size) => Visible(spot.Y, size.Y) && Theme.Press(item, at + spot, size, items) && free;

        void Reach(int row, float from)
        {
            if (!draws || _reach != row)
                return;
            _reach = null;
            var (scroll, room) = (ImGui.GetScrollY(), ImGui.GetWindowHeight());
            if (from < scroll || y > scroll + room)
                ImGui.SetScrollY(MathF.Max(0f, MathF.Min(from, y - room)));
        }

        // A row out of sight is no place for a finger.
        bool Visible(float spot, float high) => at.Y + spot + (high / 2f) - ImGui.GetWindowPos().Y is var from && from > 0f && from < ImGui.GetWindowHeight();
    }

    private float Foot(float width, float least)
        => least + 20f + Shown().Sum(line => ImGui.CalcTextSize(line.Text, width).Y + 6f + (line.Choices.Count * least));

    // The reasons that the foot shows. The page says the line of each one, and a phone has room for two.
    private List<OrderFault> Shown() => !_page || _faults is [{ Line: 0, Choices.Count: 0 }] ? [.. _faults.Take(1)]
        : [.. _faults.Take(2).Select(fault => fault with { Text = WindowTexts.Say("orders.line", fault.Line + 1, fault.Text) })];

    private void DrawFoot(Vector2 at, float width, float least, bool small, bool free, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var list = ImGui.GetWindowDrawList();
        var (y, index) = (8f, 0);
        foreach (var fault in Shown())
        {
            list.AddText(ImGui.GetFont(), ImGui.GetFontSize(), at + new Vector2(0f, y), Theme.BarRed, fault.Text, width);
            y += ImGui.CalcTextSize(fault.Text, width).Y + 6f;
            foreach (var choice in fault.Choices)
            {
                if (Theme.Line(ChoiceItem(index++), "plus", choice.Name, at + new Vector2(0f, y), new Vector2(width, least), Theme.BarText, false, items) && free)
                    Choose(fault, choice, actions);
                y += least;
            }
        }

        at.Y += y;
        if (_page)
        {
            if (Main(DoneItem, texts.Get("orders.done"), at, new Vector2(width, least), items) && free)
                Done(actions);
            return;
        }

        var size = new Vector2(width - least - 6f, least);
        var hint = Motion?.Joints is [var joint, ..] ? WindowTexts.Say("orders.hint", OrderWords.Go(joint, joint.Turns ? 90 : 40)) : texts.Get("orders.no-part");
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(12f, (least - ImGui.GetFontSize()) / 2f));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 9f);
        var enter = Input(() => ImGui.InputTextWithHint($"##order{_turn}", hint, ref _text, 512u, ImGuiInputTextFlags.EnterReturnsTrue), FieldItem, at, size, items);
        ImGui.PopStyleVar(2);
        if ((Theme.Round(AddItem, _edit is null ? "plus" : "check", texts.Get(_edit is null ? "orders.add" : "orders.change"), at + new Vector2(size.X + 6f, 0f), least, true, items) && free) || enter)
            Add(actions);
    }

    private static bool Main(string item, string name, Vector2 at, Vector2 size, IDictionary<string, Vector4> items)
    {
        var pressed = Theme.Press(item, at, size, items);
        var list = ImGui.GetWindowDrawList();
        list.AddRectFilled(at, at + size, Theme.Accent, 9f);
        var label = Theme.Fit(name, size.X - 16f);
        list.AddText(at + ((size - ImGui.CalcTextSize(label)) / 2f), Theme.OnAccent, label);
        return pressed;
    }

    private bool Input(Func<bool> draw, string item, Vector2 at, Vector2 size, IDictionary<string, Vector4> items)
    {
        if (_focus)
            ImGui.SetKeyboardFocusHere();
        ImGui.SetCursorScreenPos(at);
        ImGui.SetNextItemWidth(size.X);
        var used = draw();
        Writes = ImGui.IsItemActive();
        _focus &= !Writes;
        items[item] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        return used;
    }

    private void Write(string text, bool focus) => (_text, _turn, _focus, _faults) = (text, _turn + 1, focus, []);

    private void Edit(int row, string text)
    {
        Write(text, true);
        (_edit, _seen) = (row, Motion!.Orders);
    }

    // The line of the field goes in the list, after the selected line or at the end. The focus stays in the field.
    private void Add(ICollection<WindowAction> actions)
    {
        _focus = true;
        if (Motion is not { } shown || string.IsNullOrWhiteSpace(_text))
            return;
        var read = OrderWords.Read(_text, shown.Joints, shown.Parts);
        _faults = read.Faults;
        if (_faults.Count > 0)
            return;
        _sent = _text;
        actions.Add(_edit is { } row ? new ChangeOrdersAction(_seen!, new ReplaceOrder(row, read.Orders)) : new ChangeOrdersAction(shown.Orders, new AddOrders(read.Orders, _selected)));
    }

    // The answer to « Laquelle ? » writes the name in the line.
    private void Choose(OrderFault fault, OrderChoice choice, ICollection<WindowAction> actions)
    {
        if (!_page)
        {
            Write(choice.Line, true);
            Add(actions);
            return;
        }

        var lines = _written.Split('\n');
        var old = lines[fault.Line];
        lines[fault.Line] = old[..^old.TrimStart().Length] + choice.Line;
        (_written, _turn) = (string.Join('\n', lines), _turn + 1);
        _faults = OrderWords.Read(_written, Motion!.Joints, Motion.Parts).Faults;
    }

    private void Done(ICollection<WindowAction> actions)
    {
        if (Motion is not { } shown)
            return;
        var read = OrderWords.Read(_written, shown.Joints, shown.Parts);
        _faults = read.Faults;
        if (_faults.Count > 0)
            return;
        if (_seen != shown.Orders)
        {
            // Another change came while the person wrote. A second press keeps the text of the person.
            (_seen, _faults) = (shown.Orders, [new(0, texts.Get("orders.text-old"), [])]);
            return;
        }

        _sent = string.Empty;
        actions.Add(new ChangeOrdersAction(shown.Orders, new AllOrders(read.Orders)));
    }

    private void Send(OrderChange change, ICollection<WindowAction> actions) => actions.Add(new ChangeOrdersAction(Motion!.Orders, change));
}
