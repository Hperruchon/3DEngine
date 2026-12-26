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

// ADR-0117: each size of a part has the name of its direction, and the name of its constraint in the drawing.
public sealed class EdgeValueNamesTests
{
    private static readonly Vector2 Display = new(1280, 720);
    private static readonly Camera View = new() { YawDegrees = 30, PitchDegrees = 25, Distance = 40, Target = (5, 3, 1.5) };
    private static readonly Guid Body = Guid.Parse("63000000-0000-0000-0000-000000000000");

    private static EdgeEntry Edge(double x, double y, double z)
        => new(new DatumReference(Body, "end", null), new DatumReference(Body, "side", null), 1, 1, [new FaceSegment(new DatumPoint(1, 2, 3), new DatumPoint(1 + x, 2 + y, 3 + z))]);

    // A length along the x axis is a width, along the y axis a depth, along the z axis a height (the z axis is up),
    // and along another direction a length; an edge with no length is a length.
    [Theory]
    [InlineData(10, 0, 0, "Width")]
    [InlineData(-10, 0, 0, "Width")]
    [InlineData(0, 6, 0, "Depth")]
    [InlineData(0, 0, -3, "Height")]
    [InlineData(10, 0.001, 0, "Width")]
    [InlineData(10, 1, 0, "Length")]
    [InlineData(3, 4, 5, "Length")]
    [InlineData(0, 0, 0, "Length")]
    public void The_Label_Of_A_Length_Comes_From_The_Direction_Of_Its_Edge(double x, double y, double z, string expected)
        => Assert.Equal(expected, EdgeValues.Direction(Edge(x, y, z)));

    // The plate of 10 by 6 on XY, extruded by 3: the distance, the length of 10 along x (a width) and the distance of
    // 6 along y (a depth), each with the name of its constraint in the sketch.
    [Fact]
    public async Task The_Values_Of_A_Plate_Are_A_Distance_A_Width_And_A_Depth_With_Their_Names()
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
        var faces = (await host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = body })).Result ?? throw new InvalidOperationException("No faces.");
        var info = (await host.Session.Query<SketchInfo>(new GetSketchQuery { SketchId = sketch })).Result!;

        var values = EdgeValues.Of(body, 3, faces.Edges, [info], View, Display.X, Display.Y, "mm");

        Assert.Equal([("Distance", (string?)null), ("Width", "C1"), ("Depth", "C2")], values.Select(value => (value.Label, value.Name)));
    }

    private static Guid Out(CommandResult result, string name)
    {
        Assert.True(result.Outputs.TryGet<Guid>(name, out var value), $"{result.CommandName}: {result.Error?.Code} {result.Error?.Message}");
        return value;
    }
}
