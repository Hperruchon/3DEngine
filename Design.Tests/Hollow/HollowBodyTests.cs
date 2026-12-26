using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Export;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Export;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Hollow;

// ADR-0607 (row B4.1, TASK-1210): a hollow box and a hollow cylinder, against the answers that were written before the code
// (Design.Tests/Hollow/Cases). Each volume is read from the owned kernel and from the triangles of the backend.
public sealed class HollowBodyTests
{
    private const double Near = 1e-6;
    private const double NearArc = 1e-3;

    private static readonly JsonNode Hollow = Read("hollow.json");
    private static readonly JsonNode Refusals = Read("refusals.json");

    private static JsonNode Read(string file) => JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Hollow", "Cases", file))!;

    private static JsonNode Case(JsonNode list, string id) => list.AsArray().Single(item => (string)item!["id"]! == id)!;

    private static double[] Numbers(JsonNode? list) => [.. list!.AsArray().Select(item => (double)item!)];

    private static HollowBodyCommand Command(Guid body, JsonNode given) => new()
    {
        CommandId = Guid.NewGuid(), BodyId = body, Thickness = (double)given["thickness"]!,
        OpenFaces = string.Join('|', given["open"]!.AsArray().Select(item => (string)item!)), Keep = (string)given["keep"]!,
    };

    private static CreateBoxCommand Box(double x, double y, double z) => new() { SizeX = x, SizeY = y, SizeZ = z };

    private static CreateCylinderCommand Cylinder(double radius, double height) => new() { Radius = radius, Height = height };

    private static async Task<Guid> Body(PlantedObjects objects, JsonNode given)
    {
        var body = given["body"]!;
        var made = await objects.Made((string)body["kind"]! == "box"
            ? Box((double)body["x"]!, (double)body["y"]!, (double)body["z"]!) : Cylinder((double)body["radius"]!, (double)body["height"]!));
        if (given["placedBeforeTheHollow"] is { } at)
            await Applied(objects.Session, Place(made, (double)at["qw"]!, (double)at["qx"]!, (double)at["qy"]!, (double)at["qz"]!, (double)at["dx"]!, (double)at["dy"]!, (double)at["dz"]!));
        return made;
    }

    private static PlaceBodyCommand Place(Guid body, double qw, double qx, double qy, double qz, double dx, double dy, double dz)
        => new() { BodyId = body, Qw = qw, Qx = qx, Qy = qy, Qz = qz, Dx = dx, Dy = dy, Dz = dz };

    private static async Task Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
    }

    private static Task<KernelSolid> Solid(DocumentSession session, Guid body)
        => session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid!);

    private static async Task<double> Volume(DocumentSession session, Guid body)
    {
        var exact = (await Solid(session, body)).Volume().ToDouble();
        var mesh = await session.Query<Tessellation>(new GetTessellationQuery { BodyId = body });
        Assert.Equal(exact, ManifoldTessellationTests.SignedVolume(mesh.Result!), Near);
        return exact;
    }

    private static void AssertRange(JsonNode given, string name, IEnumerable<Vector3R> corners)
    {
        var points = corners.Select(corner => corner.ToDoubles()).ToList();
        (double[] low, double[] high) = ([points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z)], [points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z)]);
        Assert.All(Numbers(given[name + "From"]).Zip(low), pair => Assert.Equal(pair.First, pair.Second, Near));
        Assert.All(Numbers(given[name + "To"]).Zip(high), pair => Assert.Equal(pair.First, pair.Second, Near));
    }

    // The outside, the space and the volume of a case. The walls of the space have the name of the hollow, or of the first body when that body is the space.
    private static async Task AssertShape(PlantedObjects objects, JsonNode given, Guid first, Guid body, bool inside)
    {
        var solid = await Solid(objects.Session, body);
        if (given["outsideFrom"] is not null)
            AssertRange(given, "outside", solid.Polygons.SelectMany(polygon => polygon.Vertices));
        if (given["spaceFrom"] is not null)
        {
            var space = solid.Polygons.Where(polygon => polygon.Tag.Feature == (inside ? first : body)).ToList();
            AssertRange(given, "space", space.SelectMany(polygon => polygon.Vertices));
        }

        var volume = await Volume(objects.Session, body);
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body });
        Assert.False(mass.Facets);
        if (given["volume"] is { } flat)
        {
            Assert.Equal((double)flat, volume, Near);
            Assert.Equal((double)flat, mass.Volume, Near);
        }
        else
        {
            if (given["volumeFacets"] is { } facets)
                Assert.Equal((double)facets, volume, NearArc);
            Assert.Equal((double)given["volumeTrue"]!, mass.Volume, NearArc);
        }

        if (given["centre"] is { } centre)
            Assert.All(Numbers(centre).Zip([mass.Centre.X, mass.Centre.Y, mass.Centre.Z]), pair => Assert.Equal(pair.First, pair.Second, Near));
        if (given["plantedError"]?["wouldGive"] is JsonValue wrong && wrong.TryGetValue<double>(out var other))
            Assert.NotEqual(other, mass.Volume, NearArc);
    }

    [NativeManifoldTheory]
    [InlineData("HOL-H01")]
    [InlineData("HOL-H02")]
    [InlineData("HOL-H03")]
    [InlineData("HOL-H04")]
    [InlineData("HOL-H05")]
    [InlineData("HOL-H06")]
    [InlineData("HOL-H07")]
    [InlineData("HOL-H08")]
    [InlineData("HOL-H19")]
    public async Task The_Hollow_Is_The_One_Of_The_Case(string id)
    {
        using var objects = new PlantedObjects();
        var given = Case(Hollow["cases"]!, id);
        var first = await Body(objects, given);
        await AssertShape(objects, given, first, await objects.Made(Command(first, given)), (string)given["keep"]! == "inside");
        Assert.Single(await objects.Session.Read((document, _) => document.Bodies.ToList()));
    }

    [NativeManifoldTheory]
    [InlineData("HOL-N01")]
    [InlineData("HOL-N02")]
    [InlineData("HOL-N03")]
    [InlineData("HOL-N04")]
    [InlineData("HOL-N05")]
    [InlineData("HOL-N06")]
    [InlineData("HOL-N07")]
    [InlineData("HOL-N08")]
    [InlineData("HOL-N09")]
    [InlineData("HOL-N10")]
    [InlineData("HOL-N11")]
    [InlineData("HOL-N12")]
    [InlineData("HOL-N13")]
    [InlineData("HOL-N14")]
    [InlineData("HOL-N15")]
    [InlineData("HOL-N16")]
    public async Task The_Refusal_Is_The_One_Of_The_Case(string id)
    {
        using var objects = new PlantedObjects();
        var given = Case(Refusals["cases"]!, id);
        var body = id switch
        {
            "HOL-N03" => await objects.Made(Box(104, 64, 100)),
            "HOL-N04" => await objects.Made(Box(200, 200, 32)),
            "HOL-N05" or "HOL-N08" => await objects.Made(Cylinder(20, 40)),
            "HOL-N09" => await objects.Made(new CreateConeCommand { Radius = 20, Height = 40 }),
            "HOL-N10" => await objects.Made(new CreateSphereCommand { Radius = 20 }),
            "HOL-N11" => await objects.Made(new CreateTorusCommand { Radius = 20, TubeRadius = 6 }),
            "HOL-N12" => await objects.MeshCube(0, 0, 0, 32),
            "HOL-N13" => await objects.Cut(await objects.Made(Box(104, 64, 32)), await objects.Bar(5, 0, 0, -20, 20)),
            "HOL-N14" => await objects.Joined(await objects.Made(Box(104, 64, 32)), await objects.Block(0, 10, 0, 10, 0, 40)),
            "HOL-N15" => await objects.Made(Command(await objects.Made(Box(104, 64, 32)), Case(Hollow["cases"]!, "HOL-H02"))),
            "HOL-N16" => await Chamfered(objects),
            _ => await objects.Made(Box(104, 64, 32)),
        };
        await Refused(objects, Command(body, given), (string)given["code"]!);
    }

    private static async Task<Guid> Chamfered(PlantedObjects objects)
    {
        var box = await objects.Made(Box(104, 64, 32));
        return await objects.Made(new ChamferEdgesCommand { BodyId = box, Edges = $"face:{box}:+x,face:{box}:+y", Size = 1 });
    }

    private static async Task<string> Refused(PlantedObjects objects, HollowBodyCommand command, string code)
    {
        var before = await objects.Session.Read((document, _) => (document.Version, document.Bodies.Single(record => record.Handle.Id == command.BodyId)));
        var result = await objects.Session.Apply(command);
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Equal(before, await objects.Session.Read((document, _) => (document.Version, document.Bodies.Single(record => record.Handle.Id == command.BodyId))));
        return result.Error!.Message;
    }

    // Item 5: the refusals that no case has.
    [NativeManifoldFact]
    public async Task A_Value_Out_Of_The_Law_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(Box(104, 64, 32));
        var bar = await objects.Made(Cylinder(20, 40));
        var good = new HollowBodyCommand { BodyId = box, Thickness = 2, OpenFaces = "+z", Keep = "outside" };
        (HollowBodyCommand Command, string Text)[] wrong =
        [
            (good with { Thickness = double.NaN }, "finite"),
            (good with { Thickness = 0.0009, Keep = "inside" }, "smallest wall"),
            (good with { Thickness = 15.9999, OpenFaces = "+x" }, "no space along z"),
            (good with { Keep = "Outside" }, "'inside' and 'outside'"),
            (good with { OpenFaces = "top" }, "no face 'top'"),
            (good with { OpenFaces = "side" }, "no face 'side'"),
            (good with { OpenFaces = "+z|" }, "no face ''"),
            (good with { OpenFaces = "+z|+x|+z" }, "two times"),
            (good with { OpenFaces = "+x|-x|+y|-y" }, "two parts"),
            (good with { OpenFaces = "+z|-z|+y|-y", Keep = "inside" }, "two parts"),
            (good with { BodyId = bar, OpenFaces = "+x" }, "no face '+x'"),
            (good with { BodyId = bar, Thickness = 40, OpenFaces = "+z" }, "no space along x"),
        ];
        foreach (var (command, text) in wrong)
            Assert.Contains(text, await Refused(objects, command with { CommandId = Guid.NewGuid() }, DiagnosticCodes.HollowInvalid), StringComparison.Ordinal);

        // Far from the origin, the numbers of the mesh cannot hold a thin wall.
        var far = await objects.Made(new TranslateCommand { BodyId = await objects.Made(Box(1000, 1000, 1000)), Dx = 0, Dy = -1e10, Dz = 0 });
        Assert.Contains("smallest wall of 10 mm", await Refused(objects, good with { CommandId = Guid.NewGuid(), BodyId = far, Thickness = 0.001 }, DiagnosticCodes.HollowInvalid), StringComparison.Ordinal);
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, (await objects.Session.Apply(good with { BodyId = Guid.NewGuid() })).Error?.Code);

        // Two spaces around the name of a face change nothing, and one closed face gives one plate.
        Assert.Equal(104 * 64 * 2, await Volume(objects.Session, await objects.Made(good with { OpenFaces = " +x | -x|+y|-y|+z" })), Near);
    }

    // Item 7, the cases of a new size: the walls keep their thickness, and an impossible size keeps the last good shape and gives no verdict "good".
    [NativeManifoldFact]
    public async Task The_Walls_Follow_A_New_Size()
    {
        using var objects = new PlantedObjects();
        var changed = Case(Hollow["changes"]!, "HOL-C03");
        var box = await objects.Made(Box(100, 60, 30));
        var body = await objects.Made(Command(box, Case(Hollow["cases"]!, "HOL-H01")));
        await Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 140, SizeY = 60, SizeZ = 30 });
        await AssertShape(objects, changed, box, body, inside: true);
    }

    [NativeManifoldFact]
    public async Task An_Impossible_Size_Keeps_The_Last_Good_Shape()
    {
        using var objects = new PlantedObjects();
        var changed = Case(Hollow["changes"]!, "HOL-C05");
        var box = await objects.Made(Box(104, 64, 32));
        var body = await objects.Made(Command(box, Case(Hollow["cases"]!, "HOL-H02")));
        Assert.Equal(LimitCheck.Pass, (await objects.Measures()).Wall.Outcome);
        await Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 104, SizeY = 64, SizeZ = 2 });

        var fault = await objects.Session.Read((document, _) => document.Bodies.Single().Fault);
        Assert.Equal((string)changed["fault"]!, fault?.Code);
        Assert.Contains("no space along z: 0 mm", fault!.Message, StringComparison.Ordinal);
        var mesh = (await objects.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = body })).Result!;
        Assert.Equal((double)changed["shownVolume"]!, ManifoldTessellationTests.SignedVolume(mesh), Near);
        var limits = new CheckWallsAndGapsQuery { WallRequirementId = await objects.Limit(1.2), GapRequirementId = await objects.Limit(0.07) };
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, (await objects.Session.Query<WallsAndGapsInfo>(limits)).Error?.Code);
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, (await objects.Session.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = body })).Error?.Code);
        await Refused(objects, new HollowBodyCommand { BodyId = body, Thickness = 1, OpenFaces = "+z", Keep = "outside" }, DiagnosticCodes.GeomBodyFaulted);

        await Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 104, SizeY = 64, SizeZ = 42 });
        Assert.Null(await objects.Session.Read((document, _) => document.Bodies.Single().Fault));
        Assert.Equal((104 * 64 * 42) - (100 * 60 * 40), await Volume(objects.Session, body), Near);
    }

    // Items 3 and 8: a turned and moved cylinder in the two directions, moved again after the step. The volume and the centre are those of the two circles.
    [NativeManifoldTheory]
    [InlineData("outside", 20.0, 18.0, -20.0, 20.0, -18.0)]
    [InlineData("inside", 22.0, 20.0, -22.0, 20.0, -20.0)]
    public async Task A_Moved_Cylinder_Has_Its_True_Volume(string keep, double outer, double inner, double bottom, double top, double floor)
    {
        using var objects = new PlantedObjects();
        var bar = await objects.Made(Cylinder(20, 40));
        var turned = await objects.Made(new TranslateCommand { BodyId = bar, Dx = 3, Dy = 0, Dz = 0 });
        await Applied(objects.Session, Place(turned, 0.8, 0.6, 0, 0, 10, 20, 30));
        var body = await objects.Made(new HollowBodyCommand { BodyId = turned, Thickness = 2, OpenFaces = "+z", Keep = keep });
        await Applied(objects.Session, Place(body, 0.6, 0, 0.8, 0, 1, 2, 3));

        var (whole, space) = (Math.PI * outer * outer * (top - bottom), Math.PI * inner * inner * (top - floor));
        var z = ((whole * (top + bottom) / 2) - (space * (top + floor) / 2)) / (whole - space);
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body });
        Assert.False(mass.Facets);
        Assert.Equal(whole - space, mass.Volume, Near);

        // The placement (0.6, 0, 0.8, 0) turns about y with a cosine of -0.28 and a sine of 0.96.
        Assert.Equal(1 + (-0.28 * 3) + (0.96 * z), mass.Centre.X, Near);
        Assert.Equal(2, mass.Centre.Y, Near);
        Assert.Equal(3 - (0.96 * 3) - (0.28 * z), mass.Centre.Z, Near);
        await Volume(objects.Session, body);

        // The file for other tools has the two true circles, and one flat face for the floor, the outside of the floor and the rim.
        var file = StepReader.Parse((await objects.Session.ReadGeometry((document, _) => StepExport.Write(document))).Content!);
        Assert.Equal((2, 3), (file.Count("CYLINDRICAL_SURFACE"), file.Count("PLANE")));
    }

    // Item 3: a turn and a move that are steps of the body come before the hollow, so the walls are on the turned body.
    [NativeManifoldTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_Turned_Body_Gets_Its_Walls_In_Its_Own_Directions(bool box)
    {
        using var objects = new PlantedObjects();
        var first = await objects.Made(box ? Box(20, 10, 4) : Cylinder(5, 12));
        var turned = await objects.Made(new RotateCommand { BodyId = await objects.Made(new TranslateCommand { BodyId = first, Dx = 5, Dy = 1, Dz = 0 }), Qw = 0.8, Qx = 0.6, Qy = 0, Qz = 0 });
        var before = await Solid(objects.Session, turned);
        var body = await objects.Made(new HollowBodyCommand { BodyId = turned, Thickness = 1, OpenFaces = "+z", Keep = "outside" });
        var after = await Solid(objects.Session, body);
        static HashSet<Vector3R> Corners(KernelSolid solid, FaceTag tag) => [.. solid.Polygons.Where(polygon => polygon.Tag == tag).SelectMany(polygon => polygon.Vertices)];
        Assert.Superset(Corners(before, new FaceTag(first, "-z")), Corners(after, new FaceTag(first, "-z")));

        // The mesh is at the same place as the solid, and its volume is the one of the walls.
        var mesh = (await objects.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = body })).Result!;
        var points = after.Polygons.SelectMany(polygon => polygon.Vertices).Select(corner => corner.ToDoubles()).ToList();
        for (var axis = 0; axis < 3; axis++)
        {
            double Of((double X, double Y, double Z) point) => axis == 0 ? point.X : axis == 1 ? point.Y : point.Z;
            var values = mesh.Positions.Where((_, i) => i % 3 == axis).Select(value => value).ToList();
            Assert.Equal(points.Min(Of), values.Min(), 1e-5);
            Assert.Equal(points.Max(Of), values.Max(), 1e-5);
        }

        await Volume(objects.Session, body);
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = body });
        Assert.Equal(box ? 800 - (18 * 8 * 3) : Math.PI * ((25 * 12) - (16 * 11)), mass.Volume, Near);
    }

    // Item 8: a hole on the axis, made after the hollow, keeps the true volume of each circle.
    [NativeManifoldFact]
    public async Task A_Hole_In_The_Floor_Keeps_The_True_Volume()
    {
        using var objects = new PlantedObjects();
        var bar = await objects.Made(Cylinder(20, 40));
        var body = await objects.Made(new HollowBodyCommand { BodyId = bar, Thickness = 2, OpenFaces = "+z", Keep = "outside" });
        var drilled = await objects.Made(new HoleCommand { BodyId = body, FeatureId = bar, Element = "-z", X = 0, Y = 0, Z = -20, Diameter = 5, Depth = 2 });
        var mass = await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = drilled });
        Assert.False(mass.Facets);
        Assert.Equal(Math.PI * ((400 * 40) - (324 * 38) - (6.25 * 2)), mass.Volume, Near);
    }

    // Item 8: the wall of the space hides no part. The wall that turns outward is known when the hollow makes it. When the hollow cuts into its body, the
    // check of a fit gets one step that it cannot read, as for a hole, so it does not say "good".
    [NativeManifoldTheory]
    [InlineData("outside", 1)]
    [InlineData("inside", 0)]
    public async Task The_Space_Is_The_Wall_Of_A_Hole(string keep, int unread)
    {
        using var objects = new PlantedObjects();
        var bar = await objects.Made(Cylinder(20, 40));
        var body = await objects.Made(new HollowBodyCommand { BodyId = bar, Thickness = 2, OpenFaces = "+z", Keep = keep });
        var counts = await objects.Session.Read((document, _) =>
        {
            var hidden = new HiddenParts(KernelWalk.Of(SectionView.Live(document)));
            return KernelProjection.Curves(SectionView.Live(document), body).ToDictionary(curve => curve.Value.Radius, curve => hidden.Of(body, curve.Key).Count);
        });
        Assert.Equal((2, unread, 0), (counts.Count, counts.MaxBy(pair => pair.Key).Value, counts.MinBy(pair => pair.Key).Value));

        // A later hole cuts the side that turns outward, so one more step is not read.
        var floor = keep == "outside" ? bar : body;
        var drilled = await objects.Made(new HoleCommand { BodyId = body, FeatureId = floor, Element = "-z", X = 0, Y = 0, Z = keep == "outside" ? -20 : -22, Diameter = 5, Depth = 2 });
        var side = new FaceTag(floor, "side");
        Assert.Equal(unread + 1, await objects.Session.Read((document, _) => new HiddenParts(KernelWalk.Of(SectionView.Live(document))).Of(drilled, side).Count));
    }

    // Item 1: the new body keeps what the person gave to the body. Item 9: a datum on a face that becomes open gets a fault when the body is the space.
    [NativeManifoldTheory]
    [InlineData("outside", false)]
    [InlineData("inside", true)]
    public async Task The_Body_Keeps_Its_Name_Its_Place_And_Its_Role(string keep, bool gone)
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(Box(100, 60, 30));
        var open = await objects.Made(new CreateDatumCommand { FeatureId = box, Element = "+z" }, "datumId");
        var side = await objects.Made(new CreateDatumCommand { FeatureId = box, Element = "+y" }, "datumId");
        foreach (var command in new Command[]
        {
            new RenameBodyCommand { BodyId = box, NewName = "Tray" }, new SetBodyVisibilityCommand { BodyId = box, Visible = false }, new SetBodyRoleCommand { BodyId = box, Role = "context" },
            Place(box, 0, 1, 0, 0, 1, 2, 3),
        })
            await Applied(objects.Session, command);
        var before = await objects.Session.Read((document, _) => document.Bodies.Single());

        var body = await objects.Made(new HollowBodyCommand { BodyId = box, Thickness = 2, OpenFaces = "+z", Keep = keep });

        var after = await objects.Session.Read((document, _) => document.Bodies.Single());
        Assert.Equal((body, "Tray", false, before.Placement, before.Role), (after.Handle.Id, after.Name, after.Visible, after.Placement, after.Role));
        var datums = await objects.Session.Read((document, _) => document.Datums.ToDictionary(datum => datum.Id));
        Assert.Equal((gone, false), (datums[open].Fault is not null, datums[side].Fault is not null));
    }

    // Item 7: undo, redo, and a save with an open give the same bodies.
    [NativeManifoldFact]
    public async Task The_Hollow_Follows_An_Undo_And_An_Open()
    {
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, path);
            var (bar, body) = (Guid.NewGuid(), Guid.NewGuid());
            await Applied(session, Cylinder(18, 38) with { CommandId = bar });
            await Applied(session, new HollowBodyCommand { CommandId = body, BodyId = bar, Thickness = 2, OpenFaces = "+z", Keep = "inside" });
            var small = await Volume(session, body);
            await Applied(session, new SetCylinderSizeCommand { CylinderId = bar, Radius = 28, Height = 38 });
            var large = await Volume(session, body);
            Assert.NotEqual(small, large, 1.0);
            await Applied(session, new UndoCommand());
            Assert.Equal(small, await Volume(session, body));
            await Applied(session, new RedoCommand());
            Assert.Equal(large, await Volume(session, body));
            var bodies = await session.Read((document, _) => document.Bodies.ToList());
            session.Close();

            using var second = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(second));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            Assert.Equal(large, await Volume(opened, body));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // A second calculation with no solid. The planes of the body and of the walls cut space into cells, and one point of a cell says what it is: material
    // when it is less than the thickness from a closed face, on the side of keep. The volume, the refusals and the count of the parts come from the cells.
    [Theory]
    [InlineData(1, 400)]
    [InlineData(2, 400)]
    public void The_Hollow_Agrees_With_A_Second_Calculation(int seed, int count)
    {
        var random = new Random(seed);
        var (made, refused) = (0, 0);
        for (var i = 0; i < count; i++)
        {
            var box = Box(random.Next(1, 9), random.Next(1, 9), random.Next(1, 9)) with { CommandId = Guid.NewGuid() };
            var open = new[] { "+x", "-x", "+y", "-y", "+z", "-z" }.Where(_ => random.Next(2) == 0).ToHashSet();
            var hollow = new HollowBodyCommand
            {
                CommandId = Guid.NewGuid(), BodyId = box.CommandId, Thickness = random.Next(1, 9) / 2.0, OpenFaces = string.Join('|', open), Keep = random.Next(2) == 0 ? "inside" : "outside",
            };
            var said = $"{box.SizeX} x {box.SizeY} x {box.SizeZ}, {hollow.Thickness}, {hollow.OpenFaces}, {hollow.Keep}";
            var expected = Cells([box.SizeX, box.SizeY, box.SizeZ], hollow.Thickness, open, hollow.Keep == "inside");
            var (shape, code, _) = HollowShape.Of(hollow, new KernelWalk(Guid.NewGuid(), FeatureGraph.Of(new List<LogEntry> { new(box, new BackendIdentity("None", "1")) }), _ => throw new InvalidOperationException("no extrude"), _ => null));
            Assert.True(expected is null == shape is null, said);
            if (shape is null)
            {
                Assert.Equal(DiagnosticCodes.HollowInvalid, code);
                refused++;
                continue;
            }

            Assert.True(PlanarBoolean.Subtract(shape.Outer.Solid!, shape.Cutter.Solid!)!.Volume() == Rational.FromDouble(expected!.Value), said);
            made++;
        }

        Assert.InRange(made, count / 5, count);
        Assert.InRange(refused, count / 10, count);
    }

    private static double? Cells(double[] size, double wall, HashSet<string> open, bool inside)
    {
        var cuts = size.Select(length => new[] { (-length / 2) - wall, -length / 2, (-length / 2) + wall, (length / 2) - wall, length / 2, (length / 2) + wall }.Distinct().Order().ToArray()).ToArray();
        var parts = new Dictionary<(int, int, int), double>();
        var space = false;
        for (var i = 0; i + 1 < cuts[0].Length; i++)
        {
            for (var j = 0; j + 1 < cuts[1].Length; j++)
            {
                for (var k = 0; k + 1 < cuts[2].Length; k++)
                {
                    int[] at = [i, j, k];
                    var (inBody, inReach, atWall, volume) = (true, true, false, 1.0);
                    for (var axis = 0; axis < 3; axis++)
                    {
                        var (low, high) = (cuts[axis][at[axis]], cuts[axis][at[axis] + 1]);
                        volume *= high - low;
                        foreach (var sign in new[] { 1, -1 })
                        {
                            // How far the middle of the cell is outside of this face.
                            var past = (sign * (low + high) / 2) - (size[axis] / 2);
                            var closed = !open.Contains((sign > 0 ? "+" : "-") + "xyz"[axis]);
                            inBody &= past < 0;
                            inReach &= past < (closed ? wall : 0);
                            atWall |= closed && past > -wall;
                        }
                    }

                    if (inside ? inReach && !inBody : inBody && atWall)
                        parts[(i, j, k)] = volume;
                    space |= inBody && (inside || !atWall);
                }
            }
        }

        if (open.Count == 0 || parts.Count == 0 || !space)
            return null;
        HashSet<(int, int, int)> seen = [parts.Keys.First()];
        var next = new Stack<(int, int, int)>(seen);
        while (next.TryPop(out var cell))
        {
            var (x, y, z) = cell;
            foreach (var beside in new[] { (x + 1, y, z), (x - 1, y, z), (x, y + 1, z), (x, y - 1, z), (x, y, z + 1), (x, y, z - 1) })
            {
                if (parts.ContainsKey(beside) && seen.Add(beside))
                    next.Push(beside);
            }
        }

        return seen.Count == parts.Count ? parts.Values.Sum() : null;
    }

    private static SetHollowCommand Change(Guid hollow, double thickness, string keep, string open = "+z")
        => new() { HollowId = hollow, Thickness = thickness, OpenFaces = open, Keep = keep };

    // Row B4.4 (ADR-0314): the flat cases of a change, each with its undo and its redo.
    [NativeManifoldTheory]
    [InlineData("HOL-C01", 3)]
    [InlineData("HOL-C02", 3)]
    [InlineData("HOL-C06", 32)]
    [InlineData("HOL-C07", 0)]
    [InlineData("HOL-C08", 0)]
    [InlineData("HOL-C10", 2)]
    public async Task A_Change_Gives_The_Shape_Of_The_Case(string id, double wall)
    {
        using var objects = new PlantedObjects();
        var given = Case(Hollow["changes"]!, id);
        var typed = id == "HOL-C10";
        var start = typed ? null : Case(Hollow["cases"]!, (string)given["start"]!);
        var first = start is null ? await objects.Made(Box(100, 60, 30)) : await Body(objects, start);
        var made = start is null ? new HollowBodyCommand { BodyId = first, Thickness = 2, OpenFaces = "+z", Keep = HollowBodyCommand.Outside } : Command(first, start);
        var body = await objects.Made(made);
        var before = await Volume(objects.Session, body);
        if (typed)
            Assert.Equal((double)given["before"]!["volume"]!, before, Near);
        var keep = typed ? HollowBodyCommand.Inside : made.Keep;
        Command change = wall == 0 ? new RemoveFeatureCommand { FeatureId = body } : Change(body, wall, keep);
        if (given["code"] is { } code)
        {
            Assert.Equal((string)code!, (await objects.Session.Apply(change)).Error?.Code);
            Assert.Equal((double)given["shownVolume"]!, await Volume(objects.Session, body), Near);
            return;
        }

        await Applied(objects.Session, change);
        await AssertShape(objects, given, first, body, keep == HollowBodyCommand.Inside);
        await Applied(objects.Session, new UndoCommand());
        Assert.Equal(before, await Volume(objects.Session, body), Near);
        await Applied(objects.Session, new RedoCommand());
        await AssertShape(objects, given, first, body, keep == HollowBodyCommand.Inside);
        if (wall == 0)
            return;
        var row = (await objects.Asked<FeaturesInfo>(new GetFeaturesQuery())).Features.Single(item => item.FeatureId == body);
        Assert.Equal((wall, "+z", keep), (row.Values!["thickness"], row.Choices!["openFaces"], row.Choices["keep"]));
    }

    // The second way: a chain of changes ends at the solid of a new hollow with the last values, and a refused change moves nothing.
    [NativeManifoldFact]
    public async Task A_Chain_Of_Changes_Is_A_New_Hollow()
    {
        var random = new Random(4404);
        string[] faces = ["+x", "-x", "+y", "-y", "+z", "-z"];
        using var objects = new PlantedObjects();
        var body = await objects.Made(new HollowBodyCommand { BodyId = await objects.Made(Box(10, 8, 6)), Thickness = 1, OpenFaces = "+z", Keep = HollowBodyCommand.Outside });
        for (var i = 0; i < 25; i++)
        {
            var open = string.Join('|', faces.Where(_ => random.Next(3) == 0));
            var (wall, keep) = (random.Next(1, 14) / 4.0, random.Next(2) == 0 ? HollowBodyCommand.Inside : HollowBodyCommand.Outside);
            var last = await Volume(objects.Session, body);
            var set = await objects.Session.Apply(Change(body, wall, keep, open));
            var name = Guid.NewGuid();
            var fresh = await objects.Session.Apply(new HollowBodyCommand { CommandId = name, BodyId = await objects.Made(Box(10, 8, 6)), Thickness = wall, OpenFaces = open, Keep = keep });
            Assert.Equal((fresh.Status, fresh.Error?.Code), (set.Status, set.Error?.Code));
            Assert.Equal(set.Status == CommandStatus.Applied ? await Volume(objects.Session, name) : last, await Volume(objects.Session, body), Near);
        }
    }

    // ADR-0314 items 3 and 4: a later step or a record that would read another face stops the change, a lid follows, and a later step that cannot follow gets the fault.
    [NativeManifoldTheory]
    [InlineData("round", 2, "outside", "inside", "+z", "E-FEATURE-NOT-REMOVABLE")]
    [InlineData("round", 1, "outside", "outside", "+z", null)]
    [InlineData("record", 2, "outside", "inside", "+z", "E-FEATURE-NOT-REMOVABLE")]
    [InlineData("record", 2, "inside", "inside", "+z|+x", "E-FEATURE-NOT-REMOVABLE")]
    [InlineData("record", 1, "outside", "outside", "+z", null)]
    [InlineData("move", 2, "outside", "inside", "+z", null)]
    [InlineData("datum", 2, "outside", "inside", "+z", "E-FEATURE-NOT-REMOVABLE")]
    [InlineData("datum", 1, "outside", "outside", "+z", null)]
    [InlineData("mirror", 2, "outside", "inside", "+z", "E-FEATURE-NOT-REMOVABLE")]
    [InlineData("mirror", 1, "outside", "outside", "+z", null)]
    [InlineData("record", 2, "outside", "outside", "+z|+x", "E-FEATURE-NOT-REMOVABLE")]
    [InlineData("hole", 2, "outside", "outside", "+z|+x", "E-FEATURE-NOT-REMOVABLE")]
    [InlineData("rim", 2, "outside", "outside", "+x", "E-FEATURE-NOT-REMOVABLE")]
    [InlineData("before", 2, "outside", "inside", "+z", null)]
    [InlineData("hole", 1.5, "outside", "outside", "+z|-x", null)]
    public async Task A_Reader_Of_A_Face_Never_Reads_Another_One(string later, double wall, string start, string keep, string open, string? code)
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(Box(40, 30, 20));
        if (later == "before")
            await objects.Made(new CreateDatumCommand { FeatureId = box, Element = "+x" }, "datumId");
        var body = await objects.Made(new HollowBodyCommand { BodyId = box, Thickness = 2, OpenFaces = later == "rim" ? "+z|+x" : "+z", Keep = start });
        var live = body;
        if (later == "round")
            live = await objects.Made(new RoundEdgesCommand { BodyId = body, Edges = $"face:{box}:+x,face:{box}:+y", Radius = 0.5 });
        else if (later == "move")
            live = await objects.Moved(body, 5, 0, 0);
        else if (later == "hole")
            live = await objects.Made(new HoleCommand { BodyId = body, FeatureId = box, Element = "+x", X = 20, Y = 0, Z = 0, Diameter = 4, Depth = 1 });
        else if (later == "mirror")
            await objects.Made(new MirrorBodyCommand { BodyId = body, Mode = "new", FeatureId = box, Element = "+x" });
        else if (later == "datum")
            await objects.Made(new CreateDatumCommand { FeatureId = box, Element = "+x" }, "datumId");
        else if (later != "before")
            await objects.Made(new AddRequirementCommand { Text = "flat", Value = 1, Unit = "mm", Status = "to-verify", References = $"face:{box}:{(later == "rim" ? "+z" : "+x")}" }, "requirementId");
        var result = await objects.Session.Apply(Change(body, wall, keep, open));
        var fault = await objects.Session.Read((document, _) => document.Bodies.Single(item => item.Handle.Id == live).Fault?.Code);
        Assert.Equal(code, result.Error?.Code ?? fault);
        Assert.Equal(code?[0] == 'E', result.Status == CommandStatus.Rejected);
    }
}
