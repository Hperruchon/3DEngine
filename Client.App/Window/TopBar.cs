using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.7 (TASK-0672, screens.md 2.2): the way back, the parts, the name of the file with its state and its menu, and "Annuler" and
// "Rétablir". A state never says that a design is good.
internal sealed class TopBar(WindowTexts texts)
{
    // The room that the bar takes from the scene.
    public const float WideRoom = 64f;
    public const float SmallRoom = 52f;

    public const string BackItem = "Start";
    public const string PartsItem = "Parts";
    public const string NameItem = "Title";
    public const string UndoItem = "Undo";
    public const string RedoItem = "Redo";

    // The lines of the menu of the name: the command, its icon and its text.
    private static readonly (string Command, string Icon)[] FileLines = [("open-project", "open"), ("save", "save"), ("save-as", "save")];

    private readonly List<Vector4> _boxes = [];
    private bool _open, _fresh;

    public bool MenuOpen => _open;

    // For a test: the name and the state as they drew last.
    public (string Name, string State) Shown { get; private set; }

    public static string LineItem(string command) => $"File {command}";

    public void Close() => _open = false;

    public bool Covers(double x, double y) => _open || _boxes.Any(box => Theme.Within(box, x, y));

    public void Hide()
    {
        _boxes.Clear();
        _open = false;
    }

    // End is the left side of the names of the spaces on a PC. Right is the room of the controls at the right of "Rétablir". The result is
    // true for a press on "Pièces".
    public bool Draw(BarsState state, IReadOnlyDictionary<string, Action> run, float end, float right, bool parts, IDictionary<string, Vector4> items)
    {
        _boxes.Clear();
        var (display, safe, small) = (state.Display, state.Safe, Theme.Small(state.Display));
        var side = small ? Theme.Finger : Theme.Pointer;
        var pressed = false;
        var states = States(state);
        var after = display.X - safe.Z - right;
        if (small)
        {
            _boxes.Add(Theme.BeginBar("###Top", Vector2.Zero, new Vector2(display.X, safe.Y + SmallRoom), 0f));
            var at = new Vector2(safe.X, safe.Y + 2f);
            Press("back", BackItem, "bar.back", "start", at, side, run, items);
            Name(state, states, at + new Vector2(side + 4f, 0f), after - (2f * side) - at.X - side - 8f, side, run, items);
            Press("undo", UndoItem, "bar.undo", "undo", at with { X = after - (2f * side) }, side, run, items);
            Press("redo", RedoItem, "bar.redo", "redo", at with { X = after - side }, side, run, items);
            ImGui.End();
        }
        else
        {
            var at = new Vector2(safe.X + 14f, safe.Y + 8f);
            var room = end - 12f - at.X;
            var words = room >= 330f;
            ImGui.PushFont(Theme.BarFont);
            var wide = words ? ImGui.CalcTextSize(texts.Get("bar.parts")).X + 54f : side;
            ImGui.PopFont();
            var name = MathF.Min(room - side - wide - 24f, NameWidth(state, states));
            var size = new Vector2(side + wide + name + 24f, 46f);
            _boxes.Add(Theme.BeginBar("###Top", at, size, 12f));
            Press("back", BackItem, "bar.back", "start", at + new Vector2(4f, 4f), side, run, items);
            var next = at + new Vector2(side + 8f, 4f);
            if (!words)
                pressed = Theme.Round(PartsItem, "parts", texts.Get("bar.parts"), next, side, parts, items);
            else
                pressed = Theme.Line(PartsItem, "parts", texts.Get("bar.parts"), next, new Vector2(wide, side), parts ? Theme.Accent : Theme.BarText, false, items);
            Name(state, states, next + new Vector2(wide + 8f, 0f), name, side, run, items);
            ImGui.End();

            size = new Vector2((2f * side) + 8f, 46f);
            at = new Vector2(after - size.X, safe.Y + 8f);
            _boxes.Add(Theme.BeginBar("###Steps", at, size, 0f, 0));
            Theme.Ground(at, size, false, false);
            Press("undo", UndoItem, "bar.undo", "undo", at + new Vector2(4f, 4f), side, run, items);
            Press("redo", RedoItem, "bar.redo", "redo", at + new Vector2(4f + side, 4f), side, run, items);
            ImGui.End();
        }

        Message(state, small, items);
        if (_open)
            Menu(state, small, run, items);
        return pressed;
    }

    private void Press(string icon, string item, string text, string command, Vector2 at, float side, IReadOnlyDictionary<string, Action> run, IDictionary<string, Vector4> items)
    {
        if (Theme.Round(item, icon, texts.Get(text), at, side, false, items) && run.TryGetValue(command, out var act))
            act();
    }

    private string NameOf(BarsState state) => state.Document?.FileName ?? texts.Get("bar.no-name");

    // The state of the design in few words. First what does not hold, then what is not known. No word says that a design is good.
    private List<(string Text, bool Red)> States(BarsState state)
    {
        var states = new List<(string Text, bool Red)>();
        void Count(int count, string one, string more)
        {
            if (count > 0)
                states.Add((count == 1 ? texts.Get(one) : WindowTexts.Say(more, count), true));
        }

        Count(state.Bodies.Count(body => body.Fault is not null), "state.failed-one", "state.failed");
        Count(state.Status.Overlaps ?? 0, "state.overlap-one", "state.overlaps");
        Count(state.Refused, "state.refused-one", "state.refused");
        if (state.Status.Overlaps is null)
            states.Add((texts.Get("state.not-checked"), false));
        if (state.NotVerified > 0)
            states.Add((state.NotVerified == 1 ? texts.Get("state.not-verified-one") : WindowTexts.Say("state.not-verified", state.NotVerified), false));
        if (state.Status.Saved == false)
            states.Add((texts.Get("state.not-saved"), false));
        if (state.Status.Change is { } change)
            states.Add((change, false));
        return states;
    }

    private float NameWidth(BarsState state, List<(string Text, bool Red)> states)
    {
        ImGui.PushFont(Theme.BarFont);
        var name = ImGui.CalcTextSize(NameOf(state)).X;
        ImGui.PopFont();
        ImGui.PushFont(Theme.LabelFont);
        var line = ImGui.CalcTextSize(string.Join(" · ", states.Select(part => part.Text))).X;
        ImGui.PopFont();
        return MathF.Max(MathF.Max(name, line) + 20f, 90f);
    }

    // The name of the file, and under it the state: first what does not hold, in red.
    private void Name(BarsState state, List<(string Text, bool Red)> states, Vector2 at, float width, float side, IReadOnlyDictionary<string, Action> run, IDictionary<string, Vector4> items)
    {
        if (Theme.Press(NameItem, at, new Vector2(width, side), items) && FileLines.Any(line => run.ContainsKey(line.Command)))
            (_open, _fresh) = (true, true);
        var list = ImGui.GetWindowDrawList();
        var two = states.Count > 0;
        ImGui.PushFont(Theme.BarFont);
        var name = Theme.Fit(NameOf(state), width - 16f);
        var height = ImGui.GetTextLineHeight();
        var top = at.Y + MathF.Round((side - height - (two ? Theme.LabelSize : 0f)) / 2f);
        list.AddText(new Vector2(at.X + 8f, top), Theme.BarText, name);
        ImGui.PopFont();
        ImGui.PushFont(Theme.LabelFont);
        var (x, shown) = (at.X + 8f, new List<string>());
        foreach (var (part, red) in states)
        {
            var text = shown.Count == 0 ? part : " · " + part;
            var fit = Theme.Fit(text, at.X + width - 8f - x);
            // A part after the first one shows complete, or not at all.
            if (shown.Count > 0 && fit != text)
                break;
            list.AddText(new Vector2(x, top + height - 1f), red ? Theme.BarRed : Theme.BarQuiet, fit);
            x += ImGui.CalcTextSize(fit).X;
            shown.Add(fit);
        }

        ImGui.PopFont();
        Shown = (name, string.Concat(shown));
    }

    private void Menu(BarsState state, bool small, IReadOnlyDictionary<string, Action> run, IDictionary<string, Vector4> items)
    {
        var lines = FileLines.Where(line => run.ContainsKey(line.Command)).ToList();
        var name = items[NameItem];
        var fresh = _fresh;
        _fresh = false;
        var top = small ? state.Safe.Y + 54f : state.Safe.Y + 58f;
        var chosen = Theme.Menu("###FileMenu", new Vector2(name.X, top), 260f, state.Display.Y - top - 8f, small ? Theme.Finger : 36f,
            [.. lines.Select(line => new Theme.MenuLine(LineItem(line.Command), line.Icon, texts.Get(line.Command switch { "open-project" => "bar.open", "save" => "bar.save", _ => "bar.save-as" }), false))], state.Display, fresh, items);
        if (chosen == -1)
            return;
        _open = false;
        if (chosen >= 0)
            run[lines[chosen].Command]();
    }

    // A message of the file, such as a save that failed, under the bar.
    private void Message(BarsState state, bool small, IDictionary<string, Vector4> items)
    {
        if (state.Document?.Message is not { } text)
            return;
        ImGui.PushFont(Theme.BarFont);
        var most = MathF.Min(state.Display.X - state.Safe.X - state.Safe.Z - 24f, 640f) - 28f;
        var size = ImGui.CalcTextSize(text, false, most) + new Vector2(28f, 16f);
        var at = new Vector2(MathF.Round((state.Display.X - size.X) / 2f), state.Safe.Y + (small ? SmallRoom + 6f : WideRoom));
        var box = Theme.BeginBar("###Message of the file", at, size, 10f);
        _boxes.Add(box);
        items["Document message"] = box;
        ImGui.SetCursorScreenPos(at + new Vector2(14f, 8f));
        ImGui.PushStyleColor(ImGuiCol.Text, Theme.BarText);
        ImGui.PushTextWrapPos(14f + most + 1f);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.PopStyleColor();
        ImGui.End();
        ImGui.PopFont();
    }
}
