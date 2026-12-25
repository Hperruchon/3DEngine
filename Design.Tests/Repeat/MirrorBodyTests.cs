using System.Globalization;
using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Making;
using Design.Core;
using Design.Core.Commands;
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

// ADR-0617 (row B6.6, TASK-1227): the mirror of a body, against the answers that were written before the code (REP-10, REP-11, REP-12, REP-20 and REP-29
// of Design.Tests/Repeat/Cases/repeat.json), and against a second way that does not read the kernel.
public sealed class MirrorBodyTests
{
    private const double Near = 1e-6;

    private static readonly JsonNode Cases = JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Repeat", "Cases", "repeat.json"))!["cases"]!;

    private static JsonNode Case(string id) => Cases.AsArray().Single(item => (string)item!["id"]! == id)!;

    private static Rational Exact(JsonNode? node)
    {
        var parts = node!.ToString().Split('/').Select(part => Rational.FromDouble(double.Parse(part, CultureInfo.InvariantCulture))).ToArray();
        return parts.Length == 1 ? parts[0] : parts[0] / parts[1];
    }

    private static Vector3R Point(JsonNode? node) => new(Exact(node![0]), Exact(node[1]), Exact(node[2]));

    private static double Number(JsonNode? node) => Exact(node).ToDouble();

    private static async Task<CommandResult> Applied(PlantedObjects objects, Command command)
    {
        var result = await objects.Session.Apply(command with { CommandId = command.CommandId == Guid.Empty ? Guid.NewGuid() : command.CommandId });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task Refused(PlantedObjects objects, Command command, string code)
    {
        var before = await objects.Session.Read((document, _) => (Bodies: document.Bodies.ToList(), document.Log.Count));
        var result = await objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Rejected && result.Error?.Code == code, $"{command}: {result.Status} {result.Error?.Code} {result.Error?.Message}");
        var after = await objects.Session.Read((document, _) => (Bodies: document.Bodies.ToList(), document.Log.Count));
        Assert.Equal(before.Bodies, after.Bodies);
        Assert.Equal(before.Count, after.Count);
    }

    private static MirrorBodyCommand New(Guid body, string plane = "yz") => new() { BodyId = body, Mode = "new", Plane = plane };

    private static MirrorBodyCommand Joined(Guid body, string plane = "yz") => new() { BodyId = body, Mode = "joined", Plane = plane };

    private static Task<BodyRecord> Record(PlantedObjects objects, Guid body)
        => objects.Session.Read((document, _) => document.Bodies.Single(item => item.Handle.Id == body));

    // The volume of the kernel, which the triangles of the backend must also give, on a solid that is closed.
    private static async Task<double> Volume(PlantedObjects objects, Guid body)
    {
        var solid = await objects.Solid(body);
        Assert.True(Brep.Of(solid).Valid);
        var mesh = await objects.Asked<Tessellation>(new GetTessellationQuery { BodyId = body });
        Assert.Equal(solid.Volume().ToDouble(), ManifoldTessellationTests.SignedVolume(mesh), Near);
        return solid.Volume().ToDouble();
    }

    private static async Task<Aabb> Bounds(PlantedObjects objects, Guid body) => (Aabb)await objects.Asked<object>(new GetBoundingBoxQuery { BodyId = body });

    private static async Task<double> Length(PlantedObjects objects, Guid body)
    {
        var box = await Bounds(objects, body);
        return box.MaxX - box.MinX;
    }

    [Fact]
    public void A_Point_Has_The_Exact_Mirrored_Place()
    {
        var (given, answer) = (Case("REP-10")["given"]!, Case("REP-10")["answer"]!);
        var plane = new PlaneR(Point(given["normal"]), Exact(given["distance"]));
        var mirrored = plane.Mirror(Point(given["point"]));
        Assert.Equal(Point(answer["mirrored"]), mirrored);
        Assert.Equal(Point(answer["twice"]), plane.Mirror(mirrored));
    }

    [Fact]
    public void A_Mirrored_Solid_Has_Its_Faces_To_The_Outside()
    {
        var edges = Case("REP-11")["given"]!["edges"]!;
        var zero = Rational.Zero;
        Vector3R[] corners = [new(zero, zero, zero), new(Exact(edges[0]), zero, zero), new(zero, Exact(edges[1]), zero), new(zero, zero, Exact(edges[2]))];
        var solid = KernelSolid.Mesh(Guid.NewGuid(), "side", corners, [0, 2, 1, 0, 1, 3, 0, 3, 2, 1, 2, 3]);
        var mirrored = solid.Mirror(new PlaneR(new Vector3R(Rational.FromDouble(1), Rational.FromDouble(2), Rational.FromDouble(2)), Rational.FromDouble(9)));
        Assert.Equal(Exact(Case("REP-11")["answer"]!["volume"]), solid.Volume());
        Assert.Equal(Exact(Case("REP-11")["answer"]!["mirroredVolume"]), mirrored.Volume());
        Assert.True(Brep.Of(mirrored).Valid);

        // The plane of each polygon goes with its corners.
        Assert.All(mirrored.Polygons, polygon => Assert.All(polygon.Vertices, corner => Assert.Equal(0, polygon.Plane.Side(corner))));
        Assert.All(mirrored.Polygons, polygon => Assert.True(polygon.Plane.Normal.Dot((polygon.Vertices[1] - polygon.Vertices[0]).Cross(polygon.Vertices[2] - polygon.Vertices[0])).Sign > 0));
    }

    [NativeManifoldFact]
    public async Task A_Half_And_Its_Mirror_Are_One_Block()
    {
        var answers = Case("REP-12")["answer"]!.AsArray();
        foreach (var answer in answers)
        {
            using var objects = new PlantedObjects();
            var distance = Number(answer!["distanceToPlane"]);
            var box = await objects.Made(new CreateBoxCommand { SizeX = 50, SizeY = 40, SizeZ = 10 });
            var half = await objects.Moved(box, 25 + distance, 0, 0);
            if (answer["refused"] is { } code)
            {
                await Refused(objects, Joined(half), (string)code!);
                continue;
            }

            if (answer["centresFromThePlane"] is { } centres)
            {
                half = await objects.Made(new HoleCommand { BodyId = half, FeatureId = box, Element = "+z", X = 10, Y = 0, Z = 5, Diameter = 6 });
                var both = await objects.Made(Joined(half));
                await Volume(objects, both);
                var walls = (await objects.Solid(both)).Polygons.Where(piece => piece.Tag.Element == HoleTool.Wall).GroupBy(piece => piece.Tag)
                    .Select(wall => wall.SelectMany(piece => piece.Vertices).Select(corner => corner.X.ToDouble()).ToList()).Select(x => (x.Min() + x.Max()) / 2).ToList();
                Assert.Equal(centres.AsArray().Select(Number).Order(), walls.Select(x => Math.Round(x, 9)).Order());
                continue;
            }

            var block = await objects.Made(Joined(half));
            var brep = Brep.Of(await objects.Solid(block));
            Assert.Equal((int)Number(answer["shells"]), brep.Shells.Count);
            Assert.Equal(40000, await Volume(objects, block), 1e-3);
            if (answer["size"] is not { } size)
                continue;
            Assert.Equal(Number(answer["volume"]), (await objects.Solid(block)).Volume().ToDouble());
            var bounds = await Bounds(objects, block);
            Assert.Equal(size.AsArray().Select(Number), [bounds.MaxX - bounds.MinX, bounds.MaxY - bounds.MinY, bounds.MaxZ - bounds.MinZ]);

            // The faces that the mirror makes longer keep one name, and the far end has a name of the mirror.
            Assert.Equal(6, brep.Faces.Count);
            var tags = (await objects.Solid(block)).Polygons.Select(piece => piece.Tag).ToHashSet();
            Assert.Equal(6, tags.Count);
            Assert.Equal(("+x", block), (Assert.Single(tags, tag => tag.Feature != box).Element, tags.Single(tag => tag.Feature != box).Feature));
        }
    }

    [NativeManifoldFact]
    public async Task A_New_Copy_Is_Mirrored_And_Follows_Its_Source()
    {
        var (given, answer) = (Case("REP-20")["given"]!, Case("REP-20")["answer"]!);
        using var objects = new PlantedObjects();
        var box = await objects.Made(new CreateBoxCommand { SizeX = Number(given["sourceSize"]!["from"]), SizeY = 40, SizeZ = 10 });
        var source = await objects.Made(new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 10, Y = 10, Z = 5, Diameter = 6, Depth = 5 });
        var made = await Applied(objects, New(source));
        Assert.True(made.Outputs.TryGet<Guid>("bodyId", out var copy));
        await Applied(objects, new PlaceBodyCommand { BodyId = copy, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 100, Dy = 0, Dz = 0 });
        Assert.Equal((bool)answer["keyIsTheKeyOfTheSource"]!, (await Record(objects, copy)).GeometryKey == (await Record(objects, source)).GeometryKey);
        await Applied(objects, new SetBoxSizeCommand { BoxId = box, SizeX = Number(given["sourceSize"]!["to"]), SizeY = 40, SizeZ = 10 });

        Assert.Equal(Number(answer["copySize"]), await Length(objects, copy), Near);
        Assert.Equal((bool)answer["copyIsMirrored"]!, (await objects.Asked<BodyInfo>(new GetBodyInfoQuery { BodyId = copy })).Mirrored);
        Assert.False((await objects.Asked<BodyInfo>(new GetBodyInfoQuery { BodyId = source })).Mirrored);
        Assert.Equal(await Volume(objects, source), await Volume(objects, copy), Near);
        Assert.Equal((100, 0), await Middle(objects, copy));

        // The hole at x = 10 of the source is at x = -10 of the copy, which moved by 100.
        var side = (await objects.Solid(copy)).Polygons.Where(piece => piece.Tag == new FaceTag(source, HoleTool.Wall)).SelectMany(piece => piece.Vertices).Select(corner => corner.X.ToDouble()).ToList();
        Assert.Equal(90, (side.Min() + side.Max()) / 2, Near);
        await Refused(objects, new HoleCommand { BodyId = copy, FeatureId = box, Element = "+z", X = 100, Y = 0, Z = 5, Diameter = 4 }, DiagnosticCodes.InstanceConsumed);
        await Refused(objects, Joined(copy) with { Plane = null, FeatureId = box, Element = "+x" }, DiagnosticCodes.InstanceConsumed);
    }

    private static async Task<(double, double)> Middle(PlantedObjects objects, Guid body)
    {
        var box = await Bounds(objects, body);
        return (Math.Round((box.MinX + box.MaxX) / 2, 6), Math.Round((box.MinY + box.MaxY) / 2, 6));
    }

    [Fact]
    public void A_Copy_Of_A_Turned_Body_Keeps_The_Turn()
    {
        var (given, answer) = (Case("REP-29")["given"]!, Case("REP-29")["answer"]!);
        var (turn, offset) = (given["quaternion"]!, given["offset"]!);
        var place = new BodyPlacement(Number(turn["w"]), Number(turn["x"]), Number(turn["y"]), Number(turn["z"]), Number(offset[0]), Number(offset[1]), Number(offset[2]));
        var body = new BodyRecord(new BodyHandle(Guid.NewGuid()), "Solid", Placement: Placements.Stored(place));
        var plane = new PlaneR(Point(given["plane"]!["normal"]), Exact(given["plane"]!["distance"]));
        var stored = Placements.Of(body);
        var local = new PlaneR(Placements.Direction(Placements.Inverse(stored), plane.Normal), plane.Offset - plane.Normal.Dot(Placements.Offset(stored)));

        var (placement, mirror) = Mirrors.Copy(body, local);
        var shape = Point(given["shapePoint"]);
        var mirrored = Mirrors.Plane(mirror!).Mirror(shape);
        Close(answer["pointInTheDocument"], Placed(stored, shape));
        Close(answer["mirroredShapePoint"], mirrored);
        Close(answer["copyOffset"], Placements.Offset(placement));
        Close(answer["copyPointInTheDocument"], Placed(placement, mirrored));
        Close(answer["check"], plane.Mirror(Placed(stored, shape)));
        Assert.Equal((stored.Qw, stored.Qx, stored.Qy, stored.Qz), (placement.Qw, placement.Qx, placement.Qy, placement.Qz));

        static Vector3R Placed(BodyPlacement place, Vector3R point) => Placements.Direction(place, point) + Placements.Offset(place);

        static void Close(JsonNode? expected, Vector3R actual)
        {
            var (x, y, z) = actual.ToDoubles();
            Assert.Equal(Number(expected![0]), x, Near);
            Assert.Equal(Number(expected[1]), y, Near);
            Assert.Equal(Number(expected[2]), z, Near);
        }
    }

    // The second way: the corners of each face of the source in the project, mirrored with doubles about the plane of the project, are the corners of the
    // same face of the copy. Three mirrors follow each other, and the second one gives a body that is no mirror. No step of the kernel is in it.
    [NativeManifoldTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public async Task A_Copy_Has_The_Mirrored_Corners(int seed)
    {
        var random = new Random(seed);
        double Any(double size) => ((random.NextDouble() * 2) - 1) * size;
        using var objects = new PlantedObjects();
        var step = await objects.Cut(await objects.Profile(6, (0, 0), (9, 0), (5, 4), (0, 7)), await objects.Block(-1, 2, -1, 1, 4, 9));
        var wall = await objects.Made(new CreateBoxCommand { SizeX = 3, SizeY = 4, SizeZ = 5 });
        foreach (var body in new[] { step, wall })
            await Applied(objects, new PlaceBodyCommand { BodyId = body, Qw = Any(1), Qx = Any(1), Qy = Any(1), Qz = Any(1), Dx = Any(30), Dy = Any(30), Dz = Any(30) });
        var datum = await objects.Made(new CreateDatumCommand { FeatureId = wall, Element = "+x" }, "datumId");
        var skew = (await objects.Solid(wall)).Polygons.First(piece => piece.Tag.Element == "+x").Plane;
        var other = random.Next(3);
        var named = new[] { "yz", "xz", "xy" }[other];
        var axis = new PlaneR(new Vector3R(Rational.FromDouble(other == 0 ? 1 : 0), Rational.FromDouble(other == 1 ? 1 : 0), Rational.FromDouble(other == 2 ? 1 : 0)), Rational.Zero);
        var own = (await objects.Solid(step)).Polygons.OrderBy(piece => piece.Tag.ToString()).First();

        (MirrorBodyCommand Command, PlaneR Plane)[] mirrors =
        [
            (new MirrorBodyCommand { BodyId = step, Mode = "new", FeatureId = own.Tag.Feature, Element = own.Tag.Element, ItemId = own.Tag.Item }, own.Plane),
            (new MirrorBodyCommand { BodyId = step, Mode = "new", DatumId = datum }, skew),
            (new MirrorBodyCommand { BodyId = step, Mode = "new", Plane = named }, axis),
        ];
        var from = step;
        for (var turn = 0; turn < mirrors.Length; turn++)
        {
            var copy = await objects.Made(mirrors[turn].Command with { BodyId = from });
            var (before, after) = (Corners(await objects.Solid(from)), Corners(await objects.Solid(copy)));
            Assert.Equal(before.Keys.OrderBy(tag => tag.ToString()), after.Keys.OrderBy(tag => tag.ToString()));
            foreach (var (tag, corners) in before)
            {
                Assert.Equal(corners.Count, after[tag].Count);
                Assert.All(corners, corner => Assert.Contains(after[tag], place => Distance(place, Reflected(mirrors[turn].Plane, corner)) < 1e-9 * 1000));
            }

            Assert.Equal(await Volume(objects, from), await Volume(objects, copy), Near);
            Assert.Equal(turn != 1, (await Record(objects, copy)).Mirror is not null);

            // The drawn triangles are on the same side as the exact solid.
            var (exact, drawn) = (Corners(await objects.Solid(copy)).Values.SelectMany(place => place).ToList(), await Bounds(objects, copy));
            Assert.Equal(exact.Min(place => place.X), drawn.MinX, 1e-4);
            Assert.Equal(exact.Max(place => place.Y), drawn.MaxY, 1e-4);
            Assert.Equal(exact.Max(place => place.Z), drawn.MaxZ, 1e-4);
            from = copy;
        }
    }

    private static Dictionary<FaceTag, List<(double X, double Y, double Z)>> Corners(KernelSolid solid)
        => solid.Polygons.GroupBy(piece => piece.Tag).ToDictionary(face => face.Key, face => face.SelectMany(piece => piece.Vertices).Distinct().Select(corner => corner.ToDoubles()).ToList());

    private static double Distance((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)) + ((a.Z - b.Z) * (a.Z - b.Z)));

    private static (double, double, double) Reflected(PlaneR plane, (double X, double Y, double Z) p)
    {
        var (x, y, z) = plane.Normal.ToDoubles();
        var length = Math.Sqrt((x * x) + (y * y) + (z * z));
        (x, y, z) = (x / length, y / length, z / length);
        var far = 2 * ((x * p.X) + (y * p.Y) + (z * p.Z) - (plane.Offset.ToDouble() / length));
        return (p.X - (far * x), p.Y - (far * y), p.Z - (far * z));
    }

    // The second way for the joined halves: the body is cubes of 1 mm, and the word comes from the cubes and their mirrored cubes. It says "one piece" when
    // each cube reaches each other one through common faces, and when no two cubes hold only an edge together.
    [NativeManifoldTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task The_Joined_Halves_Are_The_Cubes_And_Their_Mirrors(int seed)
    {
        var random = new Random(seed);
        var words = new List<string>();
        for (var turn = 0; turn < 12; turn++)
        {
            using var objects = new PlantedObjects();
            var cubes = new HashSet<(int X, int Y, int Z)>();
            var body = Guid.Empty;
            for (var block = 0; block < 2; block++)
            {
                int[] low = [random.Next(-1, 2), random.Next(0, 3), random.Next(0, 2)];
                int[] size = [random.Next(1, 3), random.Next(1, 3), random.Next(1, 3)];
                var made = await objects.Block(low[0], low[0] + size[0], low[1], low[1] + size[1], low[2], low[2] + size[2]);
                body = block == 0 ? made : await objects.Joined(body, made);
                for (var i = 0; i < size[0] * size[1] * size[2]; i++)
                    cubes.Add((low[0] + (i % size[0]), low[1] + (i / size[0] % size[1]), low[2] + (i / size[0] / size[1])));
            }

            var all = cubes.Concat(cubes.Select(cube => (X: -1 - cube.X, cube.Y, cube.Z))).ToHashSet();
            var word = all.Count == cubes.Count ? DiagnosticCodes.MirrorEmpty : OnePiece(all) ? "one" : DiagnosticCodes.MirrorApart;
            words.Add(word);
            if (word != "one")
            {
                await Refused(objects, Joined(body), word);
                continue;
            }

            Assert.Equal(all.Count, await Volume(objects, await objects.Made(Joined(body))), Near);
        }

        Assert.Contains("one", words);
        Assert.Contains(DiagnosticCodes.MirrorApart, words);
    }

    private static bool OnePiece(HashSet<(int X, int Y, int Z)> cubes)
    {
        var (seen, left) = (new HashSet<(int X, int Y, int Z)>(), new Stack<(int X, int Y, int Z)>([cubes.First()]));
        while (left.TryPop(out var cube))
        {
            if (!cubes.Contains(cube) || !seen.Add(cube))
                continue;
            foreach (var way in new[] { -1, 1 })
            {
                left.Push((cube.X + way, cube.Y, cube.Z));
                left.Push((cube.X, cube.Y + way, cube.Z));
                left.Push((cube.X, cube.Y, cube.Z + way));
            }
        }

        // Two cubes across an edge, with the two other places at this edge empty.
        bool Edge((int X, int Y, int Z) a, (int X, int Y, int Z) b, (int X, int Y, int Z) c) => cubes.Contains(a) && !cubes.Contains(b) && !cubes.Contains(c);
        return seen.Count == cubes.Count && !cubes.Any(cube => new[] { -1, 1 }.Any(way =>
            (cubes.Contains((cube.X + 1, cube.Y + way, cube.Z)) && Edge(cube, (cube.X + 1, cube.Y, cube.Z), (cube.X, cube.Y + way, cube.Z)))
            || (cubes.Contains((cube.X + 1, cube.Y, cube.Z + way)) && Edge(cube, (cube.X + 1, cube.Y, cube.Z), (cube.X, cube.Y, cube.Z + way)))
            || (cubes.Contains((cube.X, cube.Y + 1, cube.Z + way)) && Edge(cube, (cube.X, cube.Y + 1, cube.Z), (cube.X, cube.Y, cube.Z + way)))));
    }

    [NativeManifoldFact]
    public async Task The_Refusals()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(new CreateBoxCommand { SizeX = 50, SizeY = 40, SizeZ = 10 });
        var body = await objects.Made(new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 10, Y = 10, Z = 5, Diameter = 6, Depth = 5 });
        var datum = await objects.Made(new CreateDatumCommand { FeatureId = box, Element = "+x" }, "datumId");
        await Refused(objects, New(body) with { Mode = "other" }, DiagnosticCodes.GeomInvalidParam);
        await Refused(objects, New(Guid.NewGuid()), DiagnosticCodes.GeomBodyNotFound);
        await Refused(objects, New(body, "zz"), DiagnosticCodes.MirrorPlane);
        await Refused(objects, New(body) with { Plane = null }, DiagnosticCodes.MirrorPlane);
        await Refused(objects, New(body) with { DatumId = datum }, DiagnosticCodes.MirrorPlane);
        await Refused(objects, New(body) with { Plane = null, DatumId = Guid.NewGuid() }, DiagnosticCodes.MirrorPlane);
        await Refused(objects, New(body) with { Plane = null, FeatureId = box }, DiagnosticCodes.MirrorPlane);
        await Refused(objects, New(body) with { Plane = null, FeatureId = box, Element = "+q" }, DiagnosticCodes.MirrorPlane);
        await Refused(objects, New(body) with { Plane = null, FeatureId = body, Element = HoleTool.Wall }, DiagnosticCodes.MirrorPlane);
        await Refused(objects, Joined(body) with { Plane = null, DatumId = datum }, DiagnosticCodes.MirrorPlane);
        await Refused(objects, Joined(box = await objects.Made(new CreateBoxCommand { SizeX = 5, SizeY = 4, SizeZ = 1 })), DiagnosticCodes.MirrorEmpty);
        await Refused(objects, New(await objects.MeshCube(0, 0, 0, 10)), DiagnosticCodes.MeshUnsupported);
        await Refused(objects, new SetMirrorCommand { MirrorId = box, Plane = "xy" }, DiagnosticCodes.FeatureNotFound);
        await Refused(objects, new SetMirrorCommand { MirrorId = box }, DiagnosticCodes.MirrorPlane);
    }

    // Item 8: the material, the process and the mirrored direction down go to the copy. The typed mass does not, and the output says so.
    [NativeManifoldFact]
    public async Task The_Copy_Takes_The_Making_And_Names_What_It_Does_Not_Take()
    {
        using var objects = new PlantedObjects();
        var body = await objects.Moved(await objects.Block(0, 10, 0, 20, 0, 30), 30, 0, 0);
        var plain = await Applied(objects, New(body));
        Assert.Equal([], Words(plain));
        await Applied(objects, new SetBodyProcessCommand { BodyId = body, DownX = 3, DownY = 0, DownZ = -4 });
        await Applied(objects, new SetBodyMassCommand { BodyId = body, Mass = "12", State = "measured", Source = "scale" });
        var made = await Applied(objects, New(body));
        Assert.Equal(["mass"], Words(made));
        Assert.True(made.Outputs.TryGet<Guid>("bodyId", out var copy));

        var info = await objects.Asked<MakingInfo>(new GetMakingQuery());
        var (first, second) = (info.Bodies.Single(item => item.BodyId == body), info.Bodies.Single(item => item.BodyId == copy));
        Assert.Equal(first.Down! with { X = -first.Down!.X }, second.Down);
        Assert.NotNull(first.Mass);
        Assert.Null(second.Mass);

        static List<string> Words(CommandResult result) => result.Outputs.TryGet<List<string>>("notTaken", out var words) ? words! : throw new InvalidOperationException("No words.");
    }

    // Item 8: a screw names the first form of its body, so a later step does not hide it. The role goes to the copy.
    [NativeManifoldFact]
    public async Task The_Copy_Names_The_Screws_And_Takes_The_Role()
    {
        using var objects = new PlantedObjects();
        var plate = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 });
        var holed = await objects.Made(new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 5.5 });
        await Applied(objects, new AddScrewCommand { BodyId = holed, HoleFeatureId = holed, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "+z", Size = "M5", Length = 20, Head = Contracts.Fasteners.ScrewRecord.SocketHead });
        var body = await objects.Moved(holed, 50, 0, 0);
        await Applied(objects, new SetBodyRoleCommand { BodyId = body, Role = "context" });
        var made = await Applied(objects, New(body));
        Assert.True(made.Outputs.TryGet<List<string>>("notTaken", out var words));
        Assert.True(made.Outputs.TryGet<Guid>("bodyId", out var copy));
        Assert.Equal(["screws"], words);
        Assert.Equal("context", (await Record(objects, copy)).Role);
    }

    // Item 8: a mass and a direction down that a person typed on the copy stay with the copy when its source moves and when its plane changes.
    [NativeManifoldFact]
    public async Task The_Copy_Keeps_Its_Own_Making()
    {
        using var objects = new PlantedObjects();
        var body = await objects.Moved(await objects.Block(0, 10, 0, 20, 0, 30), 100, 60, 20);
        var copy = await objects.Made(New(body));
        await Applied(objects, new SetBodyProcessCommand { BodyId = copy, DownX = 1, DownY = 0, DownZ = 0 });
        await Applied(objects, new SetBodyMassCommand { BodyId = copy, Mass = "12", State = "measured", Source = "scale" });
        await Kept(1);

        // The down of the copy is the face -x of the source, which is on the side -x after a mirror about xz.
        await Applied(objects, new SetMirrorCommand { MirrorId = copy, Plane = "xz" });
        await Kept(-1);
        await Applied(objects, new UndoCommand());
        await Kept(1);
        await Applied(objects, new TranslateCommand { BodyId = body, Dx = 5, Dy = 0, Dz = 0 });
        await Kept(1);

        async Task Kept(double x)
        {
            var row = (await objects.Asked<MakingInfo>(new GetMakingQuery())).Bodies.Single(item => item.BodyId == copy);
            Assert.Equal((x, 0.0, 0.0, "measured"), (row.Down!.X, row.Down.Y, row.Down.Z, row.Mass!.State));
        }
    }

    // An instance and a pattern of a mirrored copy are mirrored too. MakeIndependent gives a mirrored body of its own, which stays when the source changes.
    [NativeManifoldFact]
    public async Task A_Copy_Of_The_Copy_Is_Mirrored_Too()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(new CreateBoxCommand { SizeX = 50, SizeY = 40, SizeZ = 10 });
        var source = await objects.Made(new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 10, Y = 10, Z = 5, Diameter = 6, Depth = 5 });
        var copy = await objects.Made(New(source));
        var instance = await objects.Made(new AddInstanceCommand { SourceId = copy, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 100, Dy = 0, Dz = 0 });
        await Applied(objects, new AddPatternCommand { SourceId = copy, Kind = "linear", Count = 2, Dx = 0, Dy = 60, Dz = 0 });
        Assert.Equal(3, await objects.Session.Read((document, _) => document.Bodies.Count(item => item.Mirror is not null)));
        Assert.Equal((await Record(objects, copy)).GeometryKey, (await Record(objects, instance)).GeometryKey);
        Assert.Equal(90, await HoleAt(objects, instance, source), Near);

        var alone = await objects.Made(new MakeIndependentCommand { BodyId = instance });
        var volume = await Volume(objects, alone);
        Assert.Equal(await Volume(objects, source), volume, Near);
        await Applied(objects, new SetBoxSizeCommand { BoxId = box, SizeX = 70, SizeY = 40, SizeZ = 10 });
        Assert.Equal(volume, await Volume(objects, alone), Near);
        Assert.Equal(50, await Length(objects, alone), Near);
        Assert.Equal(70, await Length(objects, copy), Near);
    }

    private static async Task<double> HoleAt(PlantedObjects objects, Guid body, Guid hole)
    {
        var x = (await objects.Solid(body)).Polygons.Where(piece => piece.Tag.Feature == hole && piece.Tag.Element == HoleTool.Wall).SelectMany(piece => piece.Vertices).Select(corner => corner.X.ToDouble()).ToList();
        return (x.Min() + x.Max()) / 2;
    }

    private static async Task<IEnumerable<(string, string)>> Choices(PlantedObjects objects, Guid mirror)
        => (await objects.Asked<FeaturesInfo>(new GetFeaturesQuery())).Features.Single(row => row.FeatureId == mirror).Choices!.Select(choice => (choice.Key, choice.Value)).Order();

    // Item 7: another plane for a new copy, and for a joined mirror, which is also a step that goes out.
    [NativeManifoldFact]
    public async Task A_Mirror_Takes_Another_Plane()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(new CreateBoxCommand { SizeX = 50, SizeY = 40, SizeZ = 10 });
        var body = await objects.Moved(box, 25, 20, 0);
        var copy = await objects.Made(New(body));
        Assert.Equal((-25, 20), await Middle(objects, copy));
        await Applied(objects, new SetMirrorCommand { MirrorId = copy, Plane = "xz" });
        Assert.Equal([("mode", "new"), ("plane", "xz")], await Choices(objects, copy));
        Assert.Equal((25, -20), await Middle(objects, copy));
        await Applied(objects, new UndoCommand());
        Assert.Equal((-25, 20), await Middle(objects, copy));
        await Applied(objects, new RedoCommand());
        Assert.Equal((25, -20), await Middle(objects, copy));
        await Applied(objects, new RemoveBodyCommand { BodyId = copy });

        var joined = await objects.Made(Joined(body));
        Assert.Equal((0, 20), await Middle(objects, joined));
        await Applied(objects, new SetMirrorCommand { MirrorId = joined, Plane = "xz" });
        Assert.Equal((25, 0), await Middle(objects, joined));
        Assert.Equal(40000, await Volume(objects, joined), Near);
        await Refused(objects, new SetMirrorCommand { MirrorId = joined, Plane = "xy" }, DiagnosticCodes.MirrorEmpty);
        await Applied(objects, new SetMirrorCommand { MirrorId = joined, FeatureId = box, Element = "+z" });
        Assert.Equal([("element", "+z"), ("featureId", box.ToString()), ("mode", "joined")], await Choices(objects, joined));
        Assert.Equal((0.0, 0.0, 20.0), (await Middle(objects, joined) is var (x, y) ? x - 25 : 0, y - 20, (await Bounds(objects, joined)) is var b ? b.MaxZ - b.MinZ : 0));

        // The half that changes its size takes its mirror with it.
        await Applied(objects, new SetBoxSizeCommand { BoxId = box, SizeX = 50, SizeY = 40, SizeZ = 12 });
        Assert.Equal(48000, await Volume(objects, joined), Near);
        await Applied(objects, new RemoveFeatureCommand { FeatureId = joined });
        Assert.Equal(24000, await Volume(objects, joined), Near);
    }

    // A project opens with the mirrors, also from its log, and an undo goes back in the opened project.
    [NativeManifoldFact]
    public async Task A_Saved_Project_Opens_With_Its_Mirrors()
    {
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, path);
            var (box, copy, joined) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            Command[] commands =
            [
                new CreateBoxCommand { CommandId = box, SizeX = 50, SizeY = 40, SizeZ = 10 },
                new PlaceBodyCommand { CommandId = Guid.NewGuid(), BodyId = box, Qw = 2, Qx = 0, Qy = 0, Qz = 1, Dx = 60, Dy = 0, Dz = 0 },
                New(box) with { CommandId = copy },
                Joined(box) with { CommandId = joined, Plane = null, FeatureId = box, Element = "-x" },
                new SetMirrorCommand { CommandId = Guid.NewGuid(), MirrorId = copy, Plane = "xz" },
            ];
            foreach (var command in commands)
                Assert.Equal(CommandStatus.Applied, (await session.Apply(command)).Status);
            var bodies = await session.Read((document, _) => document.Bodies.ToList());
            session.Close();

            using var other = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(other));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            foreach (var body in new[] { copy, joined })
                Assert.Equal(40000, ManifoldTessellationTests.SignedVolume((await opened.Query<Tessellation>(new GetTessellationQuery { BodyId = body })).Result!), 1e-3);
            Assert.Equal(CommandStatus.Applied, (await opened.Apply(new UndoCommand { CommandId = Guid.NewGuid() })).Status);
            Assert.NotEqual(bodies.Single(item => item.Handle.Id == copy), await opened.Read((document, _) => document.Bodies.Single(item => item.Handle.Id == copy)));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }
}
