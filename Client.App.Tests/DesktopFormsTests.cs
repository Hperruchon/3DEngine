using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Client.Core.Sketching;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// The findings of the desktop in the codebase review of 2026-10-30 (TASK-0118): V46 a pad that
// shows a stale value, V47 an Enter in the frame where the scope of a pad changes, V48 one mesh for
// each body and frame, V49 a pixel of a large magnitude, and V50 the fault text in the panel.
[Collection(DearImGui.Collection)]
public sealed class DesktopFormsTests
{
    private static readonly Vector2 Display = new(1280, 720);
    private static readonly Guid SketchId = Guid.Parse("50000000-0000-0000-0000-000000000000");
    private static readonly Guid A = Guid.Parse("a0000000-0000-0000-0000-000000000000");

    private static SketchInfo Sketch(double ax, double ay) => new(SketchId, Datums.XY.Id, null, [new(SketchId, 0, 0), new(A, ax, ay)], [], [], [], [], true, 2);

    private static SketchPanel Selected(double ax, double ay, SketchToolKind tool = SketchToolKind.Select)
        => new([Sketch(ax, ay)], Sketch(ax, ay), tool, false, [A], null);

    private static void Step(AppWindow ui, SketchPanel? panel, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, [], null, null, null, panel);
    }

    private static AppWindow Opened(SketchPanel panel)
    {
        var ui = new AppWindow(Design.Contracts.Document.Millimetre);
        Step(ui, panel);
        Step(ui, panel);
        return ui;
    }

    private static void Tap(AppWindow ui, string item, SketchPanel panel)
    {
        var rectangle = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"The user interface has no control {item}.");
        var (x, y) = ((rectangle.X + rectangle.Z) / 2, (rectangle.Y + rectangle.W) / 2);
        Step(ui, panel, new PointerSample(DeviceKind.Touch, 1, 3, x, y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, panel, new PointerSample(DeviceKind.Touch, 1, 3, x, y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Up, 0));
        Step(ui, panel);
        Step(ui, panel);
    }

    // V46: the pad Move point closes when the point that it shows moves, and stays open when the
    // point stays.
    [Fact]
    public void A_Pad_Closes_When_A_Value_That_It_Shows_Changes()
    {
        using var ui = Opened(Selected(3, 4));
        Tap(ui, SketchControls.Item(SketchControls.MovePointLabel), Selected(3, 4));
        Assert.Equal(SketchControls.MovePointLabel, ui.Pieces.NumberPad.Pad?.Title);

        Step(ui, Selected(3, 4));
        Assert.NotNull(ui.Pieces.NumberPad.Pad);

        Step(ui, Selected(7, 8));
        Assert.Null(ui.Pieces.NumberPad.Pad);
    }

    // V47: the control: an Enter in a frame with the same scope applies the pad.
    [Fact]
    public void An_Enter_In_The_Frame_Of_The_Same_Scope_Applies_The_Pad()
    {
        var open = new SketchPanel([Sketch(3, 4)], Sketch(3, 4), SketchToolKind.Line, true, [], null);
        using var ui = Opened(open);
        ui.Pieces.NumberPad.OpenNextPoint(chainOpen: true);
        Step(ui, open);
        ui.TakeActions();

        Step(ui, open, new KeySample(InputKey.Enter, true, KeyModifiers.None, 0));

        Assert.Contains(ui.TakeActions(), action => action is NextPointAction);
    }

    private static Guid Output(CommandResult result, string name)
        => result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");
}
