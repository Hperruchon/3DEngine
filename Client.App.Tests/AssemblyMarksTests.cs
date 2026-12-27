using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.App;
using Client.App.Ui;
using Client.Desktop;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0802 (row P0.289, TASK-1604): the piece that draws the marks of the assembly, with the screw of ScrewMarksTests.
[Collection(DearImGui.Collection)]
public sealed class AssemblyMarksTests
{
    // ADR-0257 item 2: the window draws the lines with the marks of the constraints.
    [Fact]
    public async Task The_Window_Draws_The_Lines_Of_The_Screws()
    {
        LiveBody[] bodies = [new(Guid.NewGuid(), "Box", "Plate", true)];
        var screws = await ScrewMarksTests.Screws(ScrewRecord.ButtonHead);
        using var ui = new AppWindow(Document.Millimetre);
        var lines = ScrewMarks.Layout(ScrewMarksTests.Seen(), 1280, 720, screws);
        for (var i = 0; i < 3; i++)
        {
            ui.Pieces.AssemblyMarks.ShowScrews(lines);
            ui.Frame(1f / 60f, new Vector2(1280, 720), Vector2.One, bodies, null, null);
        }

        Assert.True(ui.Pieces.AssemblyMarks.Shown);
        Assert.Equal(lines.Count, ui.Pieces.AssemblyMarks.ScrewLinesDrawn);

        // Item 2: the control of the joints hides the lines.
        void Step(params InputSample[] frame)
        {
            ui.Route(frame);
            ui.Pieces.AssemblyMarks.ShowScrews(lines);
            ui.Frame(1f / 60f, new Vector2(1280, 720), Vector2.One, bodies, null, null);
        }

        BarHand.View(ui, "Joints", Step);
        Assert.False(ui.Pieces.AssemblyMarks.Shown);
        Assert.Equal(0, ui.Pieces.AssemblyMarks.ScrewLinesDrawn);
    }
}
