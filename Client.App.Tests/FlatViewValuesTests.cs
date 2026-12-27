using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Models;
using Client.App;

namespace Client.App.Tests;

// ADR-0146 (phase R22a, TASK-0381): in a flat view a value shows only where its length is true. ADR-0146 names this file in
// enforced-by. With no GPU.
[Collection(DearImGui.Collection)]
public sealed class FlatViewValuesTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static Guid Out(CommandResult result, string name)
    {
        Assert.True(result.Outputs.TryGet<Guid>(name, out var value), $"{result.CommandName}: {result.Error?.Code} {result.Error?.Message}");
        return value;
    }

    private static Camera Camera(FlatView? view)
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 25, Distance = 60, Target = (5, 3, 1.5), FarPlane = 5000f };
        if (view is { } flat)
            camera.ShowFlat(flat);
        return camera;
    }

    private static async Task<IReadOnlyList<EdgeValues.Value>> ValuesOf(DesignHost host, Guid body, double distance, Camera camera)
    {
        var faces = (await host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = body })).Result ?? throw new InvalidOperationException("No faces.");
        var sketches = new List<SketchInfo>();
        foreach (var id in await host.Session.Read((document, _) => document.Sketches.Select(sketch => sketch.Id).ToArray()))
            sketches.Add((await host.Session.Query<SketchInfo>(new GetSketchQuery { SketchId = id })).Result!);
        return EdgeValues.Of(body, distance, faces.Edges, sketches, camera, Display.X, Display.Y, "mm");
    }

    // Item 1: a plate of 10 along x and 6 along y, extruded by 3 along z, shows from the front its length and its distance,
    // from the top its length and its width, from the right its width and its distance, and with perspective all three.
    [Theory]
    [InlineData(null, new[] { 3.0, 6.0, 10.0 })]
    [InlineData(FlatView.Front, new[] { 3.0, 10.0 })]
    [InlineData(FlatView.Back, new[] { 3.0, 10.0 })]
    [InlineData(FlatView.Top, new[] { 6.0, 10.0 })]
    [InlineData(FlatView.Bottom, new[] { 6.0, 10.0 })]
    [InlineData(FlatView.Right, new[] { 3.0, 6.0 })]
    [InlineData(FlatView.Left, new[] { 3.0, 6.0 })]
    public async Task A_Value_Shows_Where_Its_Length_Is_True(FlatView? view, double[] expected)
    {
        using var host = new DesignHost(new ManifoldGeometryBackend());
        var sketch = Out(await host.Session.Apply(new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(0, 0), (10, 0), (10, 6), (0, 6)];
        var points = new List<Guid>();
        foreach (var (x, y) in corners)
            points.Add(Out(await host.Session.Apply(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }), "pointId"));
        var lines = new List<Guid>();
        for (var i = 0; i < points.Count; i++)
            lines.Add(Out(await host.Session.Apply(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] }), "lineId"));
        Out(await host.Session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = lines[0], Value = 10 }), "constraintId");
        Out(await host.Session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = points[1], Second = points[2], Value = 6 }), "constraintId");
        var body = Out(await host.Session.Apply(new ExtrudeCommand { SketchId = sketch, Distance = 3 }), "bodyId");

        var values = await ValuesOf(host, body, 3, Camera(view));

        // ADR-0148 item 1 (TASK-0383): each value keeps its row in each view; only its chip depends on the view.
        // ADR-0149 (TASK-0384): the plate has no direction constraint, so its top and its left are free sizes in a flat
        // view; the values of the design are the other ones.
        var design = values.Where(value => !value.Free).ToArray();
        Assert.Equal(3, design.Length);
        Assert.Equal(expected, design.Where(value => value.InView).Select(value => value.Number).Order());
    }
}
