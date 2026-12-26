using System.Numerics;
using Client.App.Ui;
using Design.Contracts;
using Xunit;

namespace Client.App.Tests;

// The marks of the sketches on the scene: the snap, the lines and the points, in the colours of the piece.
[Collection(DearImGui.Collection)]
public sealed class SceneMarksTests
{
    private static readonly Vector2 Display = new(1280, 720);

    // The window draws the mark of a snap as a square in the
    // colour of a snap.
    [Fact]
    public void The_Window_Draws_The_Mark_Of_A_Snap()
    {
        using var ui = new AppWindow(Document.Millimetre);
        var strokes = new SketchOverlay.Strokes([], [], [], [], new Vector2(800, 400));

        var without = ui.Frame(1f / 60f, Display, Vector2.One, [], null, null, strokes with { Snap = null });
        var with = ui.Frame(1f / 60f, Display, Vector2.One, [], null, null, strokes);

        Assert.DoesNotContain(without.Vertices, vertex => vertex.Colour == SceneMarks.SnapColour);
        Assert.Contains(with.Vertices, vertex => vertex.Colour == SceneMarks.SnapColour && Math.Abs(vertex.Position.X - 800) <= 8 && Math.Abs(vertex.Position.Y - 400) <= 8);
    }

    // The window draws the lines and the points in the colour of a sketch.
    [Fact]
    public void The_Window_Draws_The_Strokes_Of_A_Sketch()
    {
        using var ui = new AppWindow(Document.Millimetre);
        var strokes = new SketchOverlay.Strokes(
            [new(new Vector2(700, 300), new Vector2(900, 500), SketchOverlay.Mark.Active)],
            [new(new Vector2(700, 300), SketchOverlay.Mark.Active), new(new Vector2(900, 500), SketchOverlay.Mark.Active)],
            [],
            []);

        var without = ui.Frame(1f / 60f, Display, Vector2.One, []);
        var with = ui.Frame(1f / 60f, Display, Vector2.One, [], null, null, strokes);

        Assert.DoesNotContain(without.Vertices, vertex => vertex.Colour == SceneMarks.SketchColour);
        Assert.Contains(with.Vertices, vertex => vertex.Colour == SceneMarks.SketchColour && vertex.Position.X >= 690 && vertex.Position.X <= 910);
    }
}
