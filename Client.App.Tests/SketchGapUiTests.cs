using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Queries;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Sketching;
using Client.App;
using Client.Desktop;
using Client.App.Ui;

namespace Client.App.Tests;

// The findings of the desktop in the codebase review of 2026-10-29 (TASK-0106), with no GPU: V40
// and V41 the scope of the pads of the sketch, V42 the pad on a portrait display, V43 the
// buttons of the origin, V44 one read of each changed sketch, and V45 a pixel that is not finite.
[Collection(DearImGui.Collection)]
public sealed class SketchGapUiTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static readonly Guid SketchId = Guid.Parse("50000000-0000-0000-0000-000000000000");
    private static readonly Guid OtherId = Guid.Parse("60000000-0000-0000-0000-000000000000");
    private static readonly Guid A = Guid.Parse("a0000000-0000-0000-0000-000000000000");

    private static SketchInfo Sketch(Guid id) => new(id, Datums.XY.Id, null, [new(id, 0, 0), new(A, 3, 4)], [], [], [], [], true, 2);

    private static SketchPanel Line(bool chainOpen, Guid? active = null)
    {
        var sketch = Sketch(active ?? SketchId);
        return new SketchPanel([Sketch(SketchId), Sketch(OtherId)], sketch, SketchToolKind.Line, chainOpen, [], null);
    }

    private static void Step(WindowUi ui, SketchPanel? panel, Vector2? display = null, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, display ?? Display, Vector2.One, [], null, null, null, panel);
    }

    private static WindowUi Opened(SketchPanel? panel, Vector2? display = null)
    {
        var ui = new WindowUi("http://127.0.0.1:5180", Design.Contracts.Document.Millimetre);
        Step(ui, panel, display);
        Step(ui, panel, display);
        return ui;
    }

    // V40: the Next point pad closes when the chain ends, when the tool changes and when another
    // sketch becomes active, because each one changes what its numbers mean.
    [Theory]
    [InlineData("end")]
    [InlineData("select")]
    [InlineData("other sketch")]
    public void The_Next_Point_Pad_Closes_When_Its_Chain_Changes(string change)
    {
        using var ui = Opened(Line(chainOpen: true));
        ui.Pieces.NumberPad.OpenNextPoint(chainOpen: true);
        Step(ui, Line(chainOpen: true));
        Assert.Equal(["dx", "dy"], ui.Pieces.NumberPad.Pad!.Fields.Select(field => field.Name));

        Step(ui, change switch
        {
            "end" => Line(chainOpen: false),
            "select" => Line(chainOpen: true) with { Tool = SketchToolKind.Select },
            _ => Line(chainOpen: true, active: OtherId),
        });

        Assert.Null(ui.Pieces.NumberPad.Pad);
    }

    // V40: the host opens the pad again in the frame of an apply, before the panel sees the
    // chain that the first point opened; the pad stays open with dx and dy.
    [Fact]
    public void The_Pad_That_The_Host_Opens_Again_Stays_Open()
    {
        using var ui = Opened(Line(chainOpen: false));
        ui.Pieces.NumberPad.OpenNextPoint(chainOpen: false);
        Step(ui, Line(chainOpen: false));

        ui.Pieces.NumberPad.End(null);
        ui.Pieces.NumberPad.OpenNextPoint(chainOpen: true);
        Step(ui, Line(chainOpen: true));
        Step(ui, Line(chainOpen: true));

        Assert.Equal(["dx", "dy"], ui.Pieces.NumberPad.Pad!.Fields.Select(field => field.Name));
    }

    // V41: the Extrude pad closes at Finish and when another sketch becomes active, so its apply
    // never extrudes a sketch that the person did not see in the pad.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Extrude_Pad_Closes_When_The_Active_Sketch_Changes(bool other)
    {
        var panel = Line(chainOpen: false);
        using var ui = Opened(panel);
        BarHand.Tool(ui, Space.Draw, "extrude", samples => Step(ui, panel, null, samples), DeviceKind.Touch);
        Assert.Equal("Extrude", ui.Pieces.NumberPad.Pad!.Title);

        Step(ui, other ? Line(chainOpen: false, active: OtherId) : new SketchPanel([Sketch(SketchId)], null, SketchToolKind.Line, false, [], null));

        Assert.Null(ui.Pieces.NumberPad.Pad);
    }

    // V42: on a portrait display the bar waits while the pad of a sketch is open, so the pad covers no tool. The bar comes back after it.
    [Fact]
    public void On_A_Portrait_Display_The_Bar_Waits_For_The_Pad()
    {
        var portrait = new Vector2(768, 1024);
        var panel = Line(chainOpen: true);
        using var ui = Opened(panel, portrait);
        ui.Pieces.NumberPad.OpenNextPoint(chainOpen: true);
        Step(ui, panel, portrait);
        Step(ui, panel, portrait);
        Assert.Null(ui.ItemRectangle(SpaceBar.ToolItem("finish")));
        Assert.True(ui.PanelRectangles[^1].W <= portrait.Y, $"The pad ends at {ui.PanelRectangles[^1].W}, below the display.");

        Step(ui, panel, portrait, new KeySample(InputKey.Escape, true, KeyModifiers.None, 0));
        Step(ui, panel, portrait);
        Assert.Null(ui.Pieces.NumberPad.Pad);
        Assert.All(new[] { SpaceBar.ToolItem("line"), SpaceBar.ToolItem("finish"), SpaceBar.MoreItem }, item => Assert.NotNull(ui.ItemRectangle(item)));
    }

    // V43: a selection with the origin gives no Fixed, Move point or Delete, and a selection of
    // another point gives them.
    [Fact]
    public void The_Origin_Has_No_Fixed_No_Move_Point_And_No_Delete()
    {
        string[] labels = ["Fixed", SketchControls.MovePointLabel, SketchControls.DeleteLabel];
        var origin = Line(chainOpen: false) with { Tool = SketchToolKind.Select, Selection = [SketchId] };
        var point = Line(chainOpen: false) with { Tool = SketchToolKind.Select, Selection = [A] };

        using var onOrigin = Opened(origin);
        using var onPoint = Opened(point);

        Assert.All(labels, label => Assert.Null(onOrigin.ItemRectangle(SketchControls.Item(label))));
        Assert.All(labels, label => Assert.NotNull(onPoint.ItemRectangle(SketchControls.Item(label))));
    }

    // V44: twenty moves of one sketch in one frame give one read of it.
    [Fact]
    public async Task Twenty_Changes_Of_One_Sketch_Give_One_Read()
    {
        using var host = new DesignHost(new InProcessMeshBackend());
        var sketch = (await host.Session.Apply(new CreateSketchCommand { DatumId = Datums.XY.Id })).Outputs;
        sketch.TryGet<Guid>("sketchId", out var id);
        (await host.Session.Apply(new AddSketchPointCommand { SketchId = id, X = 1, Y = 1 })).Outputs.TryGet<Guid>("pointId", out var point);
        using var live = new SessionSketches(new HostedSession(host));
        live.Apply();
        var before = live.Reads;

        for (var i = 0; i < 20; i++)
            await host.Session.Apply(new MoveSketchPointCommand { SketchId = id, PointId = point, X = i, Y = 2 });
        live.Apply();

        Assert.Equal(before + 1, live.Reads);
        Assert.Equal((19.0, 2.0), live.Live.Single().Points.Where(p => p.Id == point).Select(p => (p.X, p.Y)).Single());
    }

    // V45: a point at a large finite position has no pixel that is not finite in the overlay, in
    // the strokes, the labels and the picture of the tool.
    [Fact]
    public void A_Far_Point_Gives_No_Pixel_That_Is_Not_Finite()
    {
        var far = Guid.NewGuid();
        var sketch = new SketchInfo(SketchId, Datums.XY.Id, null, [new(SketchId, 0, 0), new(far, 1e308, 1e308)],
            [new SketchLine(Guid.NewGuid(), SketchId, far)], [], [], [], true, 2);
        var camera = new Camera { YawDegrees = 0, PitchDegrees = 0, Distance = 100, Target = (0, 0, 0) };

        var strokes = SketchOverlay.Of([sketch], camera, Display.X, Display.Y, new SketchOverlay.Focus(SketchId, [], null));

        static bool Finite(Vector2 v) => float.IsFinite(v.X) && float.IsFinite(v.Y);
        Assert.All(strokes.Points, spot => Assert.True(Finite(spot.At)));
        Assert.All(strokes.Lines, line => Assert.True(Finite(line.A) && Finite(line.B)));
        Assert.All(strokes.Labels, label => Assert.True(Finite(label.At)));
        Assert.Single(strokes.Points);
        Assert.Null(SketchOverlay.Picture(sketch, camera, Display.X, Display.Y).Points.Single(p => p.Id == far).PixelX);
    }
}
