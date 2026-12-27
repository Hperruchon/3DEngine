using System.Numerics;
using Design.Contracts;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0222 (phase R48, TASK-0532): the control of the home screen is "Start", the net of the views has the home view, the
// view of a new document, and the home screen that "Start" opens goes back to the document. ADR-0222 names this file in its
// enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class StartAndHomeViewTests
{
    private static void Step(AppWindow ui, Vector2 display, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, display, Vector2.One, [], null, null);
    }

    private static void Tap(AppWindow ui, Vector2 display, string item)
    {
        var rectangle = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");
        var (x, y) = ((rectangle.X + rectangle.Z) / 2, (rectangle.Y + rectangle.W) / 2);
        Step(ui, display, new PointerSample(DeviceKind.Touch, 1, 3, x, y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, display, new PointerSample(DeviceKind.Touch, 1, 3, x, y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Up, 0));
        Step(ui, display);
        Step(ui, display);
    }

    // ADR-0222 item 3 and row B2.10: the page over a document has the arrow back first, and a tap gives the way back. The sheet over an
    // empty document has no document behind it, and no arrow.
    [Fact]
    public void The_Home_Screen_Of_Start_Goes_Back_To_The_Document()
    {
        var display = new Vector2(1280, 720);
        using var ui = new AppWindow(Document.Millimetre);
        ui.Pieces.StartSheet.Empty = true;
        ui.Pieces.StartSheet.Show(["bracket"], projects: true);
        Step(ui, display);
        Step(ui, display);
        Assert.Null(ui.ItemRectangle(StartSheet.BackItem));

        ui.Pieces.StartSheet.Empty = false;
        Step(ui, display);
        Step(ui, display);
        var back = ui.ItemRectangle(StartSheet.BackItem) ?? throw new InvalidOperationException("No way back.");
        var open = ui.ItemRectangle(StartSheet.OpenItem) ?? throw new InvalidOperationException("No Open project.");
        Assert.True(back.W <= open.Y, $"The way back {back} is not above Open project {open}.");
        Assert.True(back.W - back.Y >= Theme.Pointer, $"The way back is {back.W - back.Y} pixels high.");

        ui.TakeActions();
        Tap(ui, display, StartSheet.BackItem);
        Assert.Equal([new CloseHomeAction()], ui.TakeActions());
    }
}
