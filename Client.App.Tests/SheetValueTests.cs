using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Drawing;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0176 (phase R30e, TASK-0421): "Put on sheet" in the pad of a value of a flat view. ADR-0176 names this file in its
// enforced-by field. With no GPU.
[Collection(DearImGui.Collection)]
public sealed class SheetValueTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static Guid Out(CommandResult result, string name)
    {
        Assert.True(result.Outputs.TryGet<Guid>(name, out var value), $"{result.CommandName}: {result.Error?.Code} {result.Error?.Message}");
        return value;
    }

    // A rectangle of 10 by 6 on the plane XY with a length of 10 on its first line, extruded by 3, and a sheet A4 with the front
    // view at (100, 150) at 1:1. The front view has the right x and the up z, so the box of its lines is x 0 to 10 and z 0 to 3,
    // with the centre (5, 1.5), and a point (x, y, z) goes to (95 + x, 148.5 + z) on the paper.
    private static async Task<(DesignHost Host, Guid Body, Guid Length, Guid Sheet, Guid View)> Plate()
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        var sketch = Out(await host.Session.Apply(new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(0, 0), (10, 0), (10, 6), (0, 6)];
        var points = new List<Guid>();
        foreach (var (x, y) in corners)
            points.Add(Out(await host.Session.Apply(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }), "pointId"));
        var lines = new List<Guid>();
        for (var i = 0; i < points.Count; i++)
            lines.Add(Out(await host.Session.Apply(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] }), "lineId"));
        var length = Out(await host.Session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = lines[0], Value = 10 }), "constraintId");
        var body = Out(await host.Session.Apply(new ExtrudeCommand { SketchId = sketch, Distance = 3 }), "bodyId");
        var sheet = Out(await host.Session.Apply(new CreateSheetCommand { SheetName = "Sheet 1", Paper = "A4", Landscape = true }), "sheetId");
        var d = SheetPlacement.FrameOf(FlatView.Front);
        var view = Out(await host.Session.Apply(new AddSheetViewCommand
        {
            SheetId = sheet, RightX = d[0], RightY = d[1], RightZ = d[2], UpX = d[3], UpY = d[4], UpZ = d[5], EyeX = d[6], EyeY = d[7], EyeZ = d[8],
            ScaleNumerator = 1, ScaleDenominator = 1, X = 100, Y = 150,
        }), "viewId");
        return (host, body, length, sheet, view);
    }

    // The values of the body in the front view of the window.
    private static async Task<IReadOnlyList<EdgeValues.Value>> FrontValues(DesignHost host, Guid body)
    {
        var faces = (await host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = body })).Result ?? throw new InvalidOperationException("No faces.");
        var sketches = new List<SketchInfo>();
        foreach (var id in await host.Session.Read((document, _) => document.Sketches.Select(sketch => sketch.Id).ToArray()))
            sketches.Add((await host.Session.Query<SketchInfo>(new GetSketchQuery { SketchId = id })).Result!);
        var camera = new Camera { Distance = 40, Target = (5, 3, 1.5) };
        camera.ShowFlat(FlatView.Front);
        return EdgeValues.Of(body, 3, faces.Edges, sketches, camera, Display.X, Display.Y, "mm");
    }

    private static Task<IReadOnlyList<SheetDimension>> Dimensions(DesignHost host, Guid sheet)
        => host.Session.Read((document, _) => (IReadOnlyList<SheetDimension>)document.Sheets.First(live => live.Id == sheet).Dimensions);

    private static Task<int> LogCount(DesignHost host) => host.Session.Read((document, _) => document.Log.Count);

    // Items 1, 4 and 5: the length of the top edge goes 10 mm over its middle, and the distance 10 mm beside a vertical edge;
    // each is one PlaceSheetDimension with the source and the kind of its value, on the front view.
    [Fact]
    public async Task Put_On_Sheet_Places_Each_Value_Outside_Its_Edge_On_The_View_Of_The_Frame()
    {
        var (host, body, length, sheet, view) = await Plate();
        using var _ = host;
        var values = await FrontValues(host, body);
        var lengthValue = values.Single(value => value.Constraint == length);
        var distanceValue = values.Single(value => value.Key == EdgeValues.DistanceKey(body));
        Assert.NotNull(lengthValue.Model);
        Assert.NotNull(distanceValue.Model);
        var actions = new SheetActions(host.Session);
        var before = await LogCount(host);

        Assert.Equal("Put 10.000 mm on the front view of Sheet 1.", actions.PutOnSheet(FlatView.Front, lengthValue));
        Assert.Equal("Put 3.000 mm on the front view of Sheet 1.", actions.PutOnSheet(FlatView.Front, distanceValue));

        Assert.Equal(before + 2, await LogCount(host));
        var placed = await Dimensions(host, sheet);
        Assert.Equal(2, placed.Count);
        // The top edge from (0, 0, 3) to (10, 0, 3) is (95, 151.5) to (105, 151.5) on the paper; its middle is above the centre
        // (100, 150), so the value goes up.
        Assert.Equal((view, length, "constraint", 100.0, 161.5), (placed[0].ViewId, placed[0].Source, placed[0].SourceKind, placed[0].X, placed[0].Y));
        // A vertical edge is at x 95 or 105 on the paper, from y 148.5 to 151.5; the value goes away from the centre.
        Assert.Equal((view, body, "distance", 150.0), (placed[1].ViewId, placed[1].Source, placed[1].SourceKind, placed[1].Y));
        Assert.Contains(placed[1].X, new[] { 85.0, 115.0 });
    }
}
