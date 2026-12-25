using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Repeat;

// ADR-0606 (row B6.2, TASK-1209): a row of ribs on a flat face, against the answers that were written before the code
// (Design.Tests/Repeat/Cases/repeat.json). Each volume is read from the owned kernel and from the triangles of the backend.
public sealed class RepeatShapeTests
{
    private const double Near = 1e-6;

    private static readonly JsonNode Cases = JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Repeat", "Cases", "repeat.json"))!["cases"]!;

    private static JsonNode Case(string id) => Cases.AsArray().Single(item => (string)item!["id"]! == id)!;

    // A number of a case: a count, a decimal or a fraction in quotation marks.
    private static double Number(JsonNode node)
    {
        if (node.GetValueKind() == System.Text.Json.JsonValueKind.Number)
            return (double)node;
        var parts = ((string)node!).Split('/').Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        return parts.Length == 1 ? parts[0] : parts[0] / parts[1];
    }

    private static double? Optional(JsonNode given, string name) => given[name] is { } node ? Number(node) : null;

    private static int[] Numbers(JsonNode? list) => [.. (list?.AsArray() ?? []).Select(item => (int)item!)];

    // The row of REP-1: 22 ribs of 1.2 x 0.8 on 106.4, along x.
    private static RepeatShapeCommand Row(Guid body, Guid feature, string element) => new()
    {
        BodyId = body, FeatureId = feature, Element = element, Shape = "rib", Width = 1.2, Height = 0.8,
        DirectionX = 1, DirectionY = 0, DirectionZ = 0, Pitch = 4.8, Margin = 3.2,
    };

    private static RepeatShapeCommand Row(Guid body, Guid feature, string element, JsonNode given) => Row(body, feature, element) with
    {
        Width = Number(given["width"]!), Height = Optional(given, "height") ?? 0.8, Margin = Optional(given, "margin") ?? 3.2, Pitch = Optional(given, "wish") ?? 4.8,
        MarginLow = Optional(given, "marginLow"), MarginHigh = Optional(given, "marginHigh"),
        // A clearance of one width is the absent value.
        Clearance = Optional(given, "clearance") == Number(given["width"]!) ? null : Optional(given, "clearance"),
    };

    // The solid of the body, also of a body that a step consumed.
    private static Task<KernelSolid> Solid(DocumentSession session, Guid body)
        => session.Read((document, _) => KernelProjection.Local(SectionView.Live(document), body).Solid!);

    // The exact volume of the kernel, which the triangles of the backend must also give.
    private static async Task<Rational> Volume(DocumentSession session, Guid body)
    {
        var exact = (await Solid(session, body)).Volume();
        var mesh = await session.Query<Tessellation>(new GetTessellationQuery { BodyId = body });
        Assert.Equal(exact.ToDouble(), ManifoldTessellationTests.SignedVolume(mesh.Result!), Near);
        return exact;
    }

    private static async Task<(Guid Body, CommandResult Result, double Added)> Ribbed(PlantedObjects objects, RepeatShapeCommand command)
    {
        var before = await Solid(objects.Session, command.BodyId);
        var result = await objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{result.Error?.Code} {result.Error?.Message}");
        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var body));
        var added = await Volume(objects.Session, body) - before.Volume();

        // The two sides of the first check are equal as fractions.
        Assert.Equal(RaisedRibs.Of(command, before).Ribs!.Kernel.Volume(), added);
        return (body, result, added.ToDouble());
    }

    private static async Task<string> Refused(PlantedObjects objects, RepeatShapeCommand command, string code)
    {
        var before = await objects.Session.Read((document, _) => (document.Version, document.Bodies.Single(record => record.Handle.Id == command.BodyId)));
        var result = await objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Equal(before, await objects.Session.Read((document, _) => (document.Version, document.Bodies.Single(record => record.Handle.Id == command.BodyId))));
        return result.Error!.Message;
    }

    private static int[] Warned(CommandResult result, string list)
        => result.Diagnostics.SingleOrDefault(item => item.Code == DiagnosticCodes.RepeatCut)?.Data![list] is List<int> copies ? [.. copies] : [];

    // The faces of the ribs, "top" for the tops.
    private static async Task<List<FaceEntry>> Faces(PlantedObjects objects, Guid body, string end)
        => [.. (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces.Where(face => face.Reference.FeatureId == body && face.Reference.Element.EndsWith("/" + end, StringComparison.Ordinal))];

    // REP-3: the volume of whole ribs. The tool of the backend also has its part inside the body, which the sum does not count.
    [NativeManifoldFact]
    public async Task Whole_Ribs_Add_Their_Volume_Above_The_Face()
    {
        using var objects = new PlantedObjects();
        foreach (var (answer, face) in Case("REP-3")["answer"]!.AsArray().Zip([106.4, 146.4]))
        {
            var box = await objects.Made(new CreateBoxCommand { SizeX = face, SizeY = 66.4, SizeZ = 37.32 });
            var command = Row(box, box, "-y", Case("REP-3")["given"]!);

            var (body, result, added) = await Ribbed(objects, command);

            Assert.Equal((long)answer!["copies"]!, result.Outputs.Values["copies"]);
            Assert.Equal(Number(answer["addedVolume"]!), added, Near);
            var (positions, triangles) = RaisedRibs.Of(command, await Solid(objects.Session, box)).Ribs!.Mesh(await Solid(objects.Session, box));
            Assert.Equal((int)answer["copies"]! * 12 * 3, triangles.Length);
            Assert.Equal(Number(answer["toolVolume"]!), ManifoldTessellationTests.SignedVolume(new Tessellation(positions, [.. triangles.Select(i => (uint)i)])), Near);
            Assert.Equal((int)answer["copies"]!, (await Faces(objects, body, "top")).Count);
            Assert.Empty(result.Diagnostics);
        }
    }

    // REP-6 and REP-24 to 27: the openings of the case go through a plate, and the ribs are on its top.
    [NativeManifoldTheory]
    [InlineData("REP-6")]
    [InlineData("REP-24")]
    [InlineData("REP-25")]
    [InlineData("REP-26")]
    [InlineData("REP-27")]
    public async Task The_Ribs_Stop_Before_An_Opening(string id)
    {
        using var objects = new PlantedObjects();
        var item = Case(id);
        foreach (var answer in item["answer"] is JsonArray list ? [.. list] : new[] { item["answer"] })
        {
            var (plate, feature) = await Plate(objects, 10);
            var opening = (answer!["opening"] ?? item["given"]!["opening"])!.AsArray().Select(point => (Number(point![0]!), Number(point[1]!))).ToArray();
            var holed = await objects.Cut(plate, await objects.Moved(await objects.Profile(20, opening), 0, 0, -5));

            var (body, result, added) = await Ribbed(objects, Row(holed, feature, "+z", item["given"]!));

            Assert.Equal(Number(answer["addedVolume"]!), added, Near);
            Assert.Equal((long)answer["copies"]!, result.Outputs.Values["copies"]);
            Assert.Equal(Numbers(answer["cutCopies"]), Warned(result, "cutCopies"));
            Assert.Equal(Numbers(answer["leftOutCopies"]), Warned(result, "leftOutCopies"));
            Assert.Empty(Warned(result, "shorterCopies").Concat(Warned(result, "noPlaceCopies")));
            var tops = await Faces(objects, body, "top");
            Assert.Equal((int)answer["pieces"]!, tops.Count);
            foreach (var place in answer["places"]!.AsArray())
            {
                var pieces = place!["fromTo"]!.AsArray();
                for (var i = 0; i < pieces.Count; i++)
                {
                    var ends = Range(tops.Single(face => face.Reference.Element == $"r{(int)place["copy"]!}/{i}/top"), point => point.Y);
                    Assert.Equal(Number(pieces[i]![0]!), ends.Low, Near);
                    Assert.Equal(Number(pieces[i]![1]!), ends.High, Near);
                }

                Assert.DoesNotContain(tops, face => face.Reference.Element == $"r{(int)place["copy"]!}/{pieces.Count}/top");
            }
        }
    }

    // A plate of 106.4 x 37.32, 10 thick, with its top at a height, and the feature of its faces.
    private static async Task<(Guid Body, Guid Feature)> Plate(PlantedObjects objects, double top)
    {
        var box = await objects.Made(new CreateBoxCommand { SizeX = 106.4, SizeY = 37.32, SizeZ = 10 });
        return (await objects.Moved(box, 53.2, 18.66, top - 5), box);
    }

    private static (double Low, double High) Range(FaceEntry face, Func<DatumPoint, double> of)
        => (face.Outline.Min(segment => of(segment.Start)), face.Outline.Max(segment => of(segment.Start)));

    // The feature of the outside of box 1: the only face -z that looks down.
    private static async Task<Guid> Outside(PlantedObjects objects, Guid box)
        => (await Solid(objects.Session, box)).Polygons.First(face => face.Tag.Element == "-z" && face.Plane.Normal.Z.Sign < 0).Tag.Feature;

    // REP-16: ribs on the four upright sides of box 1, two sides that meet at a time.
    [NativeManifoldTheory]
    [InlineData(0, 2)]
    [InlineData(1, 3)]
    public async Task The_Four_Sides_Of_Box_1_Take_70_Ribs(int first, int second)
    {
        using var objects = new PlantedObjects();
        var body = await objects.Box1();
        var outside = await Outside(objects, body);
        var answer = Case("REP-16")["answer"]!;
        var solid = await Solid(objects.Session, body);
        var volumes = new List<Rational> { solid.Volume() };
        var rows = new List<(JsonNode Side, Guid Row)>();
        (JsonNode? Side, string Element)[] sides = [.. answer["sides"]!.AsArray().Zip(["+x", "-x", "-y", "+y"])];
        foreach (var (side, element) in new[] { sides[first], sides[second] })
        {
            var result = await objects.Session.Apply(Row(body, outside, element, Case("REP-16")["given"]!) with
            {
                CommandId = Guid.NewGuid(), DirectionX = element[1] == 'y' ? 1 : 0, DirectionY = element[1] == 'x' ? 1 : 0,
            });
            Assert.True(result.Outputs.TryGet("bodyId", out body));
            rows.Add((side!, body));
            solid = await Solid(objects.Session, body);
            volumes.Add(solid.Volume());

            Assert.Equal(Number(side!["addedVolume"]!), (volumes[^1] - volumes[^2]).ToDouble(), Near);
            Assert.Equal((long)side["copies"]!, result.Outputs.Values["copies"]);
            Assert.Equal(Number(side["pitch"]!), (double)result.Outputs.Values["pitch"]!, Near);
            Assert.Equal(Number(side["space"]!), (double)result.Outputs.Values["space"]!, Near);
            Assert.Equal(Numbers(side["cutCopies"]), Warned(result, "cutCopies"));
        }

        Assert.Equal(rows.Sum(row => Number(row.Side["addedVolume"]!)), (await Volume(objects.Session, body) - volumes[0]).ToDouble(), Near);
        Assert.Equal(Number(answer["addedVolume"]!), sides.Sum(side => Number(side.Side!["addedVolume"]!)), Near);

        // The ribs at the opening of the front stop at the length of the case.
        var tops = solid.Polygons.Where(piece => piece.Tag.Element.EndsWith("/top", StringComparison.Ordinal)).GroupBy(piece => piece.Tag).ToList();
        Assert.Equal(rows.Sum(row => (int)row.Side["copies"]!), tops.Count);
        Assert.Equal((int)answer["copies"]!, sides.Sum(side => (int)side.Side!["copies"]!));
        Assert.All(tops, face => Assert.Equal(Number(rows.Single(row => row.Row == face.Key.Feature).Side["ribLength"]!), face.SelectMany(piece => piece.Vertices).Max(vertex => vertex.Z.ToDouble()), Near));
    }

    // REP-18: a rib that is narrower than the limit of the wall is refused by the check of the walls.
    [NativeManifoldFact]
    public async Task A_Narrow_Rib_Fails_The_Check_Of_The_Walls()
    {
        using var objects = new PlantedObjects();
        var limit = await objects.Limit(Number(Case("REP-18")["given"]!["limit"]!));
        foreach (var answer in Case("REP-18")["answer"]!.AsArray())
        {
            var box = await objects.Made(new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 10 });
            var (body, _, _) = await Ribbed(objects, Row(box, box, "+z") with { Width = Number((answer!["calculatedWidth"] ?? answer["width"])!) });
            var info = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{body}", WallRequirementId = limit });
            Assert.Equal((string)answer["word"]! == "bon" ? LimitCheck.Pass : LimitCheck.Fail, info.Limits.Single().Outcome);
        }
    }

    // REP-19: a body that Rotate turned. Its edges are not exactly square to its face, and the two sides of the check are still equal.
    [NativeManifoldTheory]
    [InlineData(3.2)]
    [InlineData(0)]
    public async Task The_Ribs_Of_A_Turned_Body_Add_Their_Exact_Volume(double margin)
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(new CreateBoxCommand { SizeX = 106.4, SizeY = 66.4, SizeZ = 37.32 });
        var turned = await objects.Made(new RotateCommand { BodyId = box, Qw = 1, Qx = 2, Qy = 3, Qz = 4 });

        var (body, result, added) = await Ribbed(objects, Row(turned, box, "-y") with { DirectionX = -2, DirectionY = 2, DirectionZ = 1, Margin = margin });

        var copies = margin == 0 ? 23 : (int)Case("REP-19")["answer"]!["copies"]!;
        Assert.Equal((long)copies, result.Outputs.Values["copies"]);
        Assert.Equal(margin == 0 ? 23 * 37.32 * 0.96 : Number(Case("REP-19")["answer"]!["addedVolumeNear"]!), added, Near);
        Assert.Empty(result.Diagnostics);

        // The ribs end on the edges of the face, so no two corners are at one place. The faces are five of the box, the strips of the ribbed face
        // between the ribs, and five for each rib.
        var brep = Brep.Of(await Solid(objects.Session, body));
        Assert.True(brep.Valid);
        Assert.Equal(5 + (margin == 0 ? copies - 1 : copies + 1) + (copies * 5), brep.Faces.Count);
        AssertCornersApart(brep);
    }

    private static double Area(KernelSolid solid) => solid.Polygons.Sum(piece =>
    {
        var sum = piece.Vertices.Select((a, i) => a.Cross(piece.Vertices[(i + 1) % piece.Vertices.Count])).Aggregate((a, b) => a + b);
        return Math.Sqrt(sum.Dot(sum).ToDouble()) / 2;
    });

    private static void AssertCornersApart(Brep brep)
        => Assert.Equal(brep.Vertices.Count, brep.Vertices.Select(vertex => vertex.ToDoubles()).Select(p => (Math.Round(p.X, 6), Math.Round(p.Y, 6), Math.Round(p.Z, 6))).Distinct().Count());

    // REP-28: a bridge of the same body over the ribs 10 and 11. With the top of the plate at 10, the bridge at 0.8 misses the ribs by the rounding
    // of 10.8 only, so the two exact checks see nothing, and the row is still refused.
    [NativeManifoldTheory]
    [InlineData(0)]
    [InlineData(10)]
    public async Task A_Bridge_That_Takes_A_Part_Of_A_Rib_Refuses_The_Row(double top)
    {
        using var objects = new PlantedObjects();
        foreach (var answer in Case("REP-28")["answer"]!.AsArray())
        {
            var (plate, feature) = await Plate(objects, top);
            var legs = await objects.Joined(await objects.Block(48.2, 58.2, -5, 0, top - 10, top + 4), await objects.Block(48.2, 58.2, 37.32, 42.32, top - 10, top + 4));
            var under = Number(answer!["underside"]!);
            var body = await objects.Joined(await objects.Joined(plate, legs), await objects.Block(48.2, 58.2, -5, 42.32, top + under, top + 4));
            var command = Row(body, feature, "+z") with { CommandId = Guid.NewGuid() };

            // The two checks alone, on a bridge with no rounding.
            var (x, y, z) = (Rational.FromDouble(53.2), Rational.FromDouble(18.66), Rational.FromDouble(under));
            var solid = PlanarBoolean.Union(KernelSolid.Box(feature, x * 2, y * 2, 10).Translate(new(x, y, -5)), KernelSolid.Box(body, 10, 60, 4 - z).Translate(new(x, y, (z + 4) / 2)))!;
            var ribs = RaisedRibs.Of(command, solid).Ribs!;
            var result = PlanarBoolean.Union(solid, ribs.Kernel)!;

            Assert.Equal(Number(answer["addedVolume"]!), (result.Volume() - solid.Volume()).ToDouble(), Near);
            Assert.Equal((bool)answer["volumeCheck"]!, ribs.HasTheVolume(solid, result));
            var missing = ribs.BrokenRibs(result).Select(rib => rib.Copy).ToArray();
            if (answer["topCheck"] is { } whole)
                Assert.Equal(((bool)whole, Numbers(answer["missingTops"]).Length), (missing.Length == 0, missing.Length));
            if ((string?)answer["refused"] is not { } code)
                await Ribbed(objects, command);
            else
                Assert.Contains($"A rib goes into another shape of the body, or it touches one with its top: ribs 10 and 11. The middle of the foot of the first one is (50.848, 18.66, {top})", await Refused(objects, command, code), StringComparison.Ordinal);
        }
    }

    // Item 8, check 2, on solids with no rounding: a block that covers a part of a top, and a rib whose foot is not on the body. The volume is right
    // in the two cases.
    [Fact]
    public void A_Top_With_A_Part_Missing_And_An_Open_Foot_Are_Found()
    {
        var plate = KernelSolid.Box(Guid.NewGuid(), 20, 20, 10);
        var command = Row(Guid.NewGuid(), plate.Polygons[0].Tag.Feature, "+z") with { CommandId = Guid.NewGuid() };
        var height = Rational.FromDouble(command.Height);
        var covered = PlanarBoolean.Union(plate, KernelSolid.Box(Guid.NewGuid(), 40, 2, 2).Translate(new(0, 0, height + 6)))!;
        var shorter = KernelSolid.Box(plate.Polygons[0].Tag.Feature, 20, 19, 10);
        foreach (var body in new[] { covered, shorter })
        {
            var ribs = RaisedRibs.Of(command, plate).Ribs!;
            var result = PlanarBoolean.Union(body, ribs.Kernel)!;
            Assert.True(ribs.HasTheVolume(body, result));
            Assert.Equal([0, 1, 2, 3], ribs.BrokenRibs(result).Select(rib => rib.Copy));
        }

        // The refusal reads each of the two checks: a result with one more block, and a body that has the volume of the cover at another place.
        var whole = RaisedRibs.Of(command, plate).Ribs!;
        var far = KernelSolid.Box(Guid.NewGuid(), 40, 2, 2).Translate(new(100, 0, 0));
        Assert.Null(whole.Fault(plate, PlanarBoolean.Union(plate, whole.Kernel)));
        Assert.Equal(DiagnosticCodes.RepeatNotWhole, whole.Fault(plate, PlanarBoolean.Union(PlanarBoolean.Union(plate, far)!, whole.Kernel))?.Code);
        Assert.Contains(": ribs 0 to 3.", whole.Fault(PlanarBoolean.Union(plate, far)!, PlanarBoolean.Union(covered, whole.Kernel))?.Message, StringComparison.Ordinal);

        // A small block that goes only into the first 0.2 mm of a rib along the row, from below its top.
        var small = PlanarBoolean.Union(plate, KernelSolid.Box(Guid.NewGuid(), new Rational(2, 5), 2, new Rational(4, 5)).Translate(new(new Rational(-34, 5), 0, 5)))!;
        var beside = RaisedRibs.Of(command, plate).Ribs!;
        Assert.Contains(": rib 0.", beside.Fault(small, PlanarBoolean.Union(small, beside.Kernel))?.Message, StringComparison.Ordinal);

        // Check 3 names the ribs when each top is whole: a bar through the middle of the ribs, and a bar that touches the tops with one edge.
        var through = KernelSolid.Box(Guid.NewGuid(), 40, 2, new Rational(1, 5)).Translate(new(0, 0, 5 + (height / 2)));
        var (six, eight) = (new Rational(3, 5), new Rational(4, 5));
        var onTop = KernelSolid.Box(Guid.NewGuid(), 40, 10, 10).Rotate(new(1, 0, 0), new(0, eight, six), new(0, -six, eight)).Translate(new(0, 0, 5 + height + 7));
        foreach (var bar in new[] { through, onTop })
        {
            var body = PlanarBoolean.Union(plate, bar)!;
            var result = PlanarBoolean.Union(body, whole.Kernel);
            Assert.Contains("or it touches one with its top: ribs 0 to 3.", whole.Fault(body, result)?.Message, StringComparison.Ordinal);
        }
    }

    // Item 8, check 4: a square rib end at a sloped wall, and a rib beside the corner of a block, touch the wall with one edge only. No STEP file can
    // hold such a solid. A margin keeps the ribs away.
    [NativeManifoldFact]
    public async Task A_Rib_That_Touches_A_Wall_With_An_Edge_Only_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var inner = await objects.Made(new CreateBoxCommand { SizeX = 36, SizeY = 16, SizeZ = 20 });
        var open = await objects.Cut(await objects.Block(-20, 20, -10, 10, 0, 20), await objects.Moved(inner, 0, 0, 12));
        var row = Row(open, inner, "-z") with { DirectionY = 1 };
        Assert.Contains("touches a wall of the body with an edge only. A margin at its ends or a clearance keeps it away from the wall: ribs 0 to 6.", await Refused(objects, row, DiagnosticCodes.RepeatNotWhole), StringComparison.Ordinal);
        await Ribbed(objects, row with { MarginLow = 0.5, MarginHigh = 0.5 });
        Assert.Null((await objects.Session.Read((document, _) => StepExport.Write(document))).Error);

        // The same in a round cup.
        var bore = await objects.Made(new CreateCylinderCommand { Radius = 10, Height = 20 });
        var cup = await objects.Cut(await objects.Block(-12, 12, -12, 12, 0, 20), await objects.Moved(bore, 0, 0, 12));
        await Refused(objects, Row(cup, bore, "-z") with { Pitch = 6 }, DiagnosticCodes.RepeatNotWhole);
        await Ribbed(objects, Row(cup, bore, "-z") with { Pitch = 6, MarginLow = 6, MarginHigh = 6 });
        Assert.Null((await objects.Session.Read((document, _) => StepExport.Write(document))).Error);

        // One rib from x = 19 to 21, and a block from x = 21 and y = 15. The rib ends at y = 15, or it goes along the side of the block.
        var plate = await objects.Block(0, 40, 0, 20, -10, 0);
        var feature = (await Solid(objects.Session, plate)).Polygons[0].Tag.Feature;
        var beside = Row(await objects.Joined(plate, await objects.Block(21, 25, 15, 20, -1, 3)), feature, "+z") with { Width = 2, Mode = "count", Count = 1, Pitch = null, Clearance = 0 };
        await Refused(objects, beside with { MarginHigh = 5 }, DiagnosticCodes.RepeatNotWhole);
        await Ribbed(objects, beside);
        await objects.Session.Apply(new UndoCommand());

        // A common surface at one place does not allow an edge at another place.
        var both = await objects.Joined(beside.BodyId, await objects.Block(21, 25, 2, 6, -1, 3));
        await Refused(objects, beside with { BodyId = both, MarginHigh = 5 }, DiagnosticCodes.RepeatNotWhole);
        await Ribbed(objects, beside with { BodyId = both });

        // Walls that lean away from the floor touch a rib at its foot only, and that is right.
        var tray = await objects.Profile(20, (0, 0), (40, 0), (40, 20), (38, 20), (36, 2), (4, 2), (2, 20), (0, 20));
        var floor = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = tray })).Faces.Single(face => face.Reference.Element == "side" && Math.Abs(face.Point.Y - 2) < Near).Reference;
        var (_, _, added) = await Ribbed(objects, Row(tray, tray, "side") with { ItemId = floor.ItemId, DirectionX = 0, DirectionZ = 1 });
        Assert.Equal(4 * 32 * 0.96, added, Near);
    }

    // Item 8, check 4: a very low rib with its whole end on a straight wall is good.
    [Theory]
    [InlineData(0.001)]
    [InlineData(0.0019)]
    public void A_Low_Rib_Ends_On_A_Wall(double height)
    {
        var plate = KernelSolid.Box(Guid.NewGuid(), 20, 20, 10);
        var body = PlanarBoolean.Union(plate, KernelSolid.Box(Guid.NewGuid(), 20, 5, 10).Translate(new(0, 7, 5)))!;
        var ribs = RaisedRibs.Of(Row(Guid.NewGuid(), plate.Polygons[0].Tag.Feature, "+z") with { CommandId = Guid.NewGuid(), Height = height, Clearance = 0 }, body).Ribs!;
        Assert.Null(ribs.Fault(body, PlanarBoolean.Union(body, ribs.Kernel)));
    }

    // Item 3: two rows that meet at an edge of a turned box have the same corners there.
    [NativeManifoldFact]
    public async Task Two_Rows_Meet_At_An_Edge_Of_A_Turned_Box()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(new CreateBoxCommand { SizeX = 60, SizeY = 30, SizeZ = 20 });
        var body = await objects.Made(new RotateCommand { BodyId = box, Qw = 1, Qx = 2, Qy = 3, Qz = 4 });
        foreach (var element in new[] { "+z", "-y" })
            body = await objects.Made(Row(body, box, element) with { DirectionX = -2, DirectionY = 2, DirectionZ = 1, Pitch = 18 });

        Assert.Equal(36000 + (4 * 50 * 0.96), (await Volume(objects.Session, body)).ToDouble(), Near);
        AssertCornersApart(Brep.Of(await Solid(objects.Session, body)));
        Assert.Null((await objects.Session.Read((document, _) => StepExport.Write(document))).Error);
    }

    // The other two modes, and ribs that are much higher than the wall behind them.
    [NativeManifoldFact]
    public async Task A_Count_A_Fixed_Row_And_High_Ribs_On_A_Thin_Wall()
    {
        using var objects = new PlantedObjects();
        foreach (var (mode, pitch, count, starts) in new (string, double?, long, double[])[] { ("count", null, 5, [3.2, 11.3, 19.4, 27.5, 35.6]), ("fixed", 5, 3, [14.4, 19.4, 24.4]) })
        {
            var box = await objects.Moved(await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 20, SizeZ = 2 }), 20, 0, 0);
            var feature = (await Solid(objects.Session, box)).Polygons[0].Tag.Feature;
            var (body, result, added) = await Ribbed(objects, Row(box, feature, "+z") with { Mode = mode, Pitch = pitch, Count = count, Height = 20 });
            Assert.Equal((count, Math.Round(starts[1] - starts[0], 6)), ((long)result.Outputs.Values["copies"]!, Math.Round((double)result.Outputs.Values["pitch"]!, 6)));
            Assert.Equal(count * 1.2 * 20 * 20, added, Near);
            Assert.Equal(starts, (await Faces(objects, body, "side-a")).Select(face => Math.Round(face.Point.X, 6)).Order());
        }
    }

    // REP-30: the limits of the row, and each value that is wrong on each face.
    [NativeManifoldFact]
    public async Task A_Value_Out_Of_The_Law_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var answers = Case("REP-30")["answer"]!.AsArray();
        foreach (var answer in answers.Where(answer => answer!["face"] is not null && answer["skip"] is null))
        {
            var box = await objects.Made(new CreateBoxCommand { SizeX = Number(answer!["face"]!), SizeY = 20, SizeZ = 20 });
            var command = Row(box, box, "+z") with { Pitch = Number(answer["wish"]!) };
            if ((string?)answer["refused"] is { } code)
                await Refused(objects, command, code);
            else
                Assert.Equal((int)answer["copies"]!, RaisedRibs.Of(command, await Solid(objects.Session, box)).Ribs!.Row.Copies);
        }

        var cylinder = await objects.Made(new CreateCylinderCommand { Radius = 20, Height = 30 });
        var curved = (string)answers.Single(answer => (string)answer!["what"]! == "the face is a cylinder")!["refused"]!;
        await Refused(objects, Row(cylinder, cylinder, "side") with { DirectionX = 0, DirectionZ = 1 }, curved);

        var body = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 20, SizeZ = 20 });
        var row = Row(body, body, "+z");
        foreach (var wrong in new[]
        {
            row with { Shape = "groove" }, row with { Section = "round" }, row with { Mode = "grid", Count = 3 }, row with { Width = 0.0009 }, row with { Height = 0 }, row with { Width = double.NaN },
            row with { Margin = -1 }, row with { MarginLow = -1 }, row with { MarginHigh = -1 }, row with { Clearance = -0.1 }, row with { Margin = double.PositiveInfinity },
            row with { DirectionX = 0 }, row with { DirectionX = 0, DirectionZ = 1 }, row with { DirectionX = 1e-7, DirectionZ = 1 }, row with { DirectionY = double.NaN },
            row with { Pitch = null }, row with { Count = 3 }, row with { Mode = "count", Pitch = null }, row with { Mode = "count", Count = 3 }, row with { Mode = "fixed" },
            row with { Pitch = 1.2000001 }, row with { Pitch = -4.8 }, row with { Pitch = double.PositiveInfinity },
        })
            await Refused(objects, wrong, DiagnosticCodes.RepeatValueInvalid);
        foreach (var count in new[] { 0, long.MinValue })
            Assert.Equal("The count must be at least 1.", await Refused(objects, row with { Mode = "count", Pitch = null, Count = count }, DiagnosticCodes.RepeatValueInvalid));

        // The length of the direction says nothing.
        var solid = await Solid(objects.Session, body);
        foreach (var length in new[] { 1e-300, 1e300 })
            Assert.Equal(RaisedRibs.Of(row, solid).Ribs!.Kernel.Volume(), RaisedRibs.Of(row with { DirectionX = length }, solid).Ribs!.Kernel.Volume());

        await Refused(objects, row with { Element = "side" }, DiagnosticCodes.RepeatFaceNotFound);
        Assert.Contains("needs 1.2 mm, and the face has 0.6 mm", await Refused(objects, row with { Margin = 19.7 }, DiagnosticCodes.RepeatNoRoom), StringComparison.Ordinal);
        await Refused(objects, row with { Mode = "count", Pitch = null, Count = long.MaxValue }, DiagnosticCodes.RepeatTooMany);
        await Refused(objects, row with { Mode = "fixed", Width = 0.01, Pitch = 0.02, Count = 1001 }, DiagnosticCodes.RepeatTooMany);
        var touching = await Refused(objects, row with { Mode = "count", Pitch = null, Count = 40 }, DiagnosticCodes.RepeatNoRoom);
        Assert.Contains("40 ribs would touch: their pitch would be 0.830769 mm, and the width is 1.2 mm. There is room for 27.", touching, StringComparison.Ordinal);
        await Refused(objects, row with { MarginLow = 9, MarginHigh = 9 }, DiagnosticCodes.RepeatNoRoom);

        // The copy of a box has the names of the box, so its top gives the name on two planes.
        var copy = await objects.Made(new AddInstanceCommand { SourceId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 30, Dy = 0, Dz = 4 });
        var twoPlanes = await objects.Joined(body, await objects.Made(new MakeIndependentCommand { BodyId = copy }));
        Assert.Contains("is not one plane", await Refused(objects, row with { BodyId = twoPlanes }, DiagnosticCodes.RepeatFaceCurved), StringComparison.Ordinal);

        var mesh = await objects.MeshCube(0, 0, 0, 10);
        await Refused(objects, Row(mesh, mesh, "+z"), DiagnosticCodes.MeshUnsupported);
    }

    // REP-31: the frame and the names, on the sides y = 0 and y = 66.4 of a block with the outer sizes of box 1.
    [NativeManifoldFact]
    public async Task The_Faces_Of_A_Rib_Have_Their_Names_On_Each_Side()
    {
        using var objects = new PlantedObjects();
        var outside = await objects.Made(new CreateBoxCommand { SizeX = 106.4, SizeY = 66.4, SizeZ = 37.32 });
        var box = await objects.Moved(outside, 53.2, 33.2, 18.66);
        var answers = Case("REP-31")["answer"]!.AsArray();
        foreach (var answer in answers)
        {
            var direction = answer!["direction"]!.AsArray().Select(part => Number(part!)).ToArray();
            var high = answer["normal"] is not null;
            var command = Row(box, outside, high ? "+y" : "-y") with { DirectionX = direction[0], DirectionY = direction[1], DirectionZ = direction[2], MarginLow = 2 };
            if ((string?)answer["refused"] is { } code)
            {
                await Refused(objects, command, code);
                continue;
            }

            var body = await objects.Made(command with { CommandId = Guid.NewGuid() });
            var faces = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces;
            var tops = faces.Where(face => face.Reference.Element.EndsWith("/top", StringComparison.Ordinal)).ToList();
            Assert.Equal(Enumerable.Range(0, 22).Select(i => $"r{i}/0/top"), tops.Select(face => face.Reference.Element).OrderBy(name => int.Parse(name[1..name.IndexOf('/')], CultureInfo.InvariantCulture)));
            var first = tops.Single(face => face.Reference.Element == "r0/0/top");
            var (from, to) = high ? (0, 35.32) : (2.0, 37.32);
            Assert.Equal((3.2, 4.4, from, to), Rounded(Range(first, point => point.X), Range(first, point => point.Z)));
            var sides = new Dictionary<string, (double, double, double, double)>
            {
                ["side-a"] = (3.2, 3.2, from, to), ["side-b"] = (4.4, 4.4, from, to), ["end-a"] = high ? (3.2, 4.4, to, to) : (3.2, 4.4, from, from), ["end-b"] = high ? (3.2, 4.4, from, from) : (3.2, 4.4, to, to),
            };
            foreach (var (name, place) in sides)
            {
                var side = faces.Single(face => face.Reference.Element == $"r0/0/{name}");
                Assert.Equal(place, Rounded(Range(side, point => point.X), Range(side, point => point.Z)));
            }

            await objects.Session.Apply(new UndoCommand());
        }

        static (double, double, double, double) Rounded((double Low, double High) x, (double Low, double High) z)
            => (Math.Round(x.Low, 6), Math.Round(x.High, 6), Math.Round(z.Low, 6), Math.Round(z.High, 6));
    }

    // Item 7: the backend needs a part of each rib inside the body. A sharp edge and a thin wall give it no place.
    [NativeManifoldFact]
    public async Task A_Sharp_Edge_Needs_A_Margin_And_A_Thin_Wall_Is_Refused()
    {
        using var objects = new PlantedObjects();
        (double X, double Y)[] ramp = [(0, 0), (40, 0), (0, 20)];
        var sketch = await objects.Made(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var points = new List<Guid>();
        foreach (var (x, y) in ramp)
            points.Add(await objects.Made(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
        var lines = new List<Guid>();
        for (var i = 0; i < 3; i++)
            lines.Add(await objects.Made(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % 3] }, "lineId"));
        var wedge = await objects.Made(new ExtrudeCommand { SketchId = sketch, Distance = 30 });

        // The slope is the side of the second line. The ribs go along it, from one sharp edge to the other one.
        var row = Row(wedge, wedge, "side") with { ItemId = lines[1], DirectionX = 0, DirectionZ = 1 };
        Assert.Contains("sharper than a right angle and needs a margin: ribs 0 to 5.", await Refused(objects, row, DiagnosticCodes.RepeatNotWhole), StringComparison.Ordinal);
        await Refused(objects, row with { MarginLow = 0.21, MarginHigh = 0.19 }, DiagnosticCodes.RepeatNotWhole);
        await Ribbed(objects, row with { MarginLow = 0.21, MarginHigh = 0.21 });

        var box = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 20, SizeZ = 20 });
        var thin = await objects.Cut(box, await objects.Block(-15, 15, -8, 8, -5, 9.95));
        await Refused(objects, Row(thin, box, "+z"), DiagnosticCodes.RepeatNotWhole);
        var (body, _, _) = await Ribbed(objects, Row(thin, box, "+z") with { Height = 0.3 });

        // Item 10: a new size that makes the wall too thin keeps the last solid, with the reason.
        await objects.Session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 40, SizeY = 20, SizeZ = 19.96 });
        var record = await objects.Session.Read((document, _) => document.Bodies.Single(item => item.Handle.Id == body));
        Assert.Equal(DiagnosticCodes.FeatureSizeRebuildFailed, record.Fault?.Code);
        Assert.Contains("the body is thinner than 0.0375 mm", record.Fault!.Message, StringComparison.Ordinal);
        await Refused(objects, Row(body, box, "-z"), DiagnosticCodes.GeomBodyFaulted);
    }

    // The floor of an open box: the ribs touch the two walls at their ends, and each rib is whole.
    [NativeManifoldFact]
    public async Task The_Ribs_On_A_Floor_End_On_The_Walls()
    {
        using var objects = new PlantedObjects();
        var inner = await objects.Made(new CreateBoxCommand { SizeX = 36, SizeY = 16, SizeZ = 20 });
        var open = await objects.Cut(await objects.Block(-20, 20, -10, 10, 0, 20), await objects.Moved(inner, 0, 0, 12));

        var (body, result, added) = await Ribbed(objects, Row(open, inner, "-z"));

        var copies = (long)result.Outputs.Values["copies"]!;
        Assert.Equal(copies * 16 * 0.96, added, Near);
        Assert.Equal(copies, (await Faces(objects, body, "top")).Count);
        Assert.Empty(await Faces(objects, body, "end-a"));

        // The rounded axes of a turned box lean its walls by the last digit of a number, and the ribs are still whole.
        var area = Area(await Solid(objects.Session, body));
        await objects.Session.Apply(new UndoCommand());
        var turned = await objects.Made(new RotateCommand { BodyId = open, Qw = 1, Qx = 2, Qy = 3, Qz = 4 });
        var (ribbed, _, same) = await Ribbed(objects, Row(turned, inner, "-z") with { DirectionX = -2, DirectionY = 2, DirectionZ = 1 });
        Assert.Equal(added, same, Near);
        var solid = await Solid(objects.Session, ribbed);
        var brep = Brep.Of(solid);
        Assert.True(brep.Valid);
        AssertCornersApart(brep);

        // A slit between a rib and its wall would keep the two surfaces, in the kernel or in the triangles.
        var mesh = (await objects.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = ribbed })).Result!;
        Assert.Equal(area, Area(solid), Near);
        Assert.Equal(area, Area(KernelSolid.Mesh(ribbed, "mesh", [.. Enumerable.Range(0, mesh.Positions.Length / 3).Select(i => Vector3R.FromDoubles(mesh.Positions[3 * i], mesh.Positions[(3 * i) + 1], mesh.Positions[(3 * i) + 2]))], [.. mesh.Indices.Select(i => (int)i)])), Near);
        Assert.Null((await objects.Session.Read((document, _) => StepExport.Write(document))).Error);

        // A wall that is lower than the ribs takes nothing from them.
        var bar = await objects.Joined(await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 20, SizeZ = 4 }), await objects.Block(-20, 20, 10, 12, -2, 2.8));
        var box = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = bar })).Faces.Single(face => face.Reference.Element == "+z" && Math.Abs(face.Point.Z - 2) < Near).Reference.FeatureId;
        await Ribbed(objects, Row(bar, box, "+z"));
    }

    // A sloped edge makes a rib shorter or leaves no place for it. The warning names these ribs apart from the ribs at an opening.
    [NativeManifoldFact]
    public async Task The_Warning_Names_The_Ribs_At_A_Sloped_Edge_Apart()
    {
        using var objects = new PlantedObjects();
        var plate = await objects.Profile(5, (0, 0), (60, 0), (40, 20), (0, 20));
        var slot = await objects.Cut(plate, await objects.Block(10, 13, 5, 25, -5, 10));

        var (_, result, _) = await Ribbed(objects, Row(slot, plate, "end") with { Margin = 0 });

        var warning = Assert.Single(result.Diagnostics);
        Assert.Equal(Severity.Warning, warning.Severity);
        Assert.Equal("Not each rib is whole: an opening of the face cuts rib 2; a sloped edge of the face makes shorter ribs 8 to 11; a sloped edge of the face leaves no place for rib 12. The first rib is 0.", warning.Message);
        Assert.Equal([2], Warned(result, "cutCopies"));
        Assert.Equal([8, 9, 10, 11], Warned(result, "shorterCopies"));
        Assert.Equal([12], Warned(result, "noPlaceCopies"));

        // A new size gives the warning again, with its numbers.
        var box = await objects.Made(new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 10 });
        var holed = await objects.Cut(box, await objects.Block(-10.5, -5.5, -2, 2, -20, 20));
        (_, result, _) = await Ribbed(objects, Row(holed, box, "+z"));
        Assert.Equal([0], Warned(result, "cutCopies"));
        var larger = await objects.Session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 21, SizeY = 20, SizeZ = 10 });
        Assert.Equal(CommandStatus.Applied, larger.Status);
        Assert.Equal([0], Warned(larger, "cutCopies"));
    }

    // Item 5: one flat facet of a cylinder or of a torus is one plane, and the face is still curved.
    [NativeManifoldFact]
    public async Task One_Facet_Of_A_Curve_Is_A_Curved_Face()
    {
        using var objects = new PlantedObjects();
        var cylinder = await objects.Made(new CreateCylinderCommand { Radius = 20, Height = 30 });
        var strip = await objects.Made(new IntersectCommand { FirstBodyId = cylinder, SecondBodyId = await objects.Block(10, 30, 0.1, 0.3, -15, 15) });
        Assert.Single((await Solid(objects.Session, strip)).Polygons.Where(piece => piece.Tag.Element == "side").Select(piece => piece.Plane).Distinct());
        await Refused(objects, Row(strip, cylinder, "side") with { DirectionX = 0, DirectionZ = 1, Width = 0.01, Height = 0.01, Margin = 0 }, DiagnosticCodes.RepeatFaceCurved);

        // The side of a cylinder stays curved after a row on its end.
        var (ended, _, _) = await Ribbed(objects, Row(strip, cylinder, "+z") with { DirectionX = 0, DirectionY = 1, Width = 0.05, Height = 0.05, Margin = 0, Pitch = 0.1 });
        Assert.Contains(new FaceTag(cylinder, "side"), await objects.Session.Read((document, _) => KernelProjection.CurvesOf(KernelWalk.Of(SectionView.Live(document)), ended)));

        // The one facet of a torus: a box whose top has the name of the face of a torus, because the cut of a real torus takes seconds.
        var facet = KernelSolid.Box(strip, 40, 20, 20).Retagged(tag => tag.Element == "+z" ? new FaceTag(tag.Feature, "surface") : tag);
        Assert.Equal(DiagnosticCodes.RepeatFaceCurved, await objects.Session.Read((document, _) => RaisedRibs.Made(Row(strip, strip, "surface"), facet, KernelWalk.Of(SectionView.Live(document))).Code));
    }

    // Item 1: the new body keeps what the person gave to the body. A datum on a face that a rib covers gets a fault (ADR-0059).
    [NativeManifoldFact]
    public async Task The_Body_Keeps_Its_Name_Its_Place_And_Its_Role()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(new CreateBoxCommand { SizeX = 1.2, SizeY = 10, SizeZ = 5 });
        var covered = await objects.Made(new CreateDatumCommand { FeatureId = box, Element = "+z" }, "datumId");
        var side = await objects.Made(new CreateDatumCommand { FeatureId = box, Element = "+y" }, "datumId");
        foreach (var command in new Command[]
        {
            new RenameBodyCommand { BodyId = box, NewName = "Lid" }, new SetBodyVisibilityCommand { BodyId = box, Visible = false }, new SetBodyRoleCommand { BodyId = box, Role = "context" },
            new PlaceBodyCommand { BodyId = box, Qw = 0, Qx = 1, Qy = 0, Qz = 0, Dx = 1, Dy = 2, Dz = 3 },
        })
            Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(command)).Status);
        var before = await objects.Session.Read((document, _) => document.Bodies.Single());

        var body = await objects.Made(Row(box, box, "+z") with { Margin = 0 });

        var after = await objects.Session.Read((document, _) => document.Bodies.Single());
        Assert.Equal((body, "Lid", false, before.Placement, before.Role), (after.Handle.Id, after.Name, after.Visible, after.Placement, after.Role));
        Assert.Equal(60 + (1.2 * 0.8 * 10), (await Volume(objects.Session, body)).ToDouble(), Near);
        var datums = await objects.Session.Read((document, _) => document.Datums.ToDictionary(datum => datum.Id));
        Assert.NotNull(datums[covered].Fault);
        Assert.Null(datums[side].Fault);

        // A joint and an instance follow the body through the row, as through a cut.
        Assert.Equal((body, true), await objects.Session.Read((document, _) => KernelProjection.End(KernelWalk.Of(SectionView.Live(document)).Graph, box)));
    }

    // Item 10: the row follows a new size, undo, redo, and a save with an open. A size with no room keeps the last solid.
    [NativeManifoldFact]
    public async Task The_Row_Follows_A_New_Size_An_Undo_And_An_Open()
    {
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, path);
            var (box, body) = (Guid.NewGuid(), Guid.NewGuid());
            await Applied(session, new CreateBoxCommand { CommandId = box, SizeX = 106.4, SizeY = 66.4, SizeZ = 37.32 });
            await Applied(session, Row(box, box, "-y") with { CommandId = body });
            await Applied(session, new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 1, Qz = 0, Dx = 5, Dy = 6, Dz = 7 });
            var (small, large) = (106.4 * 66.4 * 37.32, 146.4 * 66.4 * 37.32);
            Assert.Equal(small + 788.1984, (await Volume(session, body)).ToDouble(), Near);

            await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 146.4, SizeY = 66.4, SizeZ = 37.32 });
            Assert.Equal(large + 1074.816, (await Volume(session, body)).ToDouble(), Near);
            await Applied(session, new UndoCommand());
            Assert.Equal(small + 788.1984, (await Volume(session, body)).ToDouble(), Near);
            await Applied(session, new RedoCommand());
            Assert.Equal(large + 1074.816, (await Volume(session, body)).ToDouble(), Near);

            await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 7, SizeY = 66.4, SizeZ = 37.32 });
            var record = await session.Read((document, _) => document.Bodies.Single());
            Assert.Equal(DiagnosticCodes.FeatureSizeRebuildFailed, record.Fault?.Code);
            Assert.Contains("needs 1.2 mm, and the face has 0.6 mm", record.Fault!.Message, StringComparison.Ordinal);
            await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 106.4, SizeY = 66.4, SizeZ = 37.32 });
            var bodies = await session.Read((document, _) => document.Bodies.ToList());
            session.Close();

            using var second = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(second));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            Assert.Equal(small + 788.1984, (await Volume(opened, body)).ToDouble(), Near);
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }

        static async Task Applied(DocumentSession session, Command command)
        {
            var result = await session.Apply(command);
            Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        }
    }
}
