using System.Numerics;
using Design.Contracts;
using Design.Core.Queries;
using Client.Core.Input;
using Client.Core.Numeric;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0245 items 7 and 8 (phase P12, TASK-0558): "Set size" on the ring of a body when the selected face comes from a box or a
// cylinder, the pad of the size in effect (the diameter of a cylinder), and the note of the status line that says what an edit of
// a size changed in the overlaps. WindowDispatchTests sends the actions of the pad to a session.
[Collection(DearImGui.Collection)]
public sealed class PrimitiveSizeUiTests
{
    private static readonly Vector2 Display = new(1600, 1000);
    private static readonly LiveBody Knob = new(Guid.Parse("87000000-0000-0000-0000-000000000001"), "Union", "Knob", true);
    private static readonly Guid Collar = Guid.Parse("87000000-0000-0000-0000-000000000002");
    private static readonly FaceLine Plain = new("Face +y of Knob", true, [], Name: "Face +y");
    private static readonly FaceLine OfCollar = Plain with { Primitive = new FacePrimitive(Collar, PartSizes.Cylinder) };

    private static void Step(AppWindow ui, FaceLine? face, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, [Knob], Knob.Id, new DocumentLine("lamp.3de", null), face: face);
    }

    private static AppWindow Opened(FaceLine? face)
    {
        var ui = new AppWindow(Document.Millimetre);
        for (var i = 0; i < 3; i++)
            Step(ui, face);
        return ui;
    }

    private static void Tap(AppWindow ui, FaceLine? face, string item)
    {
        var box = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"The window has no control {item}.");
        var at = new Vector2((box.X + box.Z) / 2f, (box.Y + box.W) / 2f);
        Step(ui, face, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, face, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 50_000_000));
        Step(ui, face);
    }

    // Item 7: the pad of a box has its three sizes; the pad of a cylinder shows the diameter and sends half of it as the radius.
    [Fact]
    public void The_Pad_Starts_With_The_Size_In_Effect_And_A_Cylinder_Shows_Its_Diameter()
    {
        var box = Guid.NewGuid();
        using var ui = Opened(OfCollar);
        ui.Pieces.NumberPad.OpenSize(box, PartSizes.Box, new Dictionary<string, double> { ["sizeX"] = 10, ["sizeY"] = 20, ["sizeZ"] = 30 });
        Step(ui, OfCollar);
        Assert.Equal("Size", ui.Pieces.NumberPad.Pad!.Title);
        Assert.Equal([new PadField("Width", "10"), new PadField("Depth", "20"), new PadField("Height", "30")], ui.Pieces.NumberPad.Pad.Fields);
        foreach (var label in new[] { "Clear", "1", "2", "Apply" })
            Tap(ui, OfCollar, NumberPad.Item(label));
        Assert.Equal([new SetBoxSizeAction(box, 12, 20, 30)], ui.TakeActions());

        ui.Pieces.NumberPad.OpenSize(Collar, PartSizes.Cylinder, new Dictionary<string, double> { ["radius"] = 6, ["height"] = 5 });
        Step(ui, OfCollar);
        Assert.Equal([new PadField("Diameter", "12"), new PadField("Height", "5")], ui.Pieces.NumberPad.Pad!.Fields);
        foreach (var label in new[] { "Clear", "2", "0", "Apply" })
            Tap(ui, OfCollar, NumberPad.Item(label));
        Assert.Equal([new SetCylinderSizeAction(Collar, 10, 5)], ui.TakeActions());

        // ADR-0313: a cone has the pad of a cylinder, and a ball has its diameter only.
        ui.Pieces.NumberPad.OpenSize(Collar, PartSizes.Cone, new Dictionary<string, double> { ["radius"] = 6, ["height"] = 5 });
        Step(ui, OfCollar);
        Assert.Equal([new PadField("Diameter", "12"), new PadField("Height", "5")], ui.Pieces.NumberPad.Pad!.Fields);
        foreach (var label in new[] { "Clear", "2", "0", "Apply" })
            Tap(ui, OfCollar, NumberPad.Item(label));
        Assert.Equal([new SetConeSizeAction(Collar, 10, 5)], ui.TakeActions());

        ui.Pieces.NumberPad.OpenSize(Collar, PartSizes.Sphere, new Dictionary<string, double> { ["radius"] = 6 });
        Step(ui, OfCollar);
        Assert.Equal([new PadField("Diameter", "12")], ui.Pieces.NumberPad.Pad!.Fields);
        foreach (var label in new[] { "Clear", "2", "0", "Apply" })
            Tap(ui, OfCollar, NumberPad.Item(label));
        Assert.Equal([new SetSphereSizeAction(Collar, 10)], ui.TakeActions());

        // The text of the step of each edit.
        Assert.Equal("Diameter = 20", StepTexts.SphereSizeText(10));
        Assert.Equal("Size = 12 x 20 x 30", StepTexts.BoxSizeText(12, 20, 30));
        Assert.Equal("Diameter = 20, height = 5", StepTexts.CylinderSizeText(10, 5));
    }
}
