using System.Numerics;
using Client.Core.Input;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// The panel of the desktop with the library and no GPU (ADR-0027 items 4 to 8, TASK-0084): a
// tap and a click give the same action, typed text reaches the text field, a gesture over the
// panel does not move the camera, and each control is large enough for a finger. These tests
// live here because only this verifier may reference the host; they run on each runner.
//
// Dear ImGui spreads a press and a release of one frame over later frames, so a tap here is a
// frame with the press, a frame with the release, and two frames with no sample.
[Collection(DearImGui.Collection)]
public class AppWindowTests
{
    private static readonly Vector2 Display = new(720, 1280);

    private static readonly LiveBody[] Bodies =
    [
        new(Guid.Parse("11111111-0000-0000-0000-000000000000"), "Box", null, true),
        new(Guid.Parse("22222222-0000-0000-0000-000000000000"), "Solid", null, true),
        .. Enumerable.Range(1, 6).Select(i => new LiveBody(Guid.Parse($"cccccccc-0000-0000-0000-{i:D12}"), "Cone", null, true)),
    ];

    private static IReadOnlyList<InputSample> Step(AppWindow ui, params InputSample[] frame) => StepWith(ui, null, frame);

    // One frame with this selection (ADR-0029 item 7).
    private static IReadOnlyList<InputSample> StepWith(AppWindow ui, Guid? selection, params InputSample[] frame)
        => StepOf(ui, Bodies, selection, frame);

    private static IReadOnlyList<InputSample> StepOf(AppWindow ui, IReadOnlyList<LiveBody> bodies, Guid? selection, params InputSample[] frame)
    {
        var intents = ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, bodies, selection);
        return intents;
    }

    // Three frames, so that the window has its layout and its rectangles.
    private static AppWindow Opened()
    {
        var ui = new AppWindow(Design.Contracts.Document.Millimetre);
        Step(ui);
        Step(ui);
        Step(ui);
        return ui;
    }

    private static PointerSample Pointer(DeviceKind kind, (double X, double Y) at, PointerPhase phase)
        => new(kind, 1, kind == DeviceKind.Mouse ? 0UL : 3UL, at.X, at.Y, 1,
            kind == DeviceKind.Mouse ? PointerButtons.Left : PointerButtons.None, KeyModifiers.None, phase, 0);

    private static (double X, double Y) Centre(AppWindow ui, string label)
    {
        var rectangle = ui.ItemRectangle(label) ?? throw new InvalidOperationException($"The panel has no control {label}.");
        return ((rectangle.X + rectangle.Z) / 2, (rectangle.Y + rectangle.W) / 2);
    }

    private static void Tap(AppWindow ui, DeviceKind kind, (double X, double Y) at, Guid? selection = null)
    {
        StepWith(ui, selection, Pointer(kind, at, PointerPhase.Down));
        StepWith(ui, selection, Pointer(kind, at, PointerPhase.Up));
        StepWith(ui, selection);
        StepWith(ui, selection);
    }

    // The focus of ImGui takes the field in a frame after the request, and the field is active in the frame after that.
    private static void Rename(AppWindow ui, string text, Guid selection)
    {
        Tap(ui, DeviceKind.Touch, Centre(ui, PartFold.TitleItem), selection);
        StepWith(ui, selection);
        if (text.Length > 0)
            StepWith(ui, selection, new TextSample(text, 0));
        StepWith(ui, selection, new KeySample(InputKey.Enter, true, KeyModifiers.None, 0));
        StepWith(ui, selection, new KeySample(InputKey.Enter, false, KeyModifiers.None, 0));
        StepWith(ui, selection);
    }

    // Finding V26: a name typed for one body and a click on another body gives no rename of the second body with the
    // typed name.
    [Fact]
    public void A_Name_Typed_For_One_Body_Renames_That_Body_And_Not_The_Body_That_A_Click_Selects()
    {
        using var ui = Opened();
        var first = Bodies[0].Id;
        var second = Bodies[1].Id;
        StepWith(ui, first);
        StepWith(ui, first);
        Tap(ui, DeviceKind.Touch, Centre(ui, PartFold.TitleItem), first);
        StepWith(ui, first);
        StepWith(ui, first, new TextSample("X", 0));
        StepWith(ui, first);

        Tap(ui, DeviceKind.Mouse, (360, 300), first);
        Assert.Null(ui.ItemRectangle(PartFold.RenameItem));
        StepWith(ui, second);
        StepWith(ui, second);
        Rename(ui, string.Empty, second);

        Assert.Equal([new RenameBodyAction(first, "X"), new RenameBodyAction(second, string.Empty)], ui.TakeActions());
    }
}
