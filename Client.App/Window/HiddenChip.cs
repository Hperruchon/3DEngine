using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.8 (TASK-0673, screens.md 2.2, "Pièces cachées"): a line under the top bar while a part is hidden or alone, with the way back.
internal sealed class HiddenChip(WindowTexts texts)
{
    public const string BackItem = "Hidden back";

    private Vector4 _box;

    // For a test, and for the hints of the top: the words of the line, or null with no line.
    public string? Shown { get; private set; }

    public Vector4? Box => Shown is null ? null : _box;

    public bool Covers(double x, double y) => Shown is not null && Theme.Within(_box, x, y);

    public void Hide() => Shown = null;

    public void Draw(BarsState state, IReadOnlyDictionary<string, Action> run, IDictionary<string, Vector4> items)
    {
        var alone = state.Focus is { } focus ? state.Bodies.FirstOrDefault(body => body.Id == focus) : null;
        var hidden = state.Bodies.Count(body => !body.Visible);
        Shown = state.Page ? null
            : alone is not null ? WindowTexts.Say("hidden.alone", alone.Label)
            : hidden == 0 ? null : hidden == 1 ? texts.Get("hidden.one") : WindowTexts.Say("hidden.more", hidden);
        if (Shown is null)
            return;

        var small = Theme.Small(state.Display);
        var back = texts.Get(alone is null ? "tool.show-all" : "hidden.back");
        ImGui.PushFont(Theme.BarFont);
        var height = small ? Theme.Finger : Theme.Pointer;
        var wide = ImGui.CalcTextSize(back).X + 24f;
        var said = Theme.Fit(Shown, state.Display.X - state.Safe.X - state.Safe.Z - wide - 40f);
        var size = new Vector2(ImGui.CalcTextSize(said).X + 14f + wide, height);
        var at = new Vector2(MathF.Round((state.Display.X - size.X) / 2f), state.Safe.Y + (small ? 58f : 62f));
        _box = Theme.BeginBar("###Hidden", at, size, 10f);
        var y = at.Y + ((height - ImGui.GetTextLineHeight()) / 2f);
        var list = ImGui.GetWindowDrawList();
        list.AddText(new Vector2(at.X + 14f, y), Theme.BarQuiet, said);
        var pressed = Theme.Press(BackItem, new Vector2(at.X + size.X - wide, at.Y), new Vector2(wide, height), items);
        list.AddText(new Vector2(at.X + size.X - wide + 12f, y), Theme.Accent, back);
        ImGui.End();
        ImGui.PopFont();
        if (pressed && run.TryGetValue(alone is null ? "show-all" : "focus", out var act))
            act();
    }
}
