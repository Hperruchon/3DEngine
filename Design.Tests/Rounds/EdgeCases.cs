using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Rounds;

// The cases of Design.Tests/Rounds/Cases/ and the bodies that they name, for the tests of a chamfer and of a round.
internal static class EdgeCases
{
    internal static JsonNode Case(string id)
        => new[] { "chamfer.json", "round.json", "corners.json", "refusals.json" }.SelectMany(file => JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Rounds", "Cases", file))!["cases"]!.AsArray()).Single(item => (string)item!["id"]! == id)!;

    internal static readonly double Tolerance = (double)JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Rounds", "Cases", "conventions.json"))!["tolerance"]!["volume"]!;

    internal static string Face(Guid feature, string element, Guid? item = null) => $"face:{feature}:{element}{(item is { } id ? ":" + id : "")}";

    // The list of the case, "+y/+z", as the command takes it.
    internal static string Edges(Guid box, JsonNode edges)
        => string.Join('|', edges.AsArray().Select(edge => string.Join(',', ((string)edge!).Split('/').Select(face => Face(box, face)))));

    internal static async Task<double> Volume(DocumentSession session, Guid body)
    {
        var exact = await session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid!.Volume());
        var mesh = await session.Query<Tessellation>(new GetTessellationQuery { BodyId = body });
        Assert.Equal(exact.ToDouble(), ManifoldTessellationTests.SignedVolume(mesh.Result!), 6);
        return exact.ToDouble();
    }

    internal static Task<Guid> Box(PlantedObjects objects) => objects.Made(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 });

    internal static async Task Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
    }

    // The bodies of a sketch in the cases, each with the two faces of the edge of its case: a triangle, a contour with an inside corner, and a
    // contour with an arc. Side k goes from the point k to the next one.
    internal static readonly (double X, double Y)[] Triangle = [(0, 0), (40, 0), (0, 30)];
    internal static readonly (double X, double Y)[] Bracket = [(0, 0), (40, 0), (40, 20), (20, 20), (20, 40), (0, 40)];
    internal static readonly (double X, double Y)[] WithArc = [(0, 0), (40, 0), (40, 25), (35, 30), (0, 30)];

    internal static async Task<(Guid Body, Guid[] Sides)> Extruded(PlantedObjects objects, (double X, double Y)[] corners, double height, int arc, double centreX = 35, double centreY = 25)
    {
        var sketch = await objects.Made(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        Task<Guid> Point(double x, double y) => objects.Made(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId");
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = await Point(corners[i].X, corners[i].Y);
        var sides = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
        {
            var (from, to) = (points[i], points[(i + 1) % points.Length]);
            sides[i] = i == arc
                ? await objects.Made(new AddSketchArcCommand { SketchId = sketch, CenterPointId = await Point(centreX, centreY), StartPointId = from, EndPointId = to }, "arcId")
                : await objects.Made(new AddSketchLineCommand { SketchId = sketch, StartPointId = from, EndPointId = to }, "lineId");
        }

        return (await objects.Made(new ExtrudeCommand { SketchId = sketch, Distance = height }), sides);
    }
}
