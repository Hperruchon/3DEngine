using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Export;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;
using Design.Tests.Export;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;
using Design.Tests.Rounds;

namespace Design.Tests.Hollow;

// ADR-0608 (row B4.2, TASK-1211): a hollow contour and a hollow body with rounds, against the answers that were written before the code
// (Design.Tests/Hollow/Cases). Each volume is read from the owned kernel, from the triangles of the backend and from the closed form.
public sealed class HollowContourTests
{
    private const double Near = 1e-6;
    private const double NearArc = 1e-3;

    private static readonly (double X, double Y, double R)[] Corner = [(0, 0, 0), (60, 0, 0), (60, 30, 0), (30, 30, 0), (30, 60, 0), (0, 60, 0)];
    private static readonly (double X, double Y, double R)[] Neck =
        [(-50, -20, 0), (-10, -20, 0), (-10, -5, 0), (10, -5, 0), (10, -20, 0), (50, -20, 0), (50, 20, 0), (10, 20, 0), (10, 5, 0), (-10, 5, 0), (-10, 20, 0), (-50, 20, 0)];

    private static JsonNode Read(string file) => JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Hollow", "Cases", file))!;

    private static JsonNode Case(string file, string list, string id)
    {
        var cases = Read(file)[list]!;
        return (cases is JsonArray direct ? direct : cases["cases"]!.AsArray()).Single(item => (string)item!["id"]! == id)!;
    }

    private static HollowBodyCommand Command(Guid body, JsonNode given) => Hollow(body, (double)given["thickness"]!, (string)given["open"]![0]!, (string)given["keep"]!);

    private static HollowBodyCommand Hollow(Guid body, double thickness, string open, string keep)
        => new() { CommandId = Guid.NewGuid(), BodyId = body, Thickness = thickness, OpenFaces = open, Keep = keep };

    private static (double X, double Y, double R)[] Rectangle(double x, double y, double r) => [(-x / 2, -y / 2, r), (x / 2, -y / 2, r), (x / 2, y / 2, r), (-x / 2, y / 2, r)];

    // A counter-clockwise contour from its corners, each with the radius of its arc or zero.
    private static SketchRecord Sketch((double X, double Y, double R)[] corners)
    {
        List<SketchPoint> points = [];
        List<SketchLine> lines = [];
        List<SketchArc> arcs = [];
        Guid Point(double x, double y)
        {
            if (points.FirstOrDefault(point => Math.Abs(point.X - x) + Math.Abs(point.Y - y) < 1e-9) is { } known)
                return known.Id;
            points.Add(new SketchPoint(Guid.NewGuid(), x, y));
            return points[^1].Id;
        }

        var ends = corners.Select((corner, i) =>
        {
            var (before, after) = (corners[(i + corners.Length - 1) % corners.Length], corners[(i + 1) % corners.Length]);
            var ((ax, ay), (bx, by)) = (Unit(before.X - corner.X, before.Y - corner.Y), Unit(after.X - corner.X, after.Y - corner.Y));
            var turn = (by * ax) - (bx * ay);
            var dot = (ax * bx) + (ay * by);
            var cut = corner.R * Math.Sqrt((1 + dot) / (1 - dot));
            var ((sx, sy), (ex, ey)) = ((corner.X + (ax * cut), corner.Y + (ay * cut)), (corner.X + (bx * cut), corner.Y + (by * cut)));
            var convex = turn < 0;
            var (from, to) = (Point(sx, sy), Point(ex, ey));
            if (corner.R > 0)
            {
                var (nx, ny) = convex ? (ay, -ax) : (-ay, ax);
                var centre = new SketchPoint(Guid.NewGuid(), sx + (nx * corner.R), sy + (ny * corner.R));
                points.Add(centre);
                arcs.Add(new SketchArc(Guid.NewGuid(), centre.Id, convex ? from : to, convex ? to : from));
            }

            return (From: from, To: to);
        }).ToList();
        for (var i = 0; i < ends.Count; i++)
        {
            if (ends[i].To != ends[(i + 1) % ends.Count].From)
                lines.Add(new SketchLine(Guid.NewGuid(), ends[i].To, ends[(i + 1) % ends.Count].From));
        }

        return new SketchRecord(Guid.NewGuid(), Datums.XY.Id, null, points, lines, [], arcs, []);
        static (double X, double Y) Unit(double x, double y) => (x / Math.Sqrt((x * x) + (y * y)), y / Math.Sqrt((x * x) + (y * y)));
    }

    private static async Task<Guid> Extruded(PlantedObjects objects, double height, SketchRecord drawn, Guid? datum = null)
    {
        var sketch = await objects.Made(new CreateSketchCommand { DatumId = datum ?? Datums.XY.Id }, "sketchId");
        var points = new Dictionary<Guid, Guid>();
        foreach (var point in drawn.Points)
            points[point.Id] = await objects.Made(new AddSketchPointCommand { SketchId = sketch, X = point.X, Y = point.Y }, "pointId");
        foreach (var line in drawn.Lines)
            await objects.Made(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[line.Start], EndPointId = points[line.End] }, "lineId");
        foreach (var arc in drawn.Arcs)
            await objects.Made(new AddSketchArcCommand { SketchId = sketch, CenterPointId = points[arc.Center], StartPointId = points[arc.Start], EndPointId = points[arc.End] }, "arcId");
        return await objects.Made(new ExtrudeCommand { SketchId = sketch, Distance = height });
    }

    // Two lines of 60 and two half circles of radius 20.
    private static SketchRecord Slot()
    {
        SketchPoint[] points = [.. new[] { (-30.0, -20.0), (30, -20), (30, 20), (-30, 20), (30, 0), (-30, 0) }.Select(at => new SketchPoint(Guid.NewGuid(), at.Item1, at.Item2))];
        return new SketchRecord(
            Guid.NewGuid(), Datums.XY.Id, null, points, [new(Guid.NewGuid(), points[0].Id, points[1].Id), new(Guid.NewGuid(), points[2].Id, points[3].Id)], [],
            [new(Guid.NewGuid(), points[4].Id, points[1].Id, points[2].Id), new(Guid.NewGuid(), points[5].Id, points[3].Id, points[0].Id)], []);
    }

    private static readonly string[] Upright = ["+x/+y", "+x/-y", "-x/+y", "-x/-y"];
    private static readonly string[] Low = ["+x/-z", "-x/-z", "+y/-z", "-y/-z"];
    private static readonly string[] High = ["+x/+z", "-x/+z", "+y/+z", "-y/+z"];

    private static Task<Guid> Rounded(PlantedObjects objects, Guid body, Guid faces, double radius, params string[] edges) => objects.Made(new RoundEdgesCommand
    {
        BodyId = body, Radius = radius, Edges = string.Join('|', edges.Select(edge => string.Join(',', edge.Split('/').Select(face => EdgeCases.Face(faces, face))))),
    });

    private static async Task<Guid> RoundBox(PlantedObjects objects, double x, double y, double z, double radius, params string[] edges)
    {
        var box = await objects.Made(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z });
        return await Rounded(objects, box, box, radius, edges);
    }

    private static Task<Guid> First(PlantedObjects objects, string id) => id switch
    {
        "HOL-H09" => Extruded(objects, 32, Sketch(Rectangle(104, 64, 5))),
        "HOL-H10" => Extruded(objects, 30, Sketch(Rectangle(100, 60, 3))),
        "HOL-H11" => Extruded(objects, 32, Sketch(Rectangle(104, 64, 1.5))),
        "HOL-H12" => Extruded(objects, 32, Sketch(Rectangle(104, 64, 2))),
        "HOL-H13" => Extruded(objects, 25, Slot()),
        "HOL-H14" or "HOL-N19" => Extruded(objects, 20, Sketch(Corner)),
        "HOL-H15" => Extruded(objects, 20, Sketch([.. Corner.Select(corner => corner is (30, 30, _) ? (30, 30, 3) : corner)])),
        "HOL-H16" => RoundBox(objects, 104, 64, 32, 5, [.. Upright, .. Low]),
        "HOL-H17" => Extruded(objects, 20, Sketch([(0, 0, 0), (40, 0, 0), (0, 30, 0)])),
        "HOL-H18" or "HOL-N22" => RoundBox(objects, 104, 64, 32, 1, [.. Upright, .. Low, .. High]),
        "HOL-N17" => RoundBox(objects, 104, 64, 32, 5, [.. Upright, .. Low, .. High]),
        "HOL-N18" => RoundBox(objects, 104, 64, 32, 2, [.. Upright, .. Low, .. High]),
        "HOL-N20" => Extruded(objects, 20, Sketch(Neck)),
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
    };

    private static Task<KernelSolid> Solid(PlantedObjects objects, Guid body)
        => objects.Session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid!);

    // The volume of the facets. The mesh of the backend and its centre agree with the solid of the kernel and with the closed form.
    private static async Task<(double Facets, MassProperties Mass)> Volumes(PlantedObjects objects, Guid body, double nearCentre = 0.02)
    {
        var exact = (await Solid(objects, body)).Volume().ToDouble();
        var mesh = (await objects.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = body })).Result!;
        Assert.Equal(exact, ManifoldTessellationTests.SignedVolume(mesh), 0.01);
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body });
        Assert.False(mass.Facets);
        var centre = await Solid(objects, body) is var solid ? Centre(solid) : default;
        Assert.Equal(centre.X, mass.Centre.X, nearCentre);
        Assert.Equal(centre.Y, mass.Centre.Y, nearCentre);
        Assert.Equal(centre.Z, mass.Centre.Z, nearCentre);
        return (exact, mass);
    }

    private static (double X, double Y, double Z) Centre(KernelSolid solid)
    {
        var (sum, volume) = (new double[3], 0.0);
        foreach (var corners in solid.Polygons.Select(polygon => polygon.Vertices.Select(vertex => vertex.ToDoubles()).ToList()))
        {
            for (var i = 1; i + 1 < corners.Count; i++)
            {
                var (a, b, c) = (corners[0], corners[i], corners[i + 1]);
                var part = ((a.X * ((b.Y * c.Z) - (b.Z * c.Y))) - (a.Y * ((b.X * c.Z) - (b.Z * c.X))) + (a.Z * ((b.X * c.Y) - (b.Y * c.X)))) / 6;
                volume += part;
                sum[0] += part * (a.X + b.X + c.X) / 4;
                sum[1] += part * (a.Y + b.Y + c.Y) / 4;
                sum[2] += part * (a.Z + b.Z + c.Z) / 4;
            }
        }

        return (sum[0] / volume, sum[1] / volume, sum[2] / volume);
    }

    private static void AssertRange(JsonNode given, string name, IEnumerable<KernelPolygon> polygons)
    {
        var points = polygons.SelectMany(polygon => polygon.Vertices).Select(corner => corner.ToDoubles()).ToList();
        double[] found = [points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z), points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z)];
        var wanted = given[name + "From"]!.AsArray().Concat(given[name + "To"]!.AsArray()).Select(value => (double)value!);
        Assert.All(wanted.Zip(found), pair => Assert.Equal(pair.First, pair.Second, Near));
    }

    [NativeManifoldTheory]
    [InlineData("HOL-H09")]
    [InlineData("HOL-H10")]
    [InlineData("HOL-H11")]
    [InlineData("HOL-H12")]
    [InlineData("HOL-H13")]
    [InlineData("HOL-H14")]
    [InlineData("HOL-H15")]
    [InlineData("HOL-H16")]
    [InlineData("HOL-H17")]
    [InlineData("HOL-H18")]
    public async Task The_Hollow_Is_The_One_Of_The_Case(string id)
    {
        using var objects = new PlantedObjects();
        var given = Case("hollow.json", "cases", id);
        var first = await First(objects, id);
        var command = Command(first, given);
        var result = await objects.Session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, result.Error?.Message);
        var body = command.CommandId;

        // A sharp corner is said, and it is said for these cases only.
        var said = result.Diagnostics.Where(diagnostic => diagnostic.Code == DiagnosticCodes.HollowSharpCorner).ToList();
        Assert.Equal(given["saysSharpCorner"] is not null, said.Count == 1);
        if (said.Count == 1)
            Assert.Contains(FormattableString.Invariant($"radius of {(double)given["outsideRadius"]!} mm is not larger than the wall of 2 mm"), said[0].Message, StringComparison.Ordinal);

        var solid = await Solid(objects, body);
        var space = solid.Polygons.Where(polygon => polygon.Tag.Feature == ((string)given["keep"]! == "inside" ? first : body)).ToList();
        AssertRange(given, "outside", solid.Polygons);
        AssertRange(given, "space", space);
        var (facets, mass) = await Volumes(objects, body);
        Assert.Equal((double)(given["volume"] ?? given["volumeTrue"])!, mass.Volume, Near);
        if ((given["volume"] ?? given["volumeFacets"]) is { } wanted)
            Assert.Equal((double)wanted, facets, NearArc);
        if (given["volumeInterval"] is { } interval)
            Assert.InRange(facets, (double)interval[0]!, (double)interval[1]!);
        if (given["spacePoints"] is { } list)
        {
            var corners = System.Text.RegularExpressions.Regex.Matches((string)list!, @"\(([\d.]+),([\d.]+)\)").Select(at => (double.Parse(at.Groups[1].Value), double.Parse(at.Groups[2].Value))).ToHashSet();
            var found = space.SelectMany(polygon => polygon.Vertices).Select(vertex => vertex.ToDoubles()).Select(at => (Math.Round(at.X, 6), Math.Round(at.Y, 6))).ToHashSet();
            Assert.Superset(corners, found);
        }

        // ADR-0608 item 6: the file for other tools has the true arcs and balls of the two sides of the wall.
        if ((id == "HOL-H09" ? (8, 0) : id == "HOL-H16" ? (16, 8) : id == "HOL-H18" ? (12, 8) : default) is var (cylinders, balls) && cylinders > 0)
        {
            var file = StepReader.Parse((await objects.Session.ReadGeometry((document, _) => StepExport.Write(document))).Content!);
            Assert.Equal((cylinders, balls), (file.Count("CYLINDRICAL_SURFACE"), file.Count("SPHERICAL_SURFACE")));
        }
    }

    [NativeManifoldTheory]
    [InlineData("HOL-N17")]
    [InlineData("HOL-N18")]
    [InlineData("HOL-N19")]
    [InlineData("HOL-N20")]
    [InlineData("HOL-N21")]
    [InlineData("HOL-N22")]
    public async Task The_Refusal_Is_The_One_Of_The_Case(string id)
    {
        using var objects = new PlantedObjects();
        var given = Case("refusals.json", "cases", id);
        var body = id == "HOL-N21" ? await objects.Cut(await First(objects, "HOL-H09"), await objects.Bar(10, 0, 0, -20, 60)) : await First(objects, id);
        Assert.Contains((string?)given["reasonSays"] ?? "", await Refused(objects, Command(body, given), (string)given["code"]!), StringComparison.Ordinal);
    }

    private static async Task<string> Refused(PlantedObjects objects, Command command, string code)
    {
        var before = await objects.Session.Read((document, _) => document.Version);
        var result = await objects.Session.Apply(command);
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Equal(before, await objects.Session.Read((document, _) => document.Version));
        return result.Error!.Message;
    }

    // ADR-0608 items 1 to 3: the refusals that no case has.
    [NativeManifoldFact]
    public async Task A_Shape_Out_Of_The_Law_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var plate = await Extruded(objects, 30, Sketch(Rectangle(40, 30, 3)));
        Assert.Contains("only its ends", await Refused(objects, Hollow(plate, 2, "side", "outside"), DiagnosticCodes.HollowForm), StringComparison.Ordinal);
        Assert.Contains("no face '+x'", await Refused(objects, Hollow(plate, 2, "+x", "outside"), DiagnosticCodes.HollowInvalid), StringComparison.Ordinal);
        Assert.Contains("no space along z", await Refused(objects, Hollow(plate, 30, "+z", "outside"), DiagnosticCodes.HollowInvalid), StringComparison.Ordinal);
        await Refused(objects, Hollow(plate, 15, "+z|-z", "outside"), DiagnosticCodes.HollowInvalid);

        // An arc that does not touch its neighbour on one line has no arc of one radius on the other side of the wall.
        var (bulge, _) = await EdgeCases.Extruded(objects, [(0, 0), (40, 0), (40, 30), (0, 30)], 10, arc: 1, centreX: 30, centreY: 15);
        await Refused(objects, Hollow(bulge, 1, "+z", "outside"), DiagnosticCodes.HollowForm);

        // The arc in the notch grows until it is as large as the arm.
        var notch = await First(objects, "HOL-H15");
        await Refused(objects, Hollow(notch, 14.9999, "+z", "outside"), DiagnosticCodes.HollowInvalid);
    }

    // ADR-0608 items 2 and 3: each limit of the walls, by its own reason. The neck of the contour is 10 wide.
    [Fact]
    public void Each_Limit_Of_The_Walls_Has_Its_Reason()
    {
        static string? Fault((double X, double Y, double R)[] corners, double distance) => HollowContour.Read(Sketch(corners)).Contour!.Offset(distance, 0.001).Fault;
        Assert.Contains("come together", Fault(Neck, -6)!, StringComparison.Ordinal);
        Assert.Contains("leave no space", Fault(Neck, -5)!, StringComparison.Ordinal);
        Assert.Contains("leave no space", Fault(Neck, -4.9996)!, StringComparison.Ordinal);
        Assert.Null(Fault(Neck, -4.999));

        // The mouth of the pocket is 10 wide, and the pocket behind it is 30 wide.
        (double X, double Y, double R)[] pocket = [(0, 0, 0), (60, 0, 0), (60, 40, 0), (35, 40, 0), (35, 30, 0), (45, 30, 0), (45, 10, 0), (15, 10, 0), (15, 30, 0), (25, 30, 0), (25, 40, 0), (0, 40, 0)];
        Assert.Contains("leave no space", Fault(pocket, 4.9996)!, StringComparison.Ordinal);
        Assert.Null(Fault(pocket, 4.999));

        // The side of the chamfer is 1.41 long, and walls of 2 need 1.66 of it.
        (double X, double Y, double R)[] chamfer = [(0, 0, 0), (40, 0, 0), (40, 29, 0), (39, 30, 0), (0, 30, 0)];
        Assert.Contains("too short", Fault(chamfer, -2)!, StringComparison.Ordinal);
        Assert.Null(Fault(chamfer, -1.5));

        Assert.Contains("too narrow for a wall", Fault([(0, 0, 0), (60, 0, 0), (60, 3, 0)], 0.3)!, StringComparison.Ordinal);
        Assert.Contains("leaves a radius under", Fault(Rectangle(40, 30, 2.0005), -2)!, StringComparison.Ordinal);
        Assert.Null(Fault(Rectangle(40, 30, 2.0011), -2));
    }

    // ADR-0608 item 1: a round of a box has the same limit as an arc, a copy of an extrude is not read, and a sketch that is not solved has no walls.
    [NativeManifoldFact]
    public async Task A_Body_That_The_Law_Does_Not_Read_Has_No_Walls()
    {
        using var objects = new PlantedObjects();
        Assert.Contains("leaves a radius under", await Refused(objects, Hollow(await RoundBox(objects, 40, 30, 20, 2.0005, Upright), 2, "+z", "outside"), DiagnosticCodes.HollowInvalid), StringComparison.Ordinal);
        var plate = await Extruded(objects, 20, Sketch(Rectangle(40, 30, 3)));
        var copy = await objects.Made(new MakeIndependentCommand { BodyId = await objects.Made(new AddInstanceCommand { SourceId = plate, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 60, Dy = 0, Dz = 0 }) });
        Assert.Contains("is not one", await Refused(objects, Hollow(copy, 2, "+z", "outside"), DiagnosticCodes.HollowForm), StringComparison.Ordinal);

        var body = await objects.Made(Hollow(plate, 2, "+z", "inside"));
        var sketch = await objects.Session.Read((document, _) => document.Sketches.Single());
        foreach (var length in new[] { 34.0, 30.0 })
            await EdgeCases.Applied(objects.Session, new AddSketchConstraintCommand { SketchId = sketch.Id, Kind = "distance", First = sketch.Lines[0].Id, Value = length });
        var (solid, why) = await objects.Session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body) is var found ? (found.Solid, found.Reason) : default);
        Assert.Null(solid);
        Assert.Contains("is not solved", why, StringComparison.Ordinal);
    }

    // ADR-0608 item 5: a round on the open rim only has no corner on the other side of the wall. With one more edge it has.
    [NativeManifoldTheory]
    [InlineData(0, "+x/+z")]
    [InlineData(1, "+x/+z", "-x/-z")]
    public async Task A_Round_On_The_Open_Rim_Has_No_Sharp_Corner(int said, params string[] edges)
    {
        using var objects = new PlantedObjects();
        var result = await objects.Session.Apply(Hollow(await RoundBox(objects, 104, 64, 32, 1, edges), 2, "+z", "outside"));
        Assert.True(result.Status == CommandStatus.Applied, result.Error?.Message);
        Assert.Equal(said, result.Diagnostics.Count(diagnostic => diagnostic.Code == DiagnosticCodes.HollowSharpCorner));
    }

    // The end '+z' of an extrude is at its end for a height above zero, and at the plane of its sketch below zero.
    [NativeManifoldTheory]
    [InlineData(20, "+z", "end")]
    [InlineData(-20, "+z", "start")]
    [InlineData(-20, "-z", "end")]
    public async Task A_Round_On_The_Rim_Of_An_Extrude_Is_Refused(double height, string open, string element)
    {
        using var objects = new PlantedObjects();
        var plate = await Extruded(objects, height, Sketch(Rectangle(40, 30, 0)));
        var side = await objects.Session.Read((document, _) => document.Sketches.Single().Lines[0].Id);
        var rounded = await objects.Made(new RoundEdgesCommand { BodyId = plate, Radius = 3, Edges = $"{EdgeCases.Face(plate, element)},{EdgeCases.Face(plate, "side", side)}" });
        Assert.Contains("the rim of the wall", await Refused(objects, Hollow(rounded, 2, open, "inside"), DiagnosticCodes.HollowForm), StringComparison.Ordinal);
        await objects.Made(Hollow(rounded, 2, open == "+z" ? "-z" : "+z", "inside"));
    }

    // ADR-0608 item 1: the walls are in the directions of the contour, after a move, a turn and a new place, for each side of the plane of the sketch.
    [NativeManifoldTheory]
    [InlineData(32, "+z", "outside")]
    [InlineData(-32, "+z", "outside")]
    [InlineData(-32, "-z", "outside")]
    [InlineData(32, "-z", "inside")]
    [InlineData(-32, "+z|-z", "inside")]
    public async Task A_Moved_Contour_Has_The_Volume_Of_Its_Walls(double height, string open, string keep)
    {
        using var objects = new PlantedObjects();
        var plate = await Extruded(objects, height, Sketch(Rectangle(104, 64, 5)), Datums.YZ.Id);
        var side = await objects.Session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), plate).Solid!.Polygons.First(polygon => polygon.Tag.Element == "side").Tag);
        var moved = await objects.Made(new RotateCommand { BodyId = await objects.Made(new TranslateCommand { BodyId = plate, Dx = 5, Dy = 1, Dz = 0 }), Qw = 0.8, Qx = 0.6, Qy = 0, Qz = 0 });
        await EdgeCases.Applied(objects.Session, new PlaceBodyCommand { BodyId = moved, Qw = 0.6, Qx = 0, Qy = 0.8, Qz = 0, Dx = 1, Dy = 2, Dz = 3 });
        var body = await objects.Made(Hollow(moved, 2, open, keep));

        var sign = keep == "inside" ? 1 : -1;
        double Area(double more) => ((104 + (2 * more)) * (64 + (2 * more))) - ((4 - Math.PI) * (5 + more) * (5 + more));
        var floors = 2 - open.Split('|').Length;
        var (whole, space) = keep == "inside" ? (Area(2) * (32 + (2 * floors)), Area(0) * 32) : (Area(0) * 32, Area(-2) * (32 - (2 * floors)));
        Assert.Equal(whole - space, (await Volumes(objects, body)).Mass.Volume, NearArc);

        // The open end has no face over the space: the face of the kept body at that end is a rim, and the other end is whole.
        var ends = (await Solid(objects, body)).Polygons.Where(polygon => polygon.Tag.Element is "start" or "end").Select(polygon => polygon.Tag).Distinct().Count();
        Assert.Equal(2 + floors, ends);
        Assert.Equal(sign, keep == "inside" ? 1 : -1);
        Assert.Contains((await Solid(objects, body)).Polygons, polygon => polygon.Tag == side);
    }

    // The stop condition of the row: a height that leaves no space keeps the last good shape, says it, and gives no verdict "good".
    [NativeManifoldFact]
    public async Task An_Impossible_Height_Keeps_The_Last_Good_Shape()
    {
        using var objects = new PlantedObjects();
        var changed = Case("hollow.json", "changes", "HOL-C09");
        var plate = await First(objects, "HOL-H09");
        var body = await objects.Made(Command(plate, Case("hollow.json", "cases", "HOL-H09")));
        await EdgeCases.Applied(objects.Session, new SetExtrudeDistanceCommand { ExtrudeId = plate, Distance = 2 });
        var fault = await objects.Session.Read((document, _) => document.Bodies.Single().Fault);
        Assert.Equal((string)changed["fault"]!, fault?.Code);
        Assert.Contains("no space along z: 0 mm", fault!.Message, StringComparison.Ordinal);
        var mesh = (await objects.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = body })).Result!;
        Assert.Equal((double)changed["shownVolumeFacets"]!, ManifoldTessellationTests.SignedVolume(mesh), NearArc);
        var limits = new CheckWallsAndGapsQuery { WallRequirementId = await objects.Limit(1.2), GapRequirementId = await objects.Limit(0.07) };
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, (await objects.Session.Query<WallsAndGapsInfo>(limits)).Error?.Code);
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, (await objects.Session.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = body })).Error?.Code);

        await EdgeCases.Applied(objects.Session, new SetExtrudeDistanceCommand { ExtrudeId = plate, Distance = 42 });
        Assert.Null(await objects.Session.Read((document, _) => document.Bodies.Single().Fault));
        Assert.Equal(((6656 - ((4 - Math.PI) * 25)) * 42) - ((6000 - ((4 - Math.PI) * 9)) * 40), (await Volumes(objects, body)).Mass.Volume, NearArc);
    }

    // The walls and the two radii follow a new size of a box with rounds.
    [NativeManifoldFact]
    public async Task The_Rounds_Follow_A_New_Size()
    {
        using var objects = new PlantedObjects();
        var rounded = await RoundBox(objects, 90, 50, 40, 5, Upright);
        var body = await objects.Made(Hollow(rounded, 2, "+z", "outside"));
        var box = await objects.Session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid!.Polygons.First(polygon => polygon.Tag.Element == "-z" && polygon.Tag.Feature != body).Tag.Feature);
        await EdgeCases.Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 104, SizeY = 64, SizeZ = 32 });
        Assert.Equal(32537.044106, (await Volumes(objects, body)).Mass.Volume, Near);
    }

    // HOL-W07: the two ways to make the same wall with one round before the hollow.
    [NativeManifoldTheory]
    [InlineData(100, 60, 30, 1, "inside")]
    [InlineData(104, 64, 32, 3, "outside")]
    public async Task A_Round_Before_The_Hollow_Has_One_Centre(double x, double y, double z, double radius, string keep)
    {
        using var objects = new PlantedObjects();
        var given = Case("walls.json", "roundsAfterTheHollow", "HOL-W07");
        var (facets, mass) = await Volumes(objects, await objects.Made(Hollow(await RoundBox(objects, x, y, z, radius, "+x/+y"), 2, "+z", keep)));
        Assert.Equal((double)given["volumeTrue"]!, mass.Volume, Near);
        Assert.Equal((double)given["volumeFacets"]!, facets, NearArc);
    }

    // HOL-W06 to HOL-W14: a round after the hollow is on one side of the wall only.
    [NativeManifoldTheory]
    [InlineData("HOL-W06", 3, "+x/+y")]
    [InlineData("HOL-W08", 3, "+y/-z")]
    [InlineData("HOL-W09", 3, "+x/+y|+x/-z|+y/-z")]
    [InlineData("HOL-W10", 6, "+x/+y")]
    [InlineData("HOL-W11", 2, "+x/+y")]
    [InlineData("HOL-W14", 1, "+x/+z|-x/+z|+y/+z|-y/+z")]
    public async Task A_Round_After_The_Hollow_Cuts_One_Side(string id, double radius, string edges)
    {
        using var objects = new PlantedObjects();
        var given = Case("walls.json", "roundsAfterTheHollow", id);
        var hollow = await objects.Made(Hollow(await objects.Made(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 }), 2, "+z", "inside"));
        var (facets, mass) = await Volumes(objects, await Rounded(objects, hollow, hollow, radius, edges.Split('|')));
        if (given["volumeTrue"] is { } wanted)
        {
            Assert.Equal((double)wanted, mass.Volume, NearArc);
            Assert.Equal((double)given["volumeFacets"]!, facets, NearArc);
        }
    }

    // HOL-W13: a round that opens the wall never gives the verdict "good".
    [NativeManifoldFact]
    public async Task A_Round_Through_The_Wall_Is_Never_Good()
    {
        using var objects = new PlantedObjects();
        var hollow = await objects.Made(Hollow(await objects.Made(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 }), 2, "+z", "inside"));
        var result = await objects.Session.Apply(new RoundEdgesCommand { BodyId = hollow, Radius = 7, Edges = $"{EdgeCases.Face(hollow, "+x")},{EdgeCases.Face(hollow, "+y")}" });
        if (result.Status == CommandStatus.Applied)
            Assert.NotEqual(LimitCheck.Pass, (await objects.Measures()).Wall.Outcome);
    }

    // The judge of items 2 and 3, by another way: a point is in the moved contour when its distance to the first contour says so. The distance comes from
    // points that are close together on the first contour, and each refusal needs a side that is gone, or a contour in two parts.
    [Theory]
    [InlineData(1, -1)]
    [InlineData(2, 1)]
    public void The_Moved_Contour_Is_The_One_Of_The_Distances(int seed, int sign)
    {
        var random = new Random(seed);
        var (made, refused, sharp) = (0, 0, 0);
        for (var round = 0; round < 400; round++)
        {
            var count = random.Next(3, 8);
            var corners = Enumerable.Range(0, count).Select(i =>
            {
                var (angle, size) = (2 * Math.PI * (i + (0.6 * random.NextDouble())) / count, 15 + (35 * random.NextDouble()));
                return (X: size * Math.Cos(angle), Y: size * Math.Sin(angle), R: random.Next(3) == 0 ? 0.0 : 0.5 + (6 * random.NextDouble()));
            }).ToArray();
            if (!Fits(corners))
                continue;
            var sketch = Sketch(corners);
            var wall = 0.5 + (random.NextDouble() * 14);
            var contour = HollowContour.Read(sketch).Contour;
            Assert.NotNull(contour);
            var (moved, lost, fault) = contour.Offset(sign * wall, 0.001);
            var line = Outline(sketch, 24);
            if (moved is null)
            {
                Assert.NotNull(fault);
                refused++;
                Assert.True(Broken(corners, line, sign * wall), $"{seed}/{round}: a wall of {wall} is refused: {fault}");
                continue;
            }

            made++;
            sharp += lost.Count;
            Assert.Equal(corners.Where((corner, i) => corner.R > 0 && (Turn(corners, i) > 0 ? corner.R + (sign * wall) : corner.R - (sign * wall)) <= 1e-9).Select(corner => corner.R).Order(), lost.Order(), (a, b) => Math.Abs(a - b) < 1e-9);
            var other = Outline(moved, 24);
            for (var i = 0; i < 40; i++)
            {
                var at = (X: (random.NextDouble() * 130) - 65, Y: (random.NextDouble() * 130) - 65);
                var distance = Distance(line, at);
                var inside = Holds(line, at) ? -distance : distance;
                if (Math.Abs(inside - (sign * wall)) < 0.02)
                    continue;
                if (inside < sign * wall == Holds(other, at))
                    continue;

                // The only difference is at a sharp corner, where the two moved lines meet: outside a corner that points out of the matter for a larger
                // contour, and in the part of a corner that points into the matter for a smaller one.
                Assert.True(Holds(other, at) == sign > 0, $"{seed}/{round}: {at} at {inside}, wall {wall}");
                Assert.Contains(corners.Where((_, k) => Turn(corners, k) > 0 == sign > 0), corner => Math.Abs(Math.Sqrt(((corner.X - at.X) * (corner.X - at.X)) + ((corner.Y - at.Y) * (corner.Y - at.Y)))) < (wall * 20) && Mitre(corners, corner, at, wall));
            }
        }

        Assert.True(made > 100 && refused > (sign < 0 ? 8 : -1) && (sharp > 20 || sign > 0), $"{made} made, {refused} refused, {sharp} sharp");
    }

    private static double Turn((double X, double Y, double R)[] corners, int i)
    {
        var (a, b, c) = (corners[(i + corners.Length - 1) % corners.Length], corners[i], corners[(i + 1) % corners.Length]);
        return ((b.X - a.X) * (c.Y - b.Y)) - ((b.Y - a.Y) * (c.X - b.X));
    }

    // Each arc has its place on the two sides of its corner, and no corner is nearly flat or nearly a needle.
    private static bool Fits((double X, double Y, double R)[] corners)
    {
        for (var i = 0; i < corners.Length; i++)
        {
            var (a, b, c) = (corners[(i + corners.Length - 1) % corners.Length], corners[i], corners[(i + 1) % corners.Length]);
            var (before, after) = (Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y))), Math.Sqrt(((c.X - b.X) * (c.X - b.X)) + ((c.Y - b.Y) * (c.Y - b.Y))));
            var cos = (((a.X - b.X) * (c.X - b.X)) + ((a.Y - b.Y) * (c.Y - b.Y))) / (before * after);
            if (Math.Abs(cos) > 0.97 || b.R * Math.Sqrt((1 + cos) / (1 - cos)) > 0.45 * Math.Min(before, after))
                return false;
        }

        return true;
    }

    private static List<(double X, double Y)> Outline(SketchRecord sketch, int parts)
    {
        var points = sketch.Points.ToDictionary(point => point.Id, point => (point.X, point.Y));
        var sides = sketch.Lines.Select(line => (line.Start, line.End, Line: new List<(double X, double Y)> { points[line.Start], points[line.End] })).ToList();
        foreach (var arc in sketch.Arcs)
        {
            var (c, s, e) = (points[arc.Center], points[arc.Start], points[arc.End]);
            var (from, to) = (Math.Atan2(s.Y - c.Y, s.X - c.X), Math.Atan2(e.Y - c.Y, e.X - c.X));
            to += to < from ? 2 * Math.PI : 0;
            var r = Math.Sqrt(((s.X - c.X) * (s.X - c.X)) + ((s.Y - c.Y) * (s.Y - c.Y)));
            sides.Add((arc.Start, arc.End, [.. Enumerable.Range(0, parts + 1).Select(k => from + ((to - from) * k / parts)).Select(angle => (c.X + (r * Math.Cos(angle)), c.Y + (r * Math.Sin(angle))))]));
        }

        var (line, at) = (new List<(double X, double Y)>(), sides[0].Start);
        while (sides.Count > 0)
        {
            var next = sides.First(side => side.Start == at || side.End == at);
            sides.Remove(next);
            line.AddRange((next.Start == at ? next.Line : Enumerable.Reverse(next.Line)).SkipLast(1));
            at = next.Start == at ? next.End : next.Start;
        }

        return line;
    }

    private static double Distance(List<(double X, double Y)> line, (double X, double Y) at) => line.Select((from, i) =>
    {
        var to = line[(i + 1) % line.Count];
        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var t = Math.Clamp((((at.X - from.X) * dx) + ((at.Y - from.Y) * dy)) / ((dx * dx) + (dy * dy)), 0, 1);
        return Math.Sqrt(((at.X - from.X - (t * dx)) * (at.X - from.X - (t * dx))) + ((at.Y - from.Y - (t * dy)) * (at.Y - from.Y - (t * dy))));
    }).Min();

    private static bool Holds(List<(double X, double Y)> line, (double X, double Y) at) => line.Where((from, i) =>
    {
        var to = line[(i + 1) % line.Count];
        return from.Y > at.Y != to.Y > at.Y && at.X < from.X + ((at.Y - from.Y) * (to.X - from.X) / (to.Y - from.Y));
    }).Count() % 2 == 1;

    // The point is less than the wall away from the two lines of the corner.
    private static bool Mitre((double X, double Y, double R)[] corners, (double X, double Y, double R) corner, (double X, double Y) at, double wall)
    {
        var i = Array.IndexOf(corners, corner);
        double To((double X, double Y, double R) other)
        {
            var (dx, dy) = (other.X - corner.X, other.Y - corner.Y);
            return Math.Abs((dx * (at.Y - corner.Y)) - (dy * (at.X - corner.X))) / Math.Sqrt((dx * dx) + (dy * dy));
        }

        return To(corners[(i + corners.Length - 1) % corners.Length]) < wall + 1e-6 && To(corners[(i + 1) % corners.Length]) < wall + 1e-6;
    }

    // A refusal is right when a line of the contour has no place left at the distance, or when the contour at the distance is not one part.
    private static bool Broken((double X, double Y, double R)[] corners, List<(double X, double Y)> line, double distance)
    {
        for (var i = 0; i < corners.Length; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % corners.Length]);
            var (dx, dy) = (b.X - a.X, b.Y - a.Y);
            var size = Math.Sqrt((dx * dx) + (dy * dy));
            var free = Enumerable.Range(0, 401).Select(k => k / 400.0).Count(t => Distance(line, (a.X + (t * dx) + (dy / size * distance), a.Y + (t * dy) - (dx / size * distance))) > Math.Abs(distance) - 1e-3);
            if (free <= 2)
                return true;
        }

        return Parts(line, distance) != 1;
    }

    // The number of parts of the plane that are farther than the wall from the contour, on the side of the wall.
    private static int Parts(List<(double X, double Y)> line, double distance)
    {
        const int Size = 150;
        var open = new bool[Size * Size];
        for (var i = 0; i < open.Length; i++)
        {
            var at = (X: ((i % Size) * 1.0) - 75, Y: ((i / Size) * 1.0) - 75);
            open[i] = Holds(line, at) == distance < 0 && Distance(line, at) > Math.Abs(distance);
        }

        var parts = 0;
        for (var i = 0; i < open.Length; i++)
        {
            if (!open[i])
                continue;
            parts++;
            var next = new Stack<int>([i]);
            while (next.TryPop(out var at))
            {
                if (!open[at])
                    continue;
                open[at] = false;
                if (at % Size > 0)
                    next.Push(at - 1);
                if (at % Size < Size - 1)
                    next.Push(at + 1);
                if (at >= Size)
                    next.Push(at - Size);
                if (at < Size * (Size - 1))
                    next.Push(at + Size);
            }
        }

        return parts;
    }

    // Row B4.4 (ADR-0314): the inside radius follows the new wall.
    [NativeManifoldFact]
    public async Task A_New_Wall_Changes_The_Inside_Radius()
    {
        using var objects = new PlantedObjects();
        var given = Case("hollow.json", "changes", "HOL-C04");
        var body = await objects.Made(Command(await First(objects, "HOL-H09"), Case("hollow.json", "cases", "HOL-H09")));
        await EdgeCases.Applied(objects.Session, new SetHollowCommand { HollowId = body, Thickness = 3, OpenFaces = "+z", Keep = HollowBodyCommand.Outside });
        Assert.Equal((double)given["volumeTrue"]!, (await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body })).Volume, NearArc);
        Assert.Equal((double)given["volumeFacets"]!, (await objects.Solid(body)).Volume().ToDouble(), NearArc);
    }
}
