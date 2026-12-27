using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0149 (phase R22c, TASK-0384): in a flat view a line with no value whose length the design does not fix shows that
// length in amber, "not fixed". ADR-0149 names this file in enforced-by. With no GPU.
[Collection(DearImGui.Collection)]
public sealed class FreeSizeTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static Guid Out(CommandResult result, string name)
    {
        Assert.True(result.Outputs.TryGet<Guid>(name, out var value), $"{result.CommandName}: {result.Error?.Code} {result.Error?.Message}");
        return value;
    }

    private static Camera Camera(FlatView view)
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 25, Distance = 150, Target = (30, 15, 2.5), FarPlane = 5000f };
        camera.ShowFlat(view);
        return camera;
    }

    // A profile of the corners with the lengths on its lines and, when directions is true, each line horizontal or vertical;
    // extruded by 5.
    private static async Task<IReadOnlyList<EdgeValues.Value>> ValuesOf(FlatView view, (double X, double Y)[] corners, (int Line, double Value)[] valued, bool directions)
    {
        using var host = new DesignHost(new ManifoldGeometryBackend());
        var sketch = Out(await host.Session.Apply(new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        var points = new List<Guid>();
        foreach (var (x, y) in corners)
            points.Add(Out(await host.Session.Apply(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }), "pointId"));
        var lines = new List<Guid>();
        for (var i = 0; i < points.Count; i++)
            lines.Add(Out(await host.Session.Apply(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] }), "lineId"));
        foreach (var (line, value) in valued)
            Out(await host.Session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = lines[line], Value = value }), "constraintId");
        for (var i = 0; directions && i < lines.Count; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % corners.Length]);
            Out(await host.Session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = a.Y == b.Y ? "horizontal" : "vertical", First = lines[i] }), "constraintId");
        }

        var body = Out(await host.Session.Apply(new ExtrudeCommand { SketchId = sketch, Distance = 5 }), "bodyId");
        var faces = (await host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = body })).Result ?? throw new InvalidOperationException("No faces.");
        var info = (await host.Session.Query<SketchInfo>(new GetSketchQuery { SketchId = sketch })).Result!;
        return EdgeValues.Of(body, 5, faces.Edges, [info], Camera(view), Display.X, Display.Y, "mm");
    }

    private static readonly (double X, double Y)[] L = [(0, 0), (60, 0), (60, 10), (20, 10), (20, 30), (0, 30)];

    private static readonly (int, double)[] LValues = [(0, 60.0), (1, 10.0), (2, 40.0), (5, 30.0)];

    // Item 2: an L with no direction constraint can lean, so the side of its step and its top are not fixed: from the top
    // both show "20.000 mm not fixed", and no reference; from the front only the top is across the view.
    [Theory]
    [InlineData(FlatView.Top, 2)]
    [InlineData(FlatView.Front, 1)]
    public async Task A_Line_That_The_Design_Does_Not_Fix_Shows_Not_Fixed(FlatView view, int count)
    {
        var values = await ValuesOf(view, L, LValues, directions: false);

        var free = values.Where(value => value.Free).ToArray();
        Assert.Equal(count, free.Length);
        Assert.All(free, value => Assert.Equal("20.000 mm", value.Text));
        Assert.All(free, value => Assert.True(value.InView && value.Constraint is null && !value.Reference));
        Assert.DoesNotContain(values, value => value.Reference);
    }
}
