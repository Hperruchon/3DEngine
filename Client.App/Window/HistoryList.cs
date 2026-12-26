using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.18 (TASK-0681, screens.md 2.3): « Histoire », each step of the project, the last one first. A PC has it folded at the foot of the
// column « Pièces ». A phone has it in the menu ⋯, in a sheet at the bottom. A press on a step shows its part or opens its sketch.
internal sealed class HistoryList(WindowTexts texts)
{
    public const string HeadItem = "Part steps";
    public const string CloseItem = "Part steps close";

    private const float Gap = 6f;

    // The part of the room of the column that the open list takes at most.
    private const float Share = 0.45f;

    private Vector4? _box;
    private bool _open, _fresh, _waits;

    // For a test: each step of the list, in its order.
    public IReadOnlyList<HistoryStep> Steps { get; private set; } = [];

    public bool Open
    {
        get => _open;
        set
        {
            _fresh |= value && !_open;
            _open = value;
        }
    }

    public static string LineItem(int index) => $"Part step {index}";

    // The caller gives the steps while the list is open. Waits is true until the first answer comes.
    public void Show(IReadOnlyList<HistoryStep> steps, bool waits) => (Steps, _waits) = (steps, waits);

    public bool Covers(double x, double y) => _box is { } box && Theme.Within(box, x, y);

    public void Hide() => _box = null;

    // The height that the list takes from the column of a PC. Room is the height for the parts and the steps together.
    public float Foot(BarsState state, float room)
    {
        var least = Least(state);
        return Gap + least + (_open ? MathF.Min((MathF.Max(Steps.Count, 1) * least) + 8f, MathF.Round(room * Share)) : 0f);
    }

    // Column is the box of the parts on a PC, or null when it is closed. Under is the room of the bars at the bottom.
    public void Draw(BarsState state, Vector4? column, float under, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        Hide();
        var (display, safe, small) = (state.Display, state.Safe, Theme.Small(state.Display));
        if (small ? !_open : column is null)
            return;
        var least = Least(state);
        Vector2 at, size;
        float head;
        if (small)
        {
            head = Theme.Finger + 12f;
            var top = safe.Y + (Theme.Low(display) ? 58f : 64f);
            var room = display.Y - safe.W - under - top - 8f;
            var half = Theme.Low(display) ? room : MathF.Min(room, MathF.Round(display.Y / 2f) - safe.W - under);
            size = new Vector2(MathF.Min(display.X - safe.X - safe.Z, 560f), MathF.Min(head + 8f + (MathF.Max(Steps.Count, 1) * least), half));
            at = new Vector2(MathF.Round((display.X - size.X) / 2f), display.Y - safe.W - under - size.Y);
        }
        else
        {
            head = least;
            var box = column!.Value;
            size = new Vector2(box.Z - box.X, Foot(state, display.Y - safe.W - under - box.Y - 8f) - Gap);
            at = new Vector2(box.X, box.W + Gap);
        }

        _box = Theme.BeginBar(small ? "###HistorySheet" : "###HistoryColumn", at, size, 14f, Theme.Bar | 0xFF000000, front: small && _fresh);
        var fresh = _fresh;
        _fresh = false;
        var list = ImGui.GetWindowDrawList();
        ImGui.PushFont(Theme.BarFont);
        var pressed = !small && Theme.Press(HeadItem, at, new Vector2(size.X, head), items);
        list.AddText(at + new Vector2(14f, (head - ImGui.GetTextLineHeight()) / 2f), Theme.BarText, texts.Get("bar.history"));
        if (small)
        {
            if (Theme.Round(CloseItem, "close", texts.Get("space.close"), at + new Vector2(size.X - Theme.Finger - 6f, 6f), Theme.Finger, false, items))
                Open = false;
        }
        else
        {
            // The sign of a list that opens: it points to the right while the list is folded, and down while it is open.
            var c = at + new Vector2(size.X - 20f, head / 2f);
            if (_open)
                list.AddTriangleFilled(c + new Vector2(-5f, -3f), c + new Vector2(5f, -3f), c + new Vector2(0f, 4f), Theme.BarQuiet);
            else
                list.AddTriangleFilled(c + new Vector2(-3f, -5f), c + new Vector2(-3f, 5f), c + new Vector2(4f, 0f), Theme.BarQuiet);
        }

        // A list that opened in this frame has no room yet on a PC, so its lines come in the next one.
        if (_open && size.Y - head - 6f >= least)
            Lines(state, at + new Vector2(6f, head), new Vector2(size.X - 12f, size.Y - head - 6f), least, small, fresh, actions, items);
        ImGui.PopFont();
        ImGui.End();
        if (pressed)
            Open = !Open;
    }

    private static float Least(BarsState state) => Theme.Small(state.Display) ? Theme.Finger : 30f;

    private void Lines(BarsState state, Vector2 at, Vector2 room, float least, bool small, bool fresh, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        ImGui.SetCursorScreenPos(at);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, Theme.ScrollBar);
        ImGui.BeginChild("Steps", room);
        var moved = Theme.Scroll();
        var list = ImGui.GetWindowDrawList();
        var scroll = ImGui.GetScrollY();
        var origin = ImGui.GetWindowPos() - new Vector2(0f, scroll);
        var size = new Vector2(ImGui.GetContentRegionAvail().X, least);
        if (Steps.Count == 0)
            list.AddText(origin + new Vector2(8f, (least - ImGui.GetTextLineHeight()) / 2f), Theme.BarQuiet, texts.Get(_waits ? "history.wait" : "history.none"));

        // A project can have thousands of steps, so only the lines in the view draw.
        var last = Math.Min(Steps.Count, (int)((scroll + room.Y) / least) + 1);
        for (var i = (int)(scroll / least); i < last; i++)
        {
            var step = Steps[i];
            if (!Row(step, i, origin + new Vector2(0f, i * least), size, state.Selection, items) || moved || fresh)
                continue;
            actions.Add(step.Tap == HistoryTap.EditSketch ? new EditSketchAction(step.Target) : new SelectBodyAction(step.Target));
            if (step is { Row: true, Tap: HistoryTap.SelectBody })
                actions.Add(new RepeatAction(step.Target, step.Id));
            else if (step is { Hollow: true, Tap: HistoryTap.SelectBody })
                actions.Add(new HollowAction(step.Target, step.Id));
            else if (step is { Cut: true, Tap: HistoryTap.SelectBody })
                actions.Add(new RoundAction(step.Target, step.Id));
            else if (step is { Tongue: true, Tap: HistoryTap.SelectBody })
                actions.Add(new TongueAction(step.Target, step.Id));
            // On a phone the list goes, and the part shows.
            if (small)
                _open = false;
        }

        ImGui.SetCursorPos(new Vector2(0f, MathF.Max(Steps.Count, 1) * least));
        ImGui.Dummy(Vector2.One);
        ImGui.EndChild();
        ImGui.PopStyleVar();
    }

    // The text of the step at the left, and its part or its fault at the right. A step with no part to show is quiet, and it takes no press.
    private bool Row(HistoryStep step, int index, Vector2 at, Vector2 size, Guid? selection, IDictionary<string, Vector4> items)
    {
        var pressed = step.Tap != HistoryTap.None && Theme.Press(LineItem(index), at, size, items);
        var list = ImGui.GetWindowDrawList();
        var chosen = step.Tap == HistoryTap.SelectBody && step.Target == selection;
        if (chosen)
            list.AddRectFilled(at, at + size, Theme.Accent, 9f);
        var ink = chosen ? Theme.OnAccent : step.Tap == HistoryTap.None ? Theme.BarQuiet : Theme.BarText;
        ImGui.PushFont(Theme.LabelFont);
        var end = Theme.Fit(step.Failed ? texts.Get("parts.failed") : step.Part ?? string.Empty, size.X * 0.4f);
        var wide = ImGui.CalcTextSize(end).X;
        list.AddText(new Vector2(at.X + size.X - wide - 8f, at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f)), chosen ? ink : step.Failed ? Theme.BarRed : Theme.BarQuiet, end);
        ImGui.PopFont();
        list.AddText(new Vector2(at.X + 8f, at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f)), ink, Theme.Fit(step.Text, size.X - wide - 24f));
        return pressed;
    }
}
