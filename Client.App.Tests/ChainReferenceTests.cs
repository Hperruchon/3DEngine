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

// ADR-0148 (phase R22b, TASK-0383): a chain of the design gives one reference in parentheses, and each value keeps its row in
// each view. ADR-0148 names this file in enforced-by. With no GPU.
[Collection(DearImGui.Collection)]
public sealed class ChainReferenceTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static Guid Out(CommandResult result, string name)
    {
        Assert.True(result.Outputs.TryGet<Guid>(name, out var value), $"{result.CommandName}: {result.Error?.Code} {result.Error?.Message}");
        return value;
    }

    private static Camera Camera(FlatView? view)
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 25, Distance = 150, Target = (30, 15, 2.5), FarPlane = 5000f };
        if (view is { } flat)
            camera.ShowFlat(flat);
        return camera;
    }

    // An L of 60 by 30 with a step: the bottom of 60, the right side of 10, the step of 40 and the left side of 30 have a value;
    // the side of the step and the top have none. Extruded by 5.
    private static Task<IReadOnlyList<EdgeValues.Value>> ValuesOfL(FlatView? view)
        => ValuesOf(view, [(0, 0), (60, 0), (60, 10), (20, 10), (20, 30), (0, 30)], [(0, 60.0), (1, 10.0), (2, 40.0), (5, 30.0)]);

    // A profile of the corners with the values on its lines (the line i goes from the corner i to the next), extruded by 5.
    private static async Task<IReadOnlyList<EdgeValues.Value>> ValuesOf(FlatView? view, (double X, double Y)[] corners, (int Line, double Value)[] valued)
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

        // ADR-0149 (TASK-0384): each line is horizontal or vertical, so the design fixes the length of each free line.
        for (var i = 0; i < lines.Count; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % corners.Length]);
            Out(await host.Session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = a.Y == b.Y ? "horizontal" : "vertical", First = lines[i] }), "constraintId");
        }
        var body = Out(await host.Session.Apply(new ExtrudeCommand { SketchId = sketch, Distance = 5 }), "bodyId");

        var faces = (await host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = body })).Result ?? throw new InvalidOperationException("No faces.");
        var info = (await host.Session.Query<SketchInfo>(new GetSketchQuery { SketchId = sketch })).Result!;
        return EdgeValues.Of(body, 5, faces.Edges, [info], Camera(view), Display.X, Display.Y, "mm");
    }

    // Item 2: from the top, the top of the L closes the chain 40 + (20) = 60 along x, and the side of the step closes the
    // chain 10 + (20) = 30 along y; from the front only the chain along x is across the view; with perspective no reference
    // shows. Item 1: each of the five values of the design is in the list in each view.
    [Theory]
    [InlineData(FlatView.Top, new[] { 20.0, 20.0 })]
    [InlineData(FlatView.Front, new[] { 20.0 })]
    [InlineData(null, new double[0])]
    public async Task A_Line_That_Closes_A_Chain_Shows_Its_Reference(FlatView? view, double[] expected)
    {
        var values = await ValuesOfL(view);

        Assert.Equal(new[] { 5.0, 10.0, 30.0, 40.0, 60.0 }, values.Where(value => !value.Reference).Select(value => value.Number).Order());
        var references = values.Where(value => value.Reference).ToArray();
        Assert.Equal(expected, references.Select(value => value.Number).Order());
        Assert.All(references, value => Assert.Equal("(20.000 mm)", value.Text));
        Assert.All(references, value => Assert.Null(value.Constraint));
    }
}
