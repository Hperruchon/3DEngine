using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.7 (TASK-0672, screens.md 2.1, 2.2 and 4.6): the five spaces, and the bar of the space in use: eight places on a PC and five on a
// phone, and "Plus" with each tool by its name. The look and the places are the ones of docs/design/mock-up.
internal sealed class SpaceBar(WindowTexts texts)
{
    public const string SearchItem = "Tools search";
    public const string MoreItem = "Tools more";
    public const string CloseItem = "Tools close";
    public const string PanelItem = "Tools panel";

    // The heights that the bars take from the scene: the spaces and the tools of a phone, and the tools of a PC.
    public const float SpacesHeight = 60f;
    public const float ToolsHeight = 54f;
    public const float WideTools = 78f;

    private const int WideSlots = 8;
    // A display that is too narrow for 5 complete names has 4 places.
    private static int SmallSlots(Vector2 display, float room) => room < (Theme.Low(display) ? 700f : 350f) ? 4 : 5;

    // The time in which a line under a press of a tool that waits shows, in seconds.
    private const float HintTime = 4f;

    private readonly List<Vector4> _boxes = [];
    private bool _open, _fresh;
    private string _search = string.Empty;
    private string? _hint;
    private float _hintLeft;
    private readonly Dictionary<string, int> _used = [];

    // Row B2.8 (screens.md 2.2): with « Anneau seul », a space that has a ring shows no tool but "Plus". Faster is true after the app
    // showed the way to the ring one time.
    public bool RingOnly { get; set; }

    public bool Faster { get; set; }

    public Space Current { get; private set; }

    // Goes up at each press on a space, also on the one in use, so that the frame opens or closes its list.
    public int Presses { get; private set; }

    public bool MenuOpen => _open;

    // The left side of the names of the spaces on a PC, where the top bar ends.
    public float Left { get; private set; }

    // For a test: the names of the tools of the bar and of the panel as they drew last, and the line over the bar.
    public IReadOnlyList<string> Shown { get; private set; } = [];

    public IReadOnlyList<string> Listed { get; private set; } = [];

    public string? HintShown => _hintLeft > 0f ? _hint : null;

    // For a test: the least room between a name of the bar and the side of its place. Below zero, a name is cut.
    public float Spare { get; private set; }

    public static string SpaceItem(Space space) => $"Space {space}";

    public static string ToolItem(string key) => $"Tool {key}";

    public static string LineItem(int index) => $"Tools line {index}";

    public void Go(Space space)
    {
        if (space != Current)
            (_hint, _hintLeft) = (null, 0f);
        (Current, _open) = (space, false);
    }

    public void Close() => _open = false;

    public bool Covers(double x, double y) => _open || _boxes.Any(box => Theme.Within(box, x, y));

    public void Hide()
    {
        _boxes.Clear();
        _open = false;
        (Shown, Listed) = ([], []);
    }

    // The bars of a frame. With no tools, only the spaces show, as over the page of a drawing.
    public void Draw(Vector2 display, Vector4 safe, IReadOnlyList<SpaceTool> tools, bool withTools, IDictionary<string, Vector4> items)
    {
        _boxes.Clear();
        (Shown, Spare) = ([], float.MaxValue);
        var small = Theme.Small(display);
        var own = tools.Where(tool => tool.Space == Current).ToList();
        var places = small ? SmallSlots(display, display.X - safe.X - safe.Z) : WideSlots;
        var bar = own.Where(tool => tool.Slot > 0).OrderBy(tool => small && tool.Run is null).ThenBy(tool => tool.Slot).ToList();
        var more = own.Count > Math.Min(bar.Count, places);
        bar = [.. bar.Take(more ? places - 1 : places)];
        if (RingOnly && own.Any(tool => tool.Ring is not null))
            (bar, more) = ([], true);
        if (!withTools)
            (bar, more) = ([], false);
        if (!more)
            _open = false;

        if (small)
            Phone(display, safe, bar, more, items);
        else
            Wide(display, safe, bar, more, items);
        Line(display, safe, small, own.Count == 0 && withTools ? texts.Get("space.animate-line") : null);
        if (_open)
            Panel(display, safe, small, tools, items);
        else
            Listed = [];
    }

    // A PC: the names of the spaces in the middle of the top bar, and the tools at the bottom.
    private void Wide(Vector2 display, Vector4 safe, List<SpaceTool> bar, bool more, IDictionary<string, Vector4> items)
    {
        ImGui.PushFont(Theme.BarFont);
        var spaces = Enum.GetValues<Space>();
        var widths = spaces.Select(space => ImGui.CalcTextSize(Name(space)).X + 26f).ToArray();
        var size = new Vector2(widths.Sum() + 12f, 46f);
        var at = new Vector2(MathF.Round((display.X - size.X) / 2f), safe.Y + 8f);
        _boxes.Add(Theme.BeginBar("###Spaces", at, size, 12f));
        Left = at.X;
        var list = ImGui.GetWindowDrawList();
        var x = at.X + 6f;
        for (var i = 0; i < spaces.Length; i++)
        {
            var (space, here) = (spaces[i], spaces[i] == Current);
            Choose(Theme.Press(SpaceItem(space), new Vector2(x, at.Y), new Vector2(widths[i], size.Y), items), space);
            list.AddText(new Vector2(x + 13f, at.Y + ((size.Y - ImGui.GetTextLineHeight()) / 2f)), here ? Theme.BarText : Theme.BarQuiet, Name(space));
            if (here)
                list.AddRectFilled(new Vector2(x + 12f, at.Y + size.Y - 4f), new Vector2(x + widths[i] - 12f, at.Y + size.Y - 1f), Theme.Accent, 2f);
            x += widths[i];
        }

        ImGui.End();
        ImGui.PopFont();
        if (bar.Count == 0 && !more)
            return;

        ImGui.PushFont(Theme.LabelFont);
        var place = MathF.Max(72f, bar.Select(tool => ImGui.CalcTextSize(tool.Name).X + 16f).Append(0f).Max());
        var count = bar.Count + (more ? 1 : 0);
        size = new Vector2((count * (place + 2f)) + 8f, 64f);
        at = new Vector2(MathF.Round((display.X - size.X) / 2f), display.Y - safe.W - 14f - size.Y);
        _boxes.Add(Theme.BeginBar("###Tools", at, size, 14f));
        Tools(bar, more, at + new Vector2(5f, 5f), new Vector2(place, 54f), 2f, items);
        ImGui.End();
        ImGui.PopFont();
    }

    // A phone: the spaces along the bottom, and the tools over them. A phone on its side has them on one line.
    private void Phone(Vector2 display, Vector4 safe, List<SpaceTool> bar, bool more, IDictionary<string, Vector4> items)
    {
        ImGui.PushFont(Theme.LabelFont);
        var spaces = Enum.GetValues<Space>();
        var count = bar.Count + (more ? 1 : 0);
        var low = Theme.Low(display);
        var room = display.X - safe.X - safe.Z;
        var slots = SmallSlots(display, room);
        var place = MathF.Min(76f, MathF.Floor(room / slots));
        var left = low ? room - (slots * place) - 8f : room;
        var top = display.Y - safe.W - SpacesHeight;
        var ground = Theme.BeginBar("###Spaces", new Vector2(0f, top), new Vector2(display.X, SpacesHeight + safe.W), 0f);
        _boxes.Add(ground);
        var list = ImGui.GetWindowDrawList();
        list.AddLine(new Vector2(0f, top), new Vector2(display.X, top), Theme.BarLine, 1f);
        var width = left / spaces.Length;
        for (var i = 0; i < spaces.Length; i++)
        {
            var (space, at) = (spaces[i], new Vector2(safe.X + (i * width), top));
            var colour = space == Current ? Theme.BarText : Theme.BarQuiet;
            Choose(Theme.Press(SpaceItem(space), at, new Vector2(width, SpacesHeight), items), space);
            Theme.Icon(list, Icon(space), at + new Vector2(width / 2f, 22f), 22f, space == Current ? Theme.Accent : colour);
            Centre(list, Name(space), at + new Vector2(0f, 38f), width, colour);
            if (space == Current)
                list.AddRectFilled(at + new Vector2(10f, 0f), at + new Vector2(width - 10f, 3f), Theme.Accent, 2f);
        }

        if (low && count > 0)
            Tools(bar, more, new Vector2(display.X - safe.Z - (count * place), top + 4f), new Vector2(place, 52f), 0f, items);
        ImGui.End();
        if (!low && count > 0)
        {
            var size = new Vector2(count * place, 52f);
            var at = new Vector2(MathF.Round(safe.X + ((room - size.X) / 2f)), top - size.Y - 2f);
            _boxes.Add(Theme.BeginBar("###Tools", at, size, 10f));
            Tools(bar, more, at, new Vector2(place, size.Y), 0f, items);
            ImGui.End();
        }

        ImGui.PopFont();
    }

    private void Tools(List<SpaceTool> bar, bool more, Vector2 at, Vector2 size, float gap, IDictionary<string, Vector4> items)
    {
        foreach (var tool in bar)
        {
            if (Tool(ToolItem(tool.Key), tool.Icon, tool.Name, at, size, tool.On, tool.Run is null, items))
                FromBar(tool);
            at.X += size.X + gap;
        }

        if (more && Tool(MoreItem, "plus", texts.Get("space.more"), at, size, _open, false, items))
            (_open, _fresh, _search) = (true, true, string.Empty);
        Shown = [.. bar.Select(tool => tool.Name).Concat(more ? [texts.Get("space.more")] : [])];
    }

    private bool Tool(string item, string icon, string name, Vector2 at, Vector2 size, bool on, bool waits, IDictionary<string, Vector4> items)
    {
        var pressed = Theme.Press(item, at, size, items);
        var list = ImGui.GetWindowDrawList();
        if (on)
            list.AddRectFilled(at, at + size, Theme.Accent, 9f);
        var colour = on ? Theme.OnAccent : waits ? Theme.BarQuiet : Theme.BarText;
        Theme.Icon(list, icon, at + new Vector2(size.X / 2f, 18f), 22f, colour);
        Centre(list, name, at + new Vector2(0f, 32f), size.X, colour);
        return pressed;
    }

    private void Centre(ImDrawListPtr list, string text, Vector2 at, float width, uint colour)
    {
        var wide = ImGui.CalcTextSize(text).X;
        Spare = MathF.Min(Spare, width - wide);
        list.AddText(new Vector2(MathF.Round(at.X + ((width - wide) / 2f)), at.Y), colour, text);
    }

    // The words of a direction of the ring.
    private static string Way(int way) => way switch
    {
        0 => "ring.at.top", 1 => "ring.at.top-right", 2 => "ring.at.right", 3 => "ring.at.bottom-right",
        4 => "ring.at.bottom", 5 => "ring.at.bottom-left", 6 => "ring.at.left", _ => "ring.at.top-left",
    };

    // The second use of a tool of the bar that is in the ring too shows the ring, one time.
    private void FromBar(SpaceTool tool)
    {
        Use(tool);
        if (Faster || tool is not { Run: not null, Ring: { } way } || (_used[tool.Key] = _used.GetValueOrDefault(tool.Key) + 1) < 2)
            return;
        Faster = true;
        (_hint, _hintLeft) = (WindowTexts.Say("ring.faster", tool.Name, texts.Get(Way(way))), 2f * HintTime);
    }

    // A tool that a letter of the keyboard asked for: its space comes first.
    public void Take(SpaceTool tool)
    {
        Choose(tool.Space != Current, tool.Space);
        _open = false;
        Use(tool);
    }

    public void Use(SpaceTool tool)
    {
        (_hint, _hintLeft) = tool.Run is null ? (tool.Hint, HintTime) : (null, 0f);
        tool.Run?.Invoke();
    }

    private void Choose(bool pressed, Space space)
    {
        if (!pressed)
            return;
        Go(space);
        Presses++;
    }

    // The line over the bar: what a tool waits for, or what a space with no tool does.
    private void Line(Vector2 display, Vector4 safe, bool small, string? always)
    {
        _hintLeft = MathF.Max(0f, _hintLeft - ImGui.GetIO().DeltaTime);
        if ((HintShown ?? always) is not { } said)
            return;
        ImGui.PushFont(Theme.BarFont);
        var most = MathF.Min(display.X - safe.X - safe.Z - 24f, 460f) - 28f;
        var text = Theme.Lines(said, most);
        var size = ImGui.CalcTextSize(text, false, most) + new Vector2(28f, 20f);
        var bottom = display.Y - safe.W - (!small ? always is null ? 92f : 20f : Theme.Low(display) || always is not null ? SpacesHeight + 10f : SpacesHeight + ToolsHeight + 10f);
        var at = new Vector2(MathF.Round((display.X - size.X) / 2f), bottom - size.Y);
        _boxes.Add(Theme.BeginBar("###Hint", at, size, 10f));
        ImGui.SetCursorScreenPos(at + new Vector2(14f, 10f));
        ImGui.PushStyleColor(ImGuiCol.Text, Theme.BarText);
        ImGui.PushTextWrapPos(14f + most + 1f);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.PopStyleColor();
        ImGui.End();
        ImGui.PopFont();
    }

    // "Plus": each tool of the space by its name, and a field that looks in the five spaces.
    private void Panel(Vector2 display, Vector4 safe, bool small, IReadOnlyList<SpaceTool> tools, IDictionary<string, Vector4> items)
    {
        if (Theme.Beside("###ToolsShade", display, _fresh))
        {
            _open = false;
            return;
        }

        var least = small ? Theme.Finger : 36f;
        var word = _search.Trim();
        var groups = Enum.GetValues<Space>().OrderBy(space => space != Current)
            .Select(space => (Space: space, Tools: tools.Where(tool => tool.Space == space && (word.Length > 0 || space == Current) && Found(tool.Name, word)).ToList()))
            .Where(group => group.Tools.Count > 0).ToList();
        var room = display.Y - safe.Y - safe.W;
        // The sheet keeps its height while a person types, so that no line moves under a finger.
        var height = small ? MathF.Min(room - 60f, Theme.Low(display) ? room - 8f : MathF.Round(room * 0.62f)) : MathF.Min(460f, room - 240f);
        var width = small ? MathF.Min(display.X - safe.X - safe.Z, 560f) : 340f;
        var at = new Vector2(MathF.Round((display.X - width) / 2f), display.Y - safe.W - height - (small ? 0f : 92f));
        items[PanelItem] = Theme.BeginBar(small ? "###ToolsSheet" : "###ToolsPanel", at, new Vector2(width, height), 16f, Theme.Bar | 0xFF000000, front: _fresh);
        ImGui.PushFont(Theme.BarFont);
        var side = small ? Theme.Finger : Theme.Pointer;
        ImGui.SetCursorScreenPos(at + new Vector2(12f, 10f));
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(12f, (side - ImGui.GetTextLineHeight()) / 2f));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 10f);
        ImGui.SetNextItemWidth(width - 24f - side - 8f);
        if (_fresh && !small)
            ImGui.SetKeyboardFocusHere();
        var enter = ImGui.InputTextWithHint("##search", texts.Get("space.search"), ref _search, 40, ImGuiInputTextFlags.EnterReturnsTrue);
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        items[SearchItem] = new Vector4(min.X, min.Y, max.X, max.Y);
        ImGui.PopStyleVar(2);
        var fresh = _fresh;
        _fresh = false;
        if (Theme.Round(CloseItem, "close", texts.Get("space.close"), new Vector2(at.X + width - 12f - side, at.Y + 10f), side, false, items))
            _open = false;

        var start = new Vector2(at.X + 6f, at.Y + side + 18f);
        ImGui.SetCursorScreenPos(start);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, Theme.ScrollBar);
        ImGui.BeginChild("Tools", new Vector2(width - 12f, at.Y + height - start.Y - 6f));
        var moved = Theme.Scroll();
        var list = ImGui.GetWindowDrawList();
        var (view, y, index, names) = (ImGui.GetWindowPos(), 0f, 0, new List<string>());
        var bottom = view.Y + ImGui.GetWindowSize().Y;
        SpaceTool? chosen = enter && word.Length > 0 ? groups.FirstOrDefault().Tools?.FirstOrDefault() : null;
        var lines = new Dictionary<string, Vector4>();
        foreach (var group in groups)
        {
            ImGui.PushFont(Theme.LabelFont);
            list.AddText(new Vector2(view.X + 12f, view.Y + y + 6f - ImGui.GetScrollY()), Theme.BarQuiet, Name(group.Space));
            ImGui.PopFont();
            y += 28f;
            foreach (var tool in group.Tools)
            {
                var place = new Vector2(view.X, view.Y + y - ImGui.GetScrollY());
                if (Theme.Line(LineItem(index), tool.Icon, tool.Name, place, new Vector2(width - 12f - ImGui.GetStyle().ScrollbarSize, least), tool.Run is null ? Theme.BarQuiet : Theme.BarText, tool.On, lines) && !moved && !fresh)
                    chosen = tool;
                if (place.Y >= view.Y && place.Y + least <= bottom)
                    items[LineItem(index)] = lines[LineItem(index)];
                names.Add(tool.Name);
                index++;
                y += least;
            }
        }

        if (groups.Count == 0)
            list.AddText(new Vector2(view.X + 12f, view.Y + 10f), Theme.BarQuiet, texts.Get("space.none"));
        ImGui.SetCursorPos(new Vector2(0f, y));
        ImGui.Dummy(new Vector2(1f, 1f));
        ImGui.EndChild();
        ImGui.PopStyleVar();
        ImGui.PopFont();
        ImGui.End();
        Listed = names;
        if (chosen is not null)
        {
            Take(chosen);
        }
    }

    // A name without its accents: a phone keyboard often gives none.
    private static bool Found(string name, string word)
        => System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(name, word, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;

    public string Name(Space space) => texts.Get(space switch
    {
        Space.Draw => "space.draw",
        Space.Assemble => "space.assemble",
        Space.Animate => "space.animate",
        Space.Check => "space.check",
        _ => "space.make",
    });

    private static string Icon(Space space) => space switch
    {
        Space.Draw => "draw",
        Space.Assemble => "assemble",
        Space.Animate => "animate",
        Space.Check => "check",
        _ => "make",
    };
}
