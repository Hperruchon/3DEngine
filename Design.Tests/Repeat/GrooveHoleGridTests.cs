using System.Globalization;
using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Repeat;

// ADR-0316 (row B6.5, TASK-0694): grooves, holes, grids and copies left out, against the answers that were written before the code.
// Each volume is read from the owned kernel and from the triangles of the backend.
public sealed class GrooveHoleGridTests
{
    private const double Near = 1e-6;
    private static readonly JsonNode Cases = JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Repeat", "Cases", "repeat.json"))!["cases"]!;

    private static JsonNode Case(string id) => Cases.AsArray().Single(item => (string)item!["id"]! == id)!;

    private static double Number(JsonNode? node)
    {
        var parts = node!.ToString().Split('/').Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        return parts.Length == 1 ? parts[0] : parts[0] / parts[1];
    }

    private static RepeatShapeCommand Row(Guid body, Guid feature, string element, string shape, double height) => new()
    {
        BodyId = body, FeatureId = feature, Element = element, Shape = shape, Width = 1.2, Height = height, DirectionX = 1, DirectionY = 0, DirectionZ = 0, Pitch = 4.8, Margin = 3.2,
    };

    // The grid of REP-23.
    private static RepeatShapeCommand Grid(Guid body, Guid feature, string shape, double height)
        => Row(body, feature, "+z", shape, height) with { Width = 3, Pitch = 8, Pitch2 = 8, Skip = (string?)Case("REP-23")["given"]!["skip"] };

    private static async Task<(Guid Body, Guid Feature)> Plate(PlantedObjects objects, double length, double thick = 10)
    {
        var box = await objects.Made(new CreateBoxCommand { SizeX = length, SizeY = 37.32, SizeZ = thick });
        return (await objects.Moved(box, length / 2, 18.66, -thick / 2), box);
    }

    private static Task<KernelSolid> Solid(PlantedObjects objects, Guid body)
        => objects.Session.Read((document, _) => KernelProjection.Local(SectionView.Live(document), body).Solid!);

    // What a command takes from the body, in the kernel and in the backend.
    private static async Task<(Guid Body, CommandResult Result, double Taken)> Cut(PlantedObjects objects, RepeatShapeCommand command)
    {
        var before = (await Solid(objects, command.BodyId)).Volume();
        var result = await objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{result.Error?.Code} {result.Error?.Message}");
        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var body));
        return (body, result, (before - await Volume(objects, body)).ToDouble());
    }

    private static async Task<Rational> Volume(PlantedObjects objects, Guid body)
    {
        var exact = (await Solid(objects, body)).Volume();
        Assert.Equal(exact.ToDouble(), ManifoldTessellationTests.SignedVolume((await objects.Asked<Tessellation>(new GetTessellationQuery { BodyId = body }))), Near);
        return exact;
    }

    private static async Task<string> Refused(PlantedObjects objects, RepeatShapeCommand command, string code)
    {
        var result = await objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        return result.Error!.Message;
    }

    // One groove in the side y = 0 of box 1, x 50 to 51.2, with the groove of the lid behind it.
    private static async Task<RepeatShapeCommand> InTheSide(PlantedObjects objects, double depth)
    {
        var box = await objects.Box1();
        var outside = (await Solid(objects, box)).Polygons.First(face => face.Tag.Element == "-z" && face.Plane.Normal.Z.Sign < 0).Tag.Feature;
        return Row(box, outside, "-y", "groove", depth) with { Mode = "fixed", Pitch = 4.8, Count = 1, Margin = 50 };
    }

    // The area of the floors, from the corners alone.
    private static double Floor(KernelSolid solid) => solid.Polygons.Where(piece => piece.Tag.Element.EndsWith("/bottom", StringComparison.Ordinal)).Sum(piece =>
    {
        double x = 0, y = 0, z = 0;
        for (var at = 0; at < piece.Vertices.Count; at++)
        {
            var (a, b) = (piece.Vertices[at], piece.Vertices[(at + 1) % piece.Vertices.Count]);
            x += ((a.Y * b.Z) - (a.Z * b.Y)).ToDouble();
            y += ((a.Z * b.X) - (a.X * b.Z)).ToDouble();
            z += ((a.X * b.Y) - (a.Y * b.X)).ToDouble();
        }

        return Math.Sqrt((x * x) + (y * y) + (z * z)) / 2;
    });

    // REP-9 (M6-9): the wall that stays is measured behind the groove of the lid, and the check of the walls gives its word.
    [NativeManifoldFact]
    public async Task The_Wall_Behind_A_Groove_Gives_The_Word()
    {
        var item = Case("REP-9");
        foreach (var answer in item["answer"]!.AsArray())
        {
            using var objects = new PlantedObjects();
            var (body, _, _) = await Cut(objects, await InTheSide(objects, Number(answer!["depth"])));
            var wall = Assert.Single((await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{body}" })).Walls);
            Assert.Equal(Number(answer["stays"]), wall.Thickness!.Value, Near);
            Assert.Equal((string?)answer["word"] == "bon" ? LimitCheck.Pass : LimitCheck.Fail, CheckWallsAndGapsQueryHandler.WallOutcome(wall, Number(item["given"]!["limit"])));
        }
    }

    // REP-17 (M6-17): the volume is right, and the floor is not. The check of the floors refuses the two.
    [NativeManifoldFact]
    public async Task A_Groove_As_Deep_As_The_Wall_Is_Refused_For_Its_Floor()
    {
        foreach (var answer in Case("REP-17")["answer"]!.AsArray())
        {
            using var objects = new PlantedObjects();
            RepeatShapeCommand command;
            if ((string?)answer!["place"] == "the side of box 1")
                command = await InTheSide(objects, 1.6);
            else
            {
                var (plate, feature) = await Plate(objects, 106.4, 1.6);
                command = Row(plate, feature, "+z", "groove", 1.6) with { Mode = "fixed", Count = 1, Margin = 50 };
            }

            var body = await Solid(objects, command.BodyId);
            var grooves = RaisedRibs.Of(command with { CommandId = Guid.NewGuid() }, body).Ribs!;
            var result = PlanarBoolean.Subtract(body, grooves.Kernel)!;
            Assert.Equal(Number(answer["removedVolume"]), (body.Volume() - result.Volume()).ToDouble(), Near);
            Assert.Equal((bool)answer["volumeCheck"]!, grooves.HasTheVolume(body, result));
            Assert.Equal(Number(answer["floorArea"]), Floor(result), Near);
            Assert.Equal((bool)answer["floorCheck"]!, grooves.BrokenRibs(result).Count == 0);
            Assert.Contains("A groove goes through the wall", await Refused(objects, command, (string)answer["refused"]!), StringComparison.Ordinal);
        }
    }

    // REP-23: the grid of 13 x 4 with two copies left out, as grooves and as holes, and REP-30: the same grid on a smaller face.
    [NativeManifoldTheory]
    [InlineData("groove", 0.8, 0.8)]
    [InlineData("hole", 11, 10)]
    [InlineData("rib", 0.8, -0.8)]
    public async Task A_Grid_Leaves_Out_The_Named_Copies(string shape, double height, double taken)
    {
        using var objects = new PlantedObjects();
        var answer = Case("REP-23")["answer"]!;
        var (plate, feature) = await Plate(objects, 106.4);
        var (body, result, volume) = await Cut(objects, Grid(plate, feature, shape, height));
        Assert.Equal(50 * 9 * taken, volume, Near);
        Assert.Equal([(long)answer["copies"]![0]!, (long)answer["copies"]![1]!, (long)answer["shapes"]!], new[] { "along", "across", "copies" }.Select(name => result.Outputs.TryGet<long>(name, out var count) ? count : -1));
        Assert.True(result.Outputs.TryGet<double>("pitch", out var along) & result.Outputs.TryGet<double>("pitch2", out var across));
        Assert.Equal(Number(answer["pitch"]![0]), along, Near);
        Assert.Equal(Number(answer["pitch"]![1]), across, Near);

        // The corner of each copy that is there, from the faces of the new body. The two others are the ones of the case.
        var starts = (await Solid(objects, body)).Polygons.Where(piece => piece.Tag.Feature == body).GroupBy(piece => piece.Tag.Element[..piece.Tag.Element.LastIndexOf('/')])
            .Select(copy => (X: Math.Round(copy.SelectMany(piece => piece.Vertices).Min(corner => corner.X.ToDouble()), 4), Y: Math.Round(copy.SelectMany(piece => piece.Vertices).Min(corner => corner.Y.ToDouble()), 4))).ToHashSet();
        var all = from i in Enumerable.Range(0, 13) from j in Enumerable.Range(0, 4) select (X: Math.Round(3.2 + (i * Number(answer["pitch"]![0])), 4), Y: Math.Round(3.2 + (j * Number(answer["pitch"]![1])), 4));
        Assert.Equal(answer["skippedStarts"]!.AsArray().Select(start => (Number(start![0]), Number(start[1]))), all.Where(place => !starts.Contains(place)));

        // The face becomes shorter: the copy that is not there any more is named, and nothing is refused.
        var smaller = Case("REP-30")["answer"]!.AsArray().Last()!;
        var changed = await objects.Session.Apply(new SetBoxSizeCommand { CommandId = Guid.NewGuid(), BoxId = feature, SizeX = 66.4, SizeY = 37.32, SizeZ = 10 });
        Assert.True(changed.Status == CommandStatus.Applied, changed.Error?.Message);
        Assert.Equal((double)smaller["shapes"]! * 9 * taken, (Rational.FromDouble(66.4) * Rational.FromDouble(37.32) * 10 - await Volume(objects, body)).ToDouble(), Near);
        var (second, box) = await Plate(objects, 66.4);
        var warned = (await Cut(objects, Grid(second, box, shape, height))).Result.Diagnostics.Single(item => item.Code == DiagnosticCodes.RepeatCut);
        Assert.Contains("name a copy that is not there: 12:3.", warned.Message, StringComparison.Ordinal);
    }

    // REP-30: copies left out of a row, and a row with no copy that stays. Then the values and the places that are refused, each with its reason.
    [NativeManifoldFact]
    public async Task A_Row_With_Copies_Left_Out_And_What_Is_Refused()
    {
        using var objects = new PlantedObjects();
        foreach (var answer in Case("REP-30")["answer"]!.AsArray().Where(item => item!["skip"] is not null))
        {
            var (plate, feature) = await Plate(objects, Number(answer!["face"]));
            var row = Row(plate, feature, "+z", "rib", 0.8) with { Skip = (string?)answer["skip"] };
            if ((string?)answer["refused"] is { } code)
                Assert.Contains("Each copy is left out", await Refused(objects, row, code), StringComparison.Ordinal);
            else
                Assert.Equal(-(double)answer["copiesThatStay"]! * 1.2 * 0.8 * 37.32, (await Cut(objects, row)).Taken, Near);
        }

        var (body, top) = await Plate(objects, 106.4);
        var grid = Grid(body, top, "hole", 11);
        foreach (var (command, code, said) in new (RepeatShapeCommand, string, string)[]
        {
            (grid with { Skip = "2" }, DiagnosticCodes.RepeatValueInvalid, "The copies to leave out are numbers"),
            (grid with { MarginLow = 1 }, DiagnosticCodes.RepeatValueInvalid, "A grid takes no low margin"),
            (grid with { Height = 10 }, DiagnosticCodes.RepeatNotWhole, "A hole does not go through one flat wall"),
            (grid with { Height = 9 }, DiagnosticCodes.RepeatNotWhole, "A hole does not go through one flat wall"),
            (grid with { Shape = "groove" }, DiagnosticCodes.RepeatNotWhole, "A groove goes through the wall"),
        })
            Assert.Contains(said, await Refused(objects, command, code), StringComparison.Ordinal);
    }

    // The change of a grid keeps its record: the same row with another depth and other copies left out.
    [NativeManifoldFact]
    public async Task A_Grid_Changes_Its_Depth_And_Its_Copies()
    {
        using var objects = new PlantedObjects();
        var (plate, feature) = await Plate(objects, 106.4);
        var (body, _, _) = await Cut(objects, Grid(plate, feature, "groove", 0.8));
        var set = new SetRepeatCommand { CommandId = Guid.NewGuid(), RepeatId = body, Shape = "groove", Width = 3, Height = 0.4, DirectionX = 1, DirectionY = 0, DirectionZ = 0, Pitch = 8, Pitch2 = 8, Margin = 3.2, Skip = "0:0" };
        var changed = await objects.Session.Apply(set);
        Assert.True(changed.Status == CommandStatus.Applied, changed.Error?.Message);
        Assert.Equal((106.4 * 37.32 * 10) - (51 * 9 * 0.4), (await Volume(objects, body)).ToDouble(), Near);
    }
}
