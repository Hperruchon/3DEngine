using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.7 (TASK-0672, screens.md 2.1 and 2.2): "Pièces", one line for each part, in a column of a PC and in a sheet of a phone. The person
// opens and closes it, and the device remembers.
internal sealed class PartsList(WindowTexts texts)
{
    // The room that the column takes from the left of the scene of a PC.
    public const float Room = 250f;

    public const string CloseItem = "Parts close";
    public const string FilterItem = "Parts filter";

    // From this count, the list has a field that filters its lines.
    public const int FilterFrom = 8;

    private const float Width = 236f;

    private Vector4? _box;
    private bool _open, _fresh;
    private IReadOnlyList<ConstraintRow>? _tree;
    private string _filter = string.Empty;

    // True after the person opened or closed the list. The device keeps the new value.
    public bool Changed { get; private set; }

    // For a test: the lines as they drew last, with the depth of each one.
    public IReadOnlyList<(Guid Id, int Depth)> Shown { get; private set; } = [];

    public bool Open
    {
        get => _open;
        set
        {
            Changed |= value != _open;
            _fresh |= value && !_open;
            _open = value;
        }
    }

    public static string LineItem(Guid id) => $"Part {id}";

    public static string RemoveItem(int index) => $"Part gone {index}";

    // The value that the device kept, which is not a change.
    public void Restore(bool open) => _open = open;

    public bool TakeChange()
    {
        var changed = Changed;
        Changed = false;
        return changed;
    }

    // The tree of the joints and of the groups (ADR-0232 item 2, ADR-0235 item 9), or null; then each part is a line with no depth.
    public void ShowTree(IReadOnlyList<ConstraintRow>? rows) => _tree = rows;

    // The box of the frame, or null when the list is closed.
    public Vector4? Box => _box;

    public bool Covers(double x, double y) => _box is { } box && Theme.Within(box, x, y);

    public void Hide() => (_box, Shown) = (null, []);

    // Under is the room of the bars at the bottom.
    public void Draw(BarsState state, float under, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        Hide();
        if (!_open)
            return;
        var (display, safe, small) = (state.Display, state.Safe, Theme.Small(state.Display));
        var least = small ? Theme.Finger : 30f;
        var side = small ? Theme.Finger : 32f;
        var all = Parts(state);
        var filtered = all.Count >= FilterFrom;
        var lines = all.Where(line => !filtered || _filter.Length == 0 || line.Name.Contains(_filter, StringComparison.CurrentCultureIgnoreCase)).ToList();
        var head = side + 12f + (filtered ? least + 6f : 0f);
        var content = head + 8f + (MathF.Max(lines.Count, 1) * least) + (state.Unresolved.Count > 0 ? 30f + (state.Unresolved.Count * least) : 0f);
        var top = safe.Y + (small ? TopRoom(display) : 72f);
        var room = display.Y - safe.W - under - top - 8f;
        var width = small ? MathF.Min(display.X - safe.X - safe.Z, 560f) : Width;
        var height = MathF.Min(content, small && !Theme.Low(display) ? MathF.Min(room, MathF.Round((display.Y - safe.Y - safe.W) * 0.5f)) : room);
        var at = small ? new Vector2(MathF.Round((display.X - width) / 2f), display.Y - safe.W - under - height) : new Vector2(safe.X + 14f, top);
        _box = Theme.BeginBar(small ? "###PartsSheet" : "###PartsColumn", at, new Vector2(width, height), 14f, Theme.Bar | 0xFF000000, front: small && _fresh);
        var fresh = _fresh;
        _fresh = false;
        var list = ImGui.GetWindowDrawList();
        ImGui.PushFont(Theme.BarFont);
        list.AddText(at + new Vector2(14f, 6f + ((side - ImGui.GetTextLineHeight()) / 2f)), Theme.BarText, texts.Get("bar.parts"));
        if (Theme.Round(CloseItem, "close", texts.Get("space.close"), at + new Vector2(width - side - 6f, 6f), side, false, items))
            Open = false;
        if (filtered)
        {
            ImGui.SetCursorScreenPos(at + new Vector2(10f, side + 10f));
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(10f, (least - ImGui.GetTextLineHeight()) / 2f));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 9f);
            ImGui.SetNextItemWidth(width - 20f);
            ImGui.InputTextWithHint("##filter", texts.Get("parts.filter"), ref _filter, 40);
            items[FilterItem] = new Vector4(ImGui.GetItemRectMin(), ImGui.GetItemRectMax().X, ImGui.GetItemRectMax().Y);
            ImGui.PopStyleVar(2);
        }

        ImGui.SetCursorScreenPos(at + new Vector2(6f, head));
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, Theme.ScrollBar);
        ImGui.BeginChild("Lines", new Vector2(width - 12f, height - head - 6f));
        var moved = Theme.Scroll();
        list = ImGui.GetWindowDrawList();
        var origin = ImGui.GetWindowPos() - new Vector2(0f, ImGui.GetScrollY());
        var size = new Vector2(ImGui.GetContentRegionAvail().X, least);
        var y = 0f;
        if (lines.Count == 0)
        {
            list.AddText(origin + new Vector2(8f, 6f), Theme.BarQuiet, texts.Get(filtered ? "space.none-part" : "parts.none"));
            y += least;
        }

        foreach (var line in lines)
        {
            if (Row(line, origin + new Vector2(0f, y), size, items) && line.Body is { } body && !moved && !fresh)
            {
                actions.Add(new SelectBodyAction(body));
                // On a phone the list goes, and the part shows.
                if (small)
                    _open = false;
            }

            y += least;
        }

        Shown = [.. lines.Select(line => (line.Id, line.Depth))];
        if (state.Unresolved.Count > 0)
        {
            ImGui.PushFont(Theme.LabelFont);
            list.AddText(origin + new Vector2(8f, y + 10f), Theme.BarRed, texts.Get("parts.gone"));
            ImGui.PopFont();
            y += 30f;
            for (var i = 0; i < state.Unresolved.Count; i++)
            {
                var gone = state.Unresolved[i];
                list.AddText(origin + new Vector2(8f, y + ((least - ImGui.GetTextLineHeight()) / 2f)), Theme.BarText, Theme.Fit(DependantTexts.Of(gone.Entry), size.X - least - 16f));
                if (gone.Removable && Theme.Round(RemoveItem(i), "remove", texts.Get("tool.remove"), origin + new Vector2(size.X - least, y), least, false, items) && !moved)
                    actions.Add(new RemoveDependantAction(gone.Entry));
                y += least;
            }
        }

        ImGui.SetCursorPos(new Vector2(0f, y));
        ImGui.Dummy(Vector2.One);
        ImGui.EndChild();
        ImGui.PopStyleVar();
        ImGui.PopFont();
        ImGui.End();
    }

    // One line for each part and for each group, with what the person must know of it.
    private List<PartLine> Parts(BarsState state) =>
    [
        .. Rows(state.Bodies).Select(row => row.Body is { } body
            ? new PartLine(body.Id, body.Id, body.Label, row.Depth,
                body.Fault is not null ? texts.Get("parts.failed") : row.Tag?.Contains("fails", StringComparison.Ordinal) == true ? texts.Get("parts.loose") : !body.Visible ? texts.Get("body.hidden") : MotionOf(row.Tag),
                body.Fault is not null || row.Tag?.Contains("fails", StringComparison.Ordinal) == true, !body.Visible, body.Id == state.Selection)
            : new PartLine(row.Id, null, row.Group ?? string.Empty, row.Depth, null, false, false, false)),
    ];

    // Row S11.3: a part that a ball or a turning slide holds says how it moves.
    private string? MotionOf(string? tag)
        => tag?.StartsWith(Design.Contracts.Joints.JointRecord.Ball, StringComparison.Ordinal) == true ? texts.Get("parts.turns-all-ways")
            : tag?.StartsWith(Design.Contracts.Joints.JointRecord.TurningSlide, StringComparison.Ordinal) == true ? texts.Get("parts.turns-and-slides")
            : null;

    private IEnumerable<(LiveBody? Body, Guid Id, string? Group, int Depth, string? Tag)> Rows(IReadOnlyList<LiveBody> bodies)
    {
        var rows = _tree ?? [];
        var byId = bodies.ToDictionary(body => body.Id);
        var inTree = rows.Select(row => row.Body).ToHashSet();
        // A part that is newer than the tree goes at the end.
        return rows.Where(row => row.Group is not null || byId.ContainsKey(row.Body)).Select(row => (row.Group is null ? byId[row.Body] : null, row.Body, row.Group, row.Depth, row.Tag))
            .Concat(bodies.Where(body => !inTree.Contains(body.Id)).Select(body => ((LiveBody?)body, body.Id, (string?)null, 0, (string?)null)));
    }

    private static float TopRoom(Vector2 display) => Theme.Low(display) ? 58f : 64f;

    private static bool Row(PartLine line, Vector2 at, Vector2 size, IDictionary<string, Vector4> items)
    {
        var pressed = line.Body is not null && Theme.Press(LineItem(line.Id), at, size, items);
        var list = ImGui.GetWindowDrawList();
        if (line.Selected)
            list.AddRectFilled(at, at + size, Theme.Accent, 9f);
        var ground = line.Selected ? Theme.OnAccent : line.Hidden || line.Body is null ? Theme.BarQuiet : Theme.BarText;
        ImGui.PushFont(Theme.LabelFont);
        var state = line.State is { } text ? Theme.Fit(text, size.X * 0.5f) : string.Empty;
        var wide = ImGui.CalcTextSize(state).X;
        list.AddText(new Vector2(at.X + size.X - wide - 8f, at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f)), line.Selected ? ground : line.Failed ? Theme.BarRed : Theme.BarQuiet, state);
        ImGui.PopFont();
        var left = at.X + 8f + (line.Depth * 14f);
        list.AddText(new Vector2(left, at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f)), ground, Theme.Fit(line.Name, at.X + size.X - wide - 16f - left));
        return pressed;
    }
}
