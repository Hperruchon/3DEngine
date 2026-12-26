using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.9 (TASK-0676, screens.md 2.4): « Écris ce que tu veux ». A PC has the field at the upper right. An upright
// phone has it over the bar of the tools, and at the top while the person writes, because the keys of the phone cover the bottom.
internal sealed class CommandField(WindowTexts texts)
{
    public const string Item = "Command", KeyItem = "Command:key", OrderName = "Order", LessItem = "Command less", MoreItem = "Command more", UndoItem = "Command undo", CloseItem = "Command close";
    public const int ListLength = 8;

    // The room of the field of a phone over the bar of the tools.
    public const float SmallRoom = 56f;

    // The left room of the text, which holds the search mark, and the part of a phone that its keys leave free.
    private const float TextLeft = 34f, OverKeys = 0.45f;

    // The least height of a row on a PC, and the rows of the choices that a phone shows at one time.
    private const float LeastRow = 44f, OptionsSmall = 3.5f;

    private string _text = string.Empty;
    private int _index;
    private bool _focus, _up;
    private Vector4? _box;

    public string Text => _text;

    // For a test: the text of the empty field.
    public string? HintShown { get; private set; }

    public bool Asked => _focus;

    // True while the person writes in the field. A phone shows its keys then.
    public bool Writes { get; private set; }

    // What an order gave, or null.
    public FieldAnswer? Answer { get; set; }

    // The room that the field takes over the bars of a phone, for the next frame.
    public float Room { get; private set; }

    // The box of the field of a PC, which is beside the things of the scene.
    public Vector4? Panel { get; private set; }

    // Row B2.8: macOS shows "Cmd K", because its Command key gives the modifier of the shortcuts.
    public string KeyTextFor(bool macOS) => texts.Get(macOS ? "field.keys-mac" : "field.keys");

    // The text of the name of a value of the scene, in the language file.
    public static string ValueKey(string name) => name switch
    {
        "Width" => "value.width",
        "Depth" => "value.depth",
        "Height" => "value.height",
        "Length" or "Distance" => "value.length",
        "Radius" => "value.radius",
        "Not fixed" => "value.not-fixed",
        _ => "value.value",
    };

    public static string ListItem(string name) => $"Command:{name}";

    public static string OptionItem(int index) => $"Command option {index}";

    // 30 percent of the display, between 200 and 400 pixels.
    public static float WidthOf(Vector2 display) => Math.Min(400f, Math.Max(display.X * 0.3f, 200f));

    public static bool OnPhone(Vector2 display) => Theme.Small(display) && !Theme.Low(display) && display.X < display.Y;

    public void Ask() => _focus = true;

    public void Clear() => (_text, _index) = (string.Empty, 0);

    // Finding V157: a field that does not show takes no request of the focus.
    public void Hide()
    {
        (_focus, _up, _box, Panel, Writes, Room, Answer) = (false, false, null, null, false, 0f, null);
    }

    public bool Covers(double x, double y) => _box is { } box && Theme.Within(box, x, y);

    // The commands whose name holds the text, in the language of the person or in the first language of the window. A name that starts
    // with the text comes first.
    public static IReadOnlyList<FieldCommand> Matches(IReadOnlyList<FieldCommand> commands, string text)
    {
        var query = ClearOrder.Plain(text);
        if (query.Length == 0)
            return [];
        return [.. commands
            .Select((command, order) => (command, order, rank: Math.Min(Rank(command.Name, query), Rank(command.Key, query))))
            .Where(match => match.rank < 2)
            .OrderBy(match => match.rank)
            .ThenBy(match => match.order)
            .Select(match => match.command)
            .Take(ListLength)];
    }

    // True when the field gives the keys back to the scene.
    public bool Draw(FieldState state, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var small = OnPhone(state.Display);
        var up = small && _up;
        ImGui.PushFont(small ? Theme.BarFont : ImGui.GetFont());
        var line = small ? Theme.Finger : ImGui.GetFrameHeight();
        var least = small ? Theme.Finger : LeastRow;
        var right = state.Display.X - state.Inset.Z - (small ? 8f : 16f);
        var width = small ? right - state.Inset.X - 8f : Math.Min(WidthOf(state.Display), Math.Max(right - 16f - state.Inset.X, 0f));
        var matches = Answer is null && state.Reason is null ? Listed(state, actions) : [];
        if (small)
            matches = [.. matches.Take(Math.Max(1, (int)(((state.Display.Y * OverKeys) - state.Inset.Y - 4f - line) / least)))];
        var said = Answer is { } answer ? Lines(answer.Text, width - 28f) : [];
        var row = Buttons();
        var buttons = Flow(row, width - 16f);
        var options = Math.Min(Answer?.Options.Count ?? 0, small ? OptionsSmall : ListLength) * least;
        var lineHeight = ImGui.GetTextLineHeight() + 4f;
        var told = Answer is null ? 0f : 12f + (said.Count * lineHeight) + options + ((buttons[^1].Row + 1) * least) + 6f;
        var height = line + told + (matches.Count * least);

        Room = small ? SmallRoom + (up ? 0f : told) : 0f;
        var top = small && !up ? state.Display.Y - state.Inset.W + 4f : state.Inset.Y + (small ? 4f : 16f);
        // The room of this frame is the one that the last frame asked for.
        if (small && !up)
            top = Math.Min(top, state.Display.Y - state.Safe - 4f - height);
        var at = new Vector2(right - width, top);
        var tall = height > line + 0.5f;
        var box = Theme.BeginBar("##Command", at, new Vector2(width, height), small || tall ? 14f : line / 2f, small || tall ? Theme.Bar | 0xFF000000 : Theme.Bar);
        (_box, Panel) = (box, small ? null : box);

        var field = new Vector2(at.X, small && !up ? at.Y + told : at.Y);
        if (_focus)
            ImGui.SetKeyboardFocusHere();
        ImGui.SetCursorScreenPos(field);
        ImGui.SetNextItemWidth(width);
        var style = ImGui.GetStyle();
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, line / 2f);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(TextLeft, small ? (line - ImGui.GetFontSize()) / 2f : style.FramePadding.Y));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
        var room = width - (2f * TextLeft);
        HintShown = state.Reason is { } reason ? ImGui.CalcTextSize(reason.Hint).X <= room ? reason.Hint : reason.Short : Theme.Fit(texts.Get("field.hint"), room + TextLeft - 12f);
        var before = _text;
        var enter = ImGui.InputTextWithHint("##CommandText", HintShown, ref _text, state.Reason is { } long_ ? (uint)long_.Bytes : 128u, ImGuiInputTextFlags.EnterReturnsTrue);
        ImGui.PopStyleVar(3);
        var active = ImGui.IsItemActive();
        _focus &= !active;
        Writes = active;
        var left = ImGui.IsItemDeactivated();
        items[Item] = new Vector4(field.X, field.Y, field.X + width, field.Y + line);
        Marks(field, new Vector2(width, line), ImGui.IsItemHovered() || active, small || state.Reason is not null ? null : HintShown, items);
        if (active && before != _text)
            Answer = null;

        if (active && ImGui.IsKeyPressed(ImGuiKey.DownArrow))
            _index++;
        if (active && ImGui.IsKeyPressed(ImGuiKey.UpArrow))
            _index--;
        _index = matches.Count == 0 ? 0 : Math.Clamp(_index, 0, matches.Count - 1);
        var chosen = enter && matches.Count > 0 ? matches[_index] : null;
        for (var index = 0; index < matches.Count; index++)
        {
            if (Row(ListItem(matches[index].Key), index, matches[index].Name, new Vector2(at.X, field.Y + line + (index * least)), new Vector2(width, least), index == _index, items))
                chosen = matches[index];
        }

        if (Answer is { } shown)
            Tell(shown, new Vector2(at.X, small && !up ? at.Y : field.Y + line), width, said, lineHeight, options, least, buttons, actions, items);
        // A press beside the list of a phone closes it: a phone has no Escape in its keys.
        var beside = up && !active && !left && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !Theme.Within(box, ImGui.GetMousePos().X, ImGui.GetMousePos().Y);
        ImGui.End();
        ImGui.PopFont();

        var drop = false;
        if (chosen is not null)
        {
            Answer = null;
            Clear();
            chosen.Run();
            drop = true;
        }
        else if (((active || left) && ImGui.IsKeyPressed(ImGuiKey.Escape)) || beside)
        {
            Answer = null;
            Clear();
            drop = true;
        }
        else if (enter && state.Reason is null && Answer is null && ClearOrder.Plain(_text).Length > 0)
        {
            // Nothing here reads the text, and no assistant reads it (screens.md 2.4).
            Answer = new FieldAnswer(texts.Get("field.no-assistant"), []);
        }

        _up = small && Answer is null && (active || _focus || _text.Length > 0);
        return drop;
    }

    private static int Rank(string name, string query)
        => ClearOrder.Plain(name).IndexOf(query, StringComparison.Ordinal) switch { 0 => 0, > 0 => 1, _ => 2 };

    // The order that the text gives, then the values of a number, then the commands.
    private List<FieldCommand> Listed(FieldState state, ICollection<WindowAction> actions)
    {
        if (_text.Trim().Length == 0)
            return [];
        var text = _text.Trim();
        var list = new List<FieldCommand>();
        if (state.Reads(text))
            list.Add(new FieldCommand(OrderName, WindowTexts.Say("field.do", text), () => actions.Add(new OrderAction(text))));
        list.AddRange(state.Values(text));
        list.AddRange(Matches(state.Commands, text));
        return [.. list.Take(ListLength)];
    }

    // The things that a person can press in the answer.
    private List<(string Item, string Name, WindowAction? Action)> Buttons()
    {
        if (Answer is not { } answer)
            return [(CloseItem, "", null)];
        return answer.Again
            ? [(LessItem, texts.Get("field.less"), new OrderAgainAction(0.5)), (MoreItem, texts.Get("field.more"), new OrderAgainAction(1.5)), (UndoItem, texts.Get("bar.undo"), new UndoAction())]
            : [(CloseItem, texts.Get("space.close"), null)];
    }

    private static List<(string Item, string Name, WindowAction? Action, int Row, float Left, float Wide)> Flow(List<(string Item, string Name, WindowAction? Action)> buttons, float room)
    {
        var (row, left) = (0, 0f);
        var placed = new List<(string, string, WindowAction?, int, float, float)>();
        foreach (var (item, name, action) in buttons)
        {
            var wide = Math.Max(ImGui.CalcTextSize(name).X + 20f, Theme.Finger);
            if (left > 0f && left + wide > room)
                (row, left) = (row + 1, 0f);
            placed.Add((item, name, action, row, left, wide));
            left += wide;
        }

        return placed;
    }

    private void Tell(FieldAnswer answer, Vector2 at, float width, List<string> said, float lineHeight, float options, float least, List<(string Item, string Name, WindowAction? Action, int Row, float Left, float Wide)> buttons, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var y = at.Y + 10f;
        foreach (var words in said)
        {
            ImGui.GetWindowDrawList().AddText(new Vector2(at.X + 14f, y), Theme.BarText, words);
            y += lineHeight;
        }

        y += 2f;
        if (answer.Options.Count > 0)
        {
            ImGui.SetCursorScreenPos(new Vector2(at.X, y));
            ImGui.BeginChild("options", new Vector2(width, options));
            var moved = Theme.Scroll();
            var first = ImGui.GetWindowPos().Y - ImGui.GetScrollY();
            for (var index = 0; index < answer.Options.Count; index++)
            {
                if (Row(OptionItem(index), 100 + index, answer.Options[index], new Vector2(at.X, first + (index * least)), new Vector2(width, least), false, items) && !moved)
                {
                    actions.Add(new OrderChoiceAction(index));
                    Answer = null;
                }
            }

            ImGui.EndChild();
            y += options;
        }

        foreach (var button in buttons)
        {
            var place = new Vector2(at.X + 8f + button.Left, y + (button.Row * least));
            var pressed = Theme.Press(button.Item, place, new Vector2(button.Wide, least), items);
            ImGui.GetWindowDrawList().AddText(place + new Vector2(10f, (least - ImGui.GetTextLineHeight()) / 2f), Theme.Accent, button.Name);
            if (!pressed)
                continue;
            if (button.Action is { } action)
                actions.Add(action);
            Answer = null;
        }
    }

    private static bool Row(string item, int id, string name, Vector2 at, Vector2 size, bool on, IDictionary<string, Vector4> items)
    {
        ImGui.PushID(id);
        var pressed = Theme.Press(item, at, size, items);
        ImGui.PopID();
        if (on)
            ImGui.GetWindowDrawList().AddRectFilled(at, at + size, Theme.BarRaised, 9f);
        ImGui.GetWindowDrawList().AddText(at + new Vector2(14f, (size.Y - ImGui.GetTextLineHeight()) / 2f), Theme.BarText, Theme.Fit(name, size.X - 28f));
        return pressed;
    }

    private static List<string> Lines(string text, float room)
    {
        var lines = new List<string>();
        foreach (var word in text.Split(' '))
        {
            if (lines.Count > 0 && ImGui.CalcTextSize($"{lines[^1]} {word}").X <= room)
                lines[^1] += $" {word}";
            else
                lines.Add(Theme.Fit(word, room));
        }

        return lines;
    }

    // The outline, the search mark at the left, and the keys at the right of an empty field that has room for them.
    private void Marks(Vector2 at, Vector2 size, bool lit, string? hint, IDictionary<string, Vector4> items)
    {
        var list = ImGui.GetWindowDrawList();
        var middle = at.Y + (size.Y / 2f);
        list.AddRect(at + Vector2.One, at + size - Vector2.One, lit ? Theme.Accent : ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Border]), (size.Y / 2f) - 1f, ImDrawFlags.None, Theme.OutlineWidth);
        var lens = new Vector2(at.X + 16f, middle - 1.5f);
        list.AddCircle(lens, 5f, Theme.Accent, 0, 1.5f);
        list.AddLine(lens + new Vector2(3.6f, 3.6f), lens + new Vector2(7.5f, 7.5f), Theme.Accent, 1.5f);
        if (hint is null || _text.Length > 0)
            return;
        var shown = KeyTextFor(OperatingSystem.IsMacOS());
        var keys = ImGui.CalcTextSize(shown);
        var place = new Vector2(at.X + size.X - 18f - keys.X, middle - (keys.Y / 2f));
        if (place.X - 8f < at.X + TextLeft + ImGui.CalcTextSize(hint).X)
            return;
        list.AddText(place, ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled]), shown);
        items[KeyItem] = new Vector4(place.X, place.Y, place.X + keys.X, place.Y + keys.Y);
    }
}
