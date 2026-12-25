using System.Numerics;
using Design.Contracts;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0119 (phase R18e, TASK-0346): "Edit sketch" of a body that a sketch made. ADR-0119 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class RingToolsTests
{
    private static readonly Vector2 Landscape = new(1440, 900);
    private static readonly Guid Body = Guid.Parse("64000000-0000-0000-0000-000000000000");
    private static readonly Guid SketchStep = Guid.Parse("64000000-0000-0000-0000-000000000001");
    private static readonly LiveBody Extrude = new(Body, "Extrude", "Bracket", true);
    private static readonly LiveBody Box = new(Body, "Box", "Block", true);

    private static readonly IReadOnlyList<HistoryStep> Made =
    [
        new(Body, "Extrude", "Bracket", "correct", null, HistoryTap.None),
        new(SketchStep, "CreateSketch", "Plate on XY", "correct", null, HistoryTap.EditSketch, MadeFrom: true),
    ];

    private static void Step(WindowUi ui, Vector2 display, LiveBody body, IReadOnlyList<HistoryStep>? history)
    {
        ui.Frame(1f / 60f, display, Vector2.One, [body], body.Id, null, history: history);
    }

    // Item 1: the command line holds "Edit sketch" for a body that a sketch made, and its run opens that sketch.
    [Fact]
    public void Edit_Sketch_Is_A_Command_For_A_Body_That_A_Sketch_Made()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        Step(ui, Landscape, Box, [Made[0]]);
        Assert.DoesNotContain(WindowUi.EditSketchLabel, ui.Commands([Box], Body).Select(command => command.Name));
        Step(ui, Landscape, Extrude, Made);
        var edit = Assert.Single(ui.Commands([Extrude], Body), command => command.Name == WindowUi.EditSketchLabel);
        ui.TakeActions();
        edit.Run();
        Assert.Equal([new EditSketchAction(SketchStep)], ui.TakeActions());
    }
}
