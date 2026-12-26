using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.10 (TASK-0677; screens.md 2.1, 2.3 and 4.6 rule 7): the start. Over an empty document it is a sheet: the ideas above, the
// objects below with « Ouvrir un fichier » under them, and the free part between them takes the first shape. Over a document that holds
// something it is the page « Mes projets », with one arrow back at the top left.
internal sealed class StartSheet(WindowTexts texts)
{
    // The keys of the drawn items.
    public const string BackItem = "Start back", OpenItem = "Start open", NewItem = "Start new", AxisItem = "Start axis", ArmItem = "Start arm", LidItem = "Start lid";

    private const float Widest = 560f, SideWidth = 280f, Margin = 8f, Pad = 10f;
    private const int RecentOnSheet = 3, RecentOnPhone = 1;
    private const ImGuiWindowFlags Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings
        | ImGuiWindowFlags.NoFocusOnAppearing;

    private IReadOnlyList<string> _recent = [];
    private bool _projects;

    // The item of a recent project is its path.
    public static string RecentItem(string path) => $"Recent:{path}";

    public bool Shown { get; private set; }

    // True while the document holds nothing. The host says it before each frame.
    public bool Empty { get; set; }

    // True while the rectangle is in the hand with no sketch: a finger on the free part draws at once.
    public bool InHand { get; set; }

    // True while a finger draws a shape: the parts of the sheet leave the room to the shape.
    public bool Drawing { get; set; }

    // The page takes the place of the document. The sheet lies over the empty document, and the bars stay.
    public bool Page => Shown && !Empty;

    // Projects is false for a host that opens no project from a folder.
    public void Show(IReadOnlyList<string> recent, bool projects) => (Shown, _recent, _projects) = (true, recent, projects);

    public void Hide() => Shown = false;

    // Escape, or Back of a phone.
    public bool TakeEscape()
    {
        var shown = Shown;
        Shown = false;
        return shown;
    }

    // Draws the start and gives the rectangle of each of its parts. Bottom is the top of the lowest control of the window. Kept draws the
    // work that is not saved, with at most the given count of rows.
    public IReadOnlyList<Vector4> Draw(Vector2 display, Vector4 inset, float bottom, float least, Action<int> kept, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (!Shown || (Drawing && !Page))
            return [];
        if (Page)
            return [Whole(display, inset, least, kept, actions, items)];
        var middle = (inset.X + display.X - inset.Z) / 2f;
        var width = Math.Min(Widest, display.X - inset.X - inset.Z - (2f * Margin));
        if (Theme.Low(display))
        {
            // A phone on its side: one column at the left, and the sheet is free at the right of it.
            Begin("###Ideas", new Vector2(inset.X + Margin, inset.Y + Margin), Vector2.Zero, new Vector2(SideWidth, bottom - inset.Y - (2f * Margin)));
            var still = !Theme.Scroll();
            Ideas(least, still, actions, items);
            Objects(1, 0, least, still, kept, actions, items);
            return [End()];
        }

        Begin("###Ideas", new Vector2(middle, inset.Y + Margin), new Vector2(0.5f, 0f), new Vector2(width, 0f));
        Ideas(least, true, actions, items);
        var above = End();
        Begin("###Objects", new Vector2(middle, bottom - Margin), new Vector2(0.5f, 1f), new Vector2(width, 0f));
        var small = Theme.Small(display);
        Objects(small ? 1 : 2, small ? RecentOnPhone : RecentOnSheet, least, true, kept, actions, items);
        return [above, End()];
    }

    private Vector4 Whole(Vector2 display, Vector4 safe, float least, Action<int> kept, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var box = Theme.BeginBar("###Start", Vector2.Zero, display, 0f, Theme.Bar | 0xFF000000);
        // The arrow has the place of the arrow of the bar at the top.
        var small = Theme.Small(display);
        var side = small ? Theme.Finger : Theme.Pointer;
        var back = small ? new Vector2(safe.X, safe.Y + 2f) : new Vector2(safe.X + 18f, safe.Y + 12f);
        if (Theme.Round(BackItem, "back", texts.Get("bar.back"), back, side, false, items))
            actions.Add(new CloseHomeAction());
        ImGui.PushFont(Theme.BarFont);
        ImGui.GetWindowDrawList().AddText(back + new Vector2(side + 10f, (side - ImGui.GetTextLineHeight()) / 2f), Theme.BarText, texts.Get("bar.back"));
        ImGui.PopFont();

        var width = Math.Min(Widest, display.X - safe.X - safe.Z - (2f * Margin));
        var top = back.Y + side + Margin;
        ImGui.SetCursorScreenPos(new Vector2((safe.X + display.X - safe.Z - width) / 2f, top));
        ImGui.BeginChild("###StartRows", new Vector2(width, display.Y - safe.W - Margin - top), ImGuiChildFlags.None, ImGuiWindowFlags.NoScrollbar);
        var still = !Theme.Scroll();
        if (Pressed(texts.Get("start.new"), NewItem, least, items) && still)
            actions.Add(new NewPartAction());
        Objects(int.MaxValue, int.MaxValue, least, still, kept, actions, items);
        ImGui.EndChild();
        ImGui.End();
        return box;
    }

    // The examples open and work with no assistant. The box with a lid has its own line.
    private void Ideas(float least, bool still, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        ImGui.PushTextWrapPos(0f);
        ImGui.TextUnformatted(texts.Get("start.title"));
        ImGui.PopTextWrapPos();
        var (axis, arm) = (texts.Get("start.axis"), texts.Get("start.arm"));
        // Side by side, or one under the other when a name does not fit the half.
        var half = (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f;
        var fits = Math.Max(ImGui.CalcTextSize(axis).X, ImGui.CalcTextSize(arm).X) + Pad <= half;
        if (Pressed(axis, AxisItem, least, items, fits ? half : -1f) && still)
            actions.Add(new ExampleAction(StartExample.Axis));
        if (fits)
            ImGui.SameLine();
        if (Pressed(arm, ArmItem, least, items, fits ? half : -1f) && still)
            actions.Add(new ExampleAction(StartExample.Arm));
        if (Pressed(texts.Get("start.lid"), LidItem, least, items) && still)
            actions.Add(new ExampleAction(StartExample.Lid));
    }

    private void Objects(int rows, int recent, float least, bool still, Action<int> kept, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        kept(rows);
        if (_projects && _recent.Count > 0 && recent > 0)
        {
            ImGui.Spacing();
            ImGui.TextDisabled(texts.Get("start.recent"));
            foreach (var path in _recent.Take(recent))
            {
                if (Recent(path, least, items) && still)
                    actions.Add(new OpenRecentAction(path));
            }
        }

        ImGui.Spacing();
        if (Pressed(texts.Get("start.open"), OpenItem, least, items) && still)
            actions.Add(_projects ? new OpenProjectAction() : new ImportStlAction());
    }

    // The name of the project, then its folder in the quiet colour. The end of the folder stays when the room is short.
    private static bool Recent(string path, float least, IDictionary<string, Vector4> items)
    {
        var (at, line) = (ImGui.GetCursorScreenPos(), ImGui.GetTextLineHeight());
        var pressed = Pressed(string.Empty, RecentItem(path), least, items);
        var room = ImGui.GetItemRectSize().X - (2f * Pad);
        var name = Theme.Fit(Path.GetFileNameWithoutExtension(path), room);
        var list = ImGui.GetWindowDrawList();
        var text = at + new Vector2(Pad, (least - line) / 2f);
        list.AddText(text, ImGui.GetColorU32(ImGuiCol.Text), name);
        var used = ImGui.CalcTextSize(name).X + 16f;
        if (Path.GetDirectoryName(path) is { Length: > 0 } folder && room - used >= 48f)
            list.AddText(text + new Vector2(used, 0f), ImGui.GetColorU32(ImGuiCol.TextDisabled), FitStart(folder, room - used));
        return pressed;
    }

    internal static string FitStart(string text, float width)
    {
        if (ImGui.CalcTextSize(text).X <= width)
            return text;
        var cut = Enumerable.Range(1, text.Length).Select(start => "..." + text[start..]).First(part => part.Length == 3 || ImGui.CalcTextSize(part).X <= width);
        return cut;
    }

    private static void Begin(string id, Vector2 at, Vector2 pivot, Vector2 size)
    {
        ImGui.SetNextWindowPos(at, ImGuiCond.Always, pivot);
        ImGui.SetNextWindowSize(size, ImGuiCond.Always);
        ImGui.Begin(id, Flags);
    }

    private static Vector4 End()
    {
        var (at, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        ImGui.End();
        return new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
    }

    private static bool Pressed(string label, string key, float least, IDictionary<string, Vector4> items, float width = -1f)
    {
        var pressed = ImGui.Button($"{label}##{key}", new Vector2(width, least));
        var (low, high) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        items[key] = new Vector4(low.X, low.Y, high.X, high.Y);
        return pressed;
    }
}
