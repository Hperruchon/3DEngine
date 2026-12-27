using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.15 (TASK-0683): the fold of the selected part, at the upper left. Closed, it is one line with the name of the part, and with the
// word "failed" and the code of a fault, or "hidden". The sizes are on the part itself, so the fold holds only what has no place there. Open,
// it gives the kind, the reason of a fault, the drawing that made the part, each size in words, and the size of the box.
internal sealed class PartFold(WindowTexts texts)
{
    public const string TitleItem = "Part:name", OpenItem = "Part:open", RenameItem = "Part:rename", MadeFromItem = "Part:made from", HiddenTooItem = "Part:hidden too";

    private const float Widest = 380f, Side = 14f, Round = 10f, LineRoom = 14f;

    // The most characters of a name.
    private const uint NameLength = 128;

    // Room is the free place (left, top, right, bottom). HiddenToo is null when the outer sizes do not show.
    public sealed record Frame(Vector4 Room, float Least, LiveBody Body, HistoryStep? MadeFrom, IReadOnlyList<(EdgeValues.Value Value, string Name)> Values,
        IReadOnlyList<(string Item, string Text)> Lines, bool? HiddenToo);

    // What the person asked in a frame. Value is the size whose pad opens. DropKeys is true when the name field ended.
    public sealed record Answer(EdgeValues.Value? Value, bool HiddenToo, bool DropKeys);

    private string _name = string.Empty, _before = string.Empty;
    private Guid? _renaming;
    private bool _focus;

    // The fold stays open or closed from one part to the next.
    public bool Open { get; set; }

    // The place of the fold in the last frame, or null while it does not show.
    public Vector4? Box { get; private set; }

    public static string RowItem(string key) => $"Part:{key}";

    // The name field opens with the name of the part.
    public void Rename(LiveBody body) 
    {
        _name = _before = body.Name ?? string.Empty;
        (_renaming, _focus) = (body.Id, true);
    }

    // The part goes, or another thing takes the place of the fold: a typed name is applied first.
    public void Hide(ICollection<WindowAction> actions)
    {
        Leave(actions);
        Box = null;
    }

    // Row B2.17: the name field ends without Enter. A name that the person changed is applied; an Escape gave the first name back.
    private void Leave(ICollection<WindowAction> actions)
    {
        if (_renaming is { } body && _name != _before)
            actions.Add(new RenameBodyAction(body, _name));
        _renaming = null;
    }

    public bool Covers(double x, double y) => Box is { } box && x >= box.X && x < box.Z && y >= box.Y && y < box.W;

    public Answer Draw(Frame frame, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        if (_renaming != frame.Body.Id)
            Leave(actions);
        ImGui.PushFont(Theme.BarFont);
        var most = MathF.Min(Widest, frame.Room.Z - frame.Room.X);
        var state = State(frame.Body);
        var name = Theme.Fit(frame.Body.Name ?? HistorySteps.KindText(frame.Body.Kind), most - frame.Least - Side - Width(state));
        var width = Open || _renaming is not null ? most : MathF.Min(most, MathF.Max(Side + ImGui.CalcTextSize(name).X + Width(state), frame.Least) + frame.Least);
        var body = Open ? Details(frame, width - (2f * Side)) : [];
        var height = frame.Least + body.Sum(line => line.Height) + (body.Count > 0 ? 6f : 0f);
        var at = new Vector2(frame.Room.X, frame.Room.Y);
        var shown = MathF.Min(height, frame.Room.W - at.Y);
        var box = Theme.BeginBar("###Part", at, new Vector2(width, shown), Round);
        var drop = Title(frame, name, state, at, width, items, actions);
        var (value, hiddenToo) = ((EdgeValues.Value?)null, false);
        if (body.Count > 0)
        {
            // A long list of sizes moves under the finger.
            ImGui.SetCursorScreenPos(at + new Vector2(0f, frame.Least));
            ImGui.BeginChild("Part:lines", new Vector2(width, shown - frame.Least), ImGuiChildFlags.None, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground);
            var moved = Theme.Scroll();
            var top = ImGui.GetCursorScreenPos();
            foreach (var line in body)
            {
                if (Row(line, top, width, items) && !moved)
                {
                    value = line.Value;
                    hiddenToo |= line.Item == HiddenTooItem;
                    if (line.Item == MadeFromItem && frame.MadeFrom is { } step)
                        actions.Add(new EditSketchAction(step.Id));
                }

                top.Y += line.Height;
            }

            ImGui.EndChild();
        }

        ImGui.End();
        ImGui.PopFont();
        Box = box;
        return new Answer(value, hiddenToo, drop);
    }

    private sealed record Detail(string Item, string Name, string? Shown, bool Press, float Height, uint Colour, EdgeValues.Value? Value = null);

    // The words after the name: "failed" and its code in red, then "hidden". No word says that a part is good; the list of the checks says it.
    public List<(string Text, uint Colour)> State(LiveBody body)
    {
        var state = new List<(string Text, uint Colour)>();
        if (body.Fault is { } fault)
            state.Add((string.Format(texts.Get("body.failed"), fault.Code), Theme.Wrong));
        if (!body.Visible)
            state.Add((texts.Get("body.hidden"), Theme.BarQuiet));
        return state;
    }

    private static float Width(List<(string Text, uint Colour)> state) => state.Sum(part => ImGui.CalcTextSize(part.Text).X + 10f);

    private List<Detail> Details(Frame frame, float room)
    {
        var details = new List<Detail>();
        void Text(string item, string text, uint colour) => details.Add(new(item, text, null, false, ImGui.CalcTextSize(text, false, room).Y + LineRoom, colour));
        Text("Part:kind", HistorySteps.KindText(frame.Body.Kind), Theme.BarQuiet);
        if (frame.Body.Fault is { } fault)
            Text("Part:fault", fault.Message, Theme.Wrong);
        if (frame.MadeFrom is { } step)
            details.Add(new(MadeFromItem, texts.Get("body.made-from"), step.Text, true, frame.Least, Theme.Accent));
        foreach (var (value, name) in frame.Values)
            details.Add(new(RowItem(value.Key), value.Name is { } own ? $"{name} · {own}" : name, WindowTexts.Number(value.Text), true, frame.Least, Theme.BarText, value));
        if (frame.HiddenToo is { } on)
            details.Add(new(HiddenTooItem, texts.Get("body.hidden-too"), on ? texts.Get("sheet.on") : texts.Get("sheet.off"), true, frame.Least, on ? Theme.Accent : Theme.BarQuiet));
        foreach (var (item, text) in frame.Lines)
            Text(item, text, Theme.BarQuiet);
        return details;
    }

    // The first line: the name, whose press opens its field, the state, and the control that opens the fold. True when the field ended.
    private bool Title(Frame frame, string name, List<(string Text, uint Colour)> state, Vector2 at, float width, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        var least = frame.Least;
        if (Theme.Round(OpenItem, "rows", texts.Get("part.details"), at + new Vector2(width - least, 0f), least, Open, items))
            Open = !Open;
        if (_renaming is not null)
            return Field(frame.Body, at, new Vector2(width - least, least), items, actions);
        if (Theme.Press(TitleItem, at, new Vector2(width - least, least), items, Round))
        {
            Rename(frame.Body);
            return Field(frame.Body, at, new Vector2(width - least, least), items, actions);
        }

        if (!Open && ImGui.IsItemHovered() && frame.Body.Fault is { } fault)
            ImGui.SetTooltip(fault.Message);

        var list = ImGui.GetWindowDrawList();
        var x = at.X + Side;
        var y = at.Y + ((least - ImGui.GetTextLineHeight()) / 2f);
        list.AddText(new Vector2(x, y), Theme.BarText, name);
        x += ImGui.CalcTextSize(name).X + 10f;
        foreach (var (text, colour) in state)
        {
            list.AddText(new Vector2(x, y), colour, text);
            x += ImGui.CalcTextSize(text).X + 10f;
        }

        return false;
    }

    // Enter sends the name, and a press at another place sends a changed name. Escape closes the field and sends nothing.
    private bool Field(LiveBody body, Vector2 at, Vector2 size, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        ImGui.SetCursorScreenPos(at + new Vector2(4f, (size.Y - ImGui.GetFrameHeight()) / 2f));
        ImGui.SetNextItemWidth(size.X - 4f);
        if (_focus)
            ImGui.SetKeyboardFocusHere();
        _focus = false;
        var enter = ImGui.InputText("###Name of the part", ref _name, NameLength, ImGuiInputTextFlags.EnterReturnsTrue);
        var escape = ImGui.IsKeyPressed(ImGuiKey.Escape);
        var ends = enter || ImGui.IsItemDeactivated() || (ImGui.IsItemActive() && escape);
        items[RenameItem] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        if (enter)
            actions.Add(new RenameBodyAction(body.Id, _name));
        if (enter || (ends && escape))
            _renaming = null;
        else if (ends)
            Leave(actions);
        return ends;
    }

    private static bool Row(Detail line, Vector2 at, float width, IDictionary<string, Vector4> items)
    {
        var size = new Vector2(width, line.Height);
        var pressed = line.Press && Theme.Press(line.Item, at, size, items, 0f);
        items[line.Item] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        var list = ImGui.GetWindowDrawList();
        var room = width - (2f * Side);
        if (line.Shown is not { } shown)
        {
            ImGui.SetCursorScreenPos(at + new Vector2(Side, LineRoom / 2f));
            ImGui.PushStyleColor(ImGuiCol.Text, line.Colour);
            ImGui.PushTextWrapPos(Side + room + 1f);
            ImGui.TextUnformatted(line.Name);
            ImGui.PopTextWrapPos();
            ImGui.PopStyleColor();
            return pressed;
        }

        var y = at.Y + ((line.Height - ImGui.GetTextLineHeight()) / 2f);
        var value = Theme.Fit(shown, room * 0.6f);
        var valueWidth = ImGui.CalcTextSize(value).X;
        list.AddText(new Vector2(at.X + Side, y), Theme.BarText, Theme.Fit(line.Name, room - valueWidth - 12f));
        list.AddText(new Vector2(at.X + width - Side - valueWidth, y), line.Colour, value);
        ImGui.SetCursorScreenPos(at + new Vector2(0f, line.Height));
        return pressed;
    }
}
