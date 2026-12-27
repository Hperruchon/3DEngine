using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using System.Numerics;

namespace Client.App.Tests;

// Row B2.7 (TASK-0672): a hand for the tests that use the bars of the window. A press is a frame with the press, a frame with
// the release, and two frames with no sample.
internal static class BarHand
{
    // True for a control of a piece of the window, false for a control of an old part.
    public static bool Holds(string item) => Items.Contains(item) || new[] { "Tool", "Menu ", "File ", "Part ", "Parts ", "Document message", "Command", "Proposal:", "Preview:" }.Any(start => item.StartsWith(start, StringComparison.Ordinal));

    // The controls of the bars that lie on the scene.
    public static readonly string[] Items =
    [
        TopBar.BackItem, TopBar.PartsItem, TopBar.NameItem, TopBar.UndoItem, TopBar.RedoItem, "Dimensions", "Joints", "Focus", "Frame", "Colours",
        ViewControls.ViewsItem, ViewControls.MoreItem, ViewControls.SettingsItem, HiddenChip.BackItem, .. Enum.GetValues<Space>().Select(SpaceBar.SpaceItem),
    ];

    public static void Press(AppWindow ui, string item, Action<InputSample[]> step, DeviceKind kind = DeviceKind.Mouse)
    {
        var box = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"The window has no control {item}.");
        var at = new Vector2((box.X + box.Z) / 2f, (box.Y + box.W) / 2f);
        foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
            step([new PointerSample(kind, 1, kind == DeviceKind.Mouse ? 0UL : 3UL, at.X, at.Y, 1, kind == DeviceKind.Mouse ? PointerButtons.Left : PointerButtons.None, KeyModifiers.None, phase, 0)]);
        step([]);
        step([]);
    }

    // A tool of a space: its slot in the bar, or its line in "Plus" when it has no slot.
    public static void Tool(AppWindow ui, Space space, string key, Action<InputSample[]> step, DeviceKind kind = DeviceKind.Mouse)
    {
        if (ui.Pieces.SpaceBar.Current != space)
            Press(ui, SpaceBar.SpaceItem(space), step, kind);
        if (ui.ItemRectangle(SpaceBar.ToolItem(key)) is not null)
        {
            Press(ui, SpaceBar.ToolItem(key), step, kind);
            return;
        }

        Press(ui, SpaceBar.MoreItem, step, kind);
        var name = WindowTexts.Of(System.Globalization.CultureInfo.CurrentUICulture).Get("tool." + key);
        var index = ui.Pieces.SpaceBar.Listed.ToList().IndexOf(name);
        // A small list hides its last lines, so the wheel brings the line.
        for (var turn = 0; turn < 30 && index >= 0 && ui.ItemRectangle(SpaceBar.LineItem(index)) is null; turn++)
        {
            var on = Enumerable.Range(0, index).Select(line => ui.ItemRectangle(SpaceBar.LineItem(line))).First(box => box is not null)!.Value;
            step([new PointerSample(DeviceKind.Mouse, 1, 0, on.X + 20f, on.Y + 10f, 0, PointerButtons.None, KeyModifiers.None, PointerPhase.Move, 1), new WheelSample(-1, 1)]);
            step([]);
            step([]);
        }

        Press(ui, SpaceBar.LineItem(index), step, kind);
    }

    // A control of the view: a control of its own on a wide display, a line of the menu on each other one.
    public static void View(AppWindow ui, string item, Action<InputSample[]> step, DeviceKind kind = DeviceKind.Mouse)
    {
        if (ui.ItemRectangle(item) is null)
        {
            Press(ui, ViewControls.MoreItem, step, kind);
            item = ViewControls.LineItem(item.ToLowerInvariant());
        }

        Press(ui, item, step, kind);
    }
}
