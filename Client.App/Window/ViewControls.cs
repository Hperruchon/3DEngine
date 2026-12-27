using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.7 (TASK-0672, screens.md 2.2 and register C48, C49): what the scene shows, from where the person looks, and the settings. A PC has
// a control for each; a phone and a small window have them in one menu.
internal sealed class ViewControls(WindowTexts texts)
{
    public const string MoreItem = "More";
    public const string ViewsItem = "Views";
    public const string SettingsItem = "Settings";

    // The least width of a window that has a control for each thing.
    private const float WideFrom = 1280f;

    private enum List
    {
        None,
        More,
        Views,
        Settings,
    }

    // A control: its command, its item for a test, its icon and its text.
    private static readonly (string Command, string Item, string Icon, string Text)[] Shows =
    [
        ("dimensions", "Dimensions", "sizes", "view.sizes"),
        ("joints", "Joints", "joints", "view.joints"),
        ("focus", "Focus", "alone", "view.alone"),
        ("frame", "Frame", "frame", "view.frame"),
        ("colours", "Colours", "palette", "view.colours"),
    ];

    private static readonly (string Command, string Icon, string Text)[] Looks =
    [
        ("home-view", "shape", "view.home"),
        ("top-view", "plane", "view.top"),
        ("front-view", "plane", "view.front"),
        ("right-view", "plane", "view.right"),
        ("back-view", "plane", "view.behind"),
        ("left-view", "plane", "view.left"),
        ("bottom-view", "plane", "view.bottom"),
        ("lines", "lines", "view.lines"),
        ("hidden-too", "hide", "view.hidden-too"),
        ("section", "cut", "view.section"),
        ("section-plane", "turn", "view.section-plane"),
        ("section-offset", "sizes", "view.section-offset"),
        ("section-flip", "undo", "view.section-flip"),
        ("camera-light", "light", "view.camera-light"),
    ];

    private static readonly (string Command, string Icon, string Text)[] Settings =
    [
        ("ring-only", "more", "view.ring-only"),
    ];

    // The text of a control of the view, or null for another command.
    public static string? TextOf(string key)
    {
        foreach (var (command, _, _, text) in Shows)
        {
            if (command == key)
                return text;
        }

        foreach (var (command, _, text) in Looks)
        {
            if (command == key)
                return text;
        }

        // The gate of the texts reads one table for each loop.
        foreach (var (command, _, text) in Settings)
        {
            if (command == key)
                return text;
        }

        return null;
    }

    private readonly List<Vector4> _boxes = [];
    private List _list;
    private bool _fresh;
    private float _hintLeft;
    private string _hint = "hint.alone";

    public bool MenuOpen => _list != List.None;

    // For a test: the names of the open menu.
    public IReadOnlyList<string> Listed { get; private set; } = [];

    public bool HintShown => _hintLeft > 0f;

    public static string LineItem(string command) => $"Menu {command}";

    // The width of the controls at the right of "Rétablir".
    public static float Right(Vector2 display) => Theme.Small(display) ? Theme.Finger : 14f + 4f + ((display.X >= WideFrom ? 1 : 2) * Theme.Pointer);

    public void Close() => _list = List.None;

    // Row B2.8: Shift and F open the views.
    public void OpenViews() => Open(List.Views);

    public bool Covers(double x, double y) => MenuOpen || _boxes.Any(box => Theme.Within(box, x, y));

    public void Hide()
    {
        _boxes.Clear();
        _list = List.None;
    }

    // The result is true for a press on "Pièces" of the menu of a phone.
    public bool Draw(BarsState state, IReadOnlyDictionary<string, Action> run, IReadOnlyCollection<string> on, bool parts, IDictionary<string, Vector4> items)
    {
        _boxes.Clear();
        var (display, safe, small) = (state.Display, state.Safe, Theme.Small(state.Display));
        var side = small ? Theme.Finger : Theme.Pointer;
        if (small)
        {
            var at = new Vector2(display.X - safe.Z - side, safe.Y + 2f);
            _boxes.Add(Theme.BeginBar("###More", at, new Vector2(side, side), 0f, 0));
            if (Theme.Round(MoreItem, "more", texts.Get("view.more"), at, side, MenuOpen, items))
                Open(List.More);
            ImGui.End();
        }
        else
        {
            var wide = display.X >= WideFrom;
            var size = new Vector2(((wide ? 1 : 2) * side) + 4f, 46f);
            var at = new Vector2(display.X - safe.Z - 14f - size.X, safe.Y + 8f);
            _boxes.Add(Theme.BeginBar("###Settings", at, size, 0f, 0));
            Theme.Ground(at, size, false, true);
            var next = at + new Vector2(0f, 4f);
            if (!wide)
            {
                if (Theme.Round(MoreItem, "more", texts.Get("view.more"), next, side, _list is List.More or List.Views, items))
                    Open(List.More);
                next.X += side;
            }

            if (Theme.Round(SettingsItem, "settings", texts.Get("view.settings"), next, side, _list == List.Settings, items))
                Open(List.Settings);
            ImGui.End();
            if (wide)
                Controls(state, run, on, at.X - (2f * side) - 8f, items);
        }

        Hint(state, small);
        return MenuOpen && Menu(state, small, run, on, parts, items);
    }

    // The controls left of "Annuler", which end at End.
    private void Controls(BarsState state, IReadOnlyDictionary<string, Action> run, IReadOnlyCollection<string> on, float end, IDictionary<string, Vector4> items)
    {
        const float Side = Theme.Pointer;
        var size = new Vector2(((Shows.Length + 1) * Side) + 4f, 46f);
        var at = new Vector2(end - size.X, state.Safe.Y + 8f);
        _boxes.Add(Theme.BeginBar("###Shows", at, size, 0f, 0));
        Theme.Ground(at, size, true, false);
        var next = at + new Vector2(4f, 4f);
        foreach (var (command, item, icon, text) in Shows)
        {
            if (Theme.Round(item, icon, Text(command, text, on), next, Side, run.ContainsKey(command) && on.Contains(command), items, !run.ContainsKey(command)))
                Do(command, run, state);
            next.X += Side;
        }

        if (Theme.Round(ViewsItem, "views", texts.Get("view.views"), next, Side, _list == List.Views, items))
            Open(List.Views);
        ImGui.End();
    }

    // Row B2.9: the commands of the file, because a press on the name opens « Bilan ».
    private IEnumerable<Theme.MenuLine> FilesOf(IReadOnlyDictionary<string, Action> run)
        => FileCommands.Lines.Where(line => run.ContainsKey(line.Command)).Select(line => new Theme.MenuLine(line.Command, line.Icon, texts.Get(FileCommands.TextOf(line.Command)!), false));

    private void Open(List list) => (_list, _fresh) = (list, true);

    private string Text(string command, string text, IReadOnlyCollection<string> on) => texts.Get(command == "focus" && on.Contains(command) ? "view.all" : text);

    private void Do(string command, IReadOnlyDictionary<string, Action> run, BarsState state)
    {
        if (run.TryGetValue(command, out var act))
            act();
        else
            (_hint, _hintLeft) = (state.Sketching ? "hint.finish" : state.Bodies.Count == 0 ? "hint.make" : command == "focus" ? "hint.alone" : "hint.wait", 4f);
    }

    private bool Menu(BarsState state, bool small, IReadOnlyDictionary<string, Action> run, IReadOnlyCollection<string> on, bool parts, IDictionary<string, Vector4> items)
    {
        const string ToViews = "views";
        const string ToSettings = "settings";
        const string ToParts = "parts";
        var lines = new List<Theme.MenuLine>();
        if (_list == List.More)
        {
            if (small)
                lines.Add(new(ToParts, "parts", texts.Get("bar.parts"), parts));
            lines.AddRange(Shows.Select(line => new Theme.MenuLine(line.Command, line.Icon, Text(line.Command, line.Text, on), run.ContainsKey(line.Command) && on.Contains(line.Command), !run.ContainsKey(line.Command))));
            // Before « Couleurs », so a phone on its side shows « Vues » with no scroll.
            lines.Insert(lines.Count - 1, new(ToViews, "views", texts.Get("view.views"), false));
            if (small)
                lines.Add(new("history", "undo", texts.Get("bar.history"), on.Contains("history")));
            if (small && Settings.Any(line => run.ContainsKey(line.Command)))
                lines.Add(new(ToSettings, "settings", texts.Get("view.settings"), false));
            if (small)
                lines.AddRange(FilesOf(run));
        }
        else
        {
            foreach (var (command, icon, text) in _list == List.Views ? Looks : Settings)
            {
                if (run.ContainsKey(command))
                    lines.Add(new(command, icon, texts.Get(text), on.Contains(command)));
            }

            if (!small && _list == List.Settings)
                lines.AddRange(FilesOf(run));
        }

        var fresh = _fresh;
        _fresh = false;
        Listed = [.. lines.Select(line => line.Name)];
        var (display, safe) = (state.Display, state.Safe);
        const float Width = 280f;
        var top = safe.Y + (small ? 54f : 58f);
        var right = display.X - safe.Z - (small ? 6f : 14f);
        if (!small && _list == List.Views && items.TryGetValue(ViewsItem, out var under))
            right = MathF.Min(right, under.Z + (Width / 2f));
        var chosen = Theme.Menu("###ViewMenu", new Vector2(right - Width, top), Width, display.Y - safe.W - top - 8f, small ? Theme.Finger : 36f,
            [.. lines.Select(line => line with { Item = LineItem(line.Item) })], display, fresh, items);
        if (chosen == -1)
            return false;
        _list = List.None;
        if (chosen < 0)
            return false;
        var command2 = lines[chosen].Item;
        if (command2 == ToViews)
            Open(List.Views);
        else if (command2 == ToSettings)
            Open(List.Settings);
        else
            Do(command2, run, state);
        return command2 == ToParts;
    }

    // A control that cannot act says what it waits for.
    private void Hint(BarsState state, bool small)
    {
        _hintLeft = MathF.Max(0f, _hintLeft - ImGui.GetIO().DeltaTime);
        if (!HintShown)
            return;
        ImGui.PushFont(Theme.BarFont);
        var text = texts.Get(_hint);
        var size = ImGui.CalcTextSize(text) + new Vector2(28f, 20f);
        var at = new Vector2(MathF.Round((state.Display.X - size.X) / 2f), state.Safe.Y + (small ? 60f : 68f));
        Theme.BeginBar("###ViewHint", at, size, 10f);
        ImGui.GetWindowDrawList().AddText(at + new Vector2(14f, 10f), Theme.BarText, text);
        ImGui.End();
        ImGui.PopFont();
    }
}
