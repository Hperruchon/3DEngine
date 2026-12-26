using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Making;
using Design.Contracts.Mechanics;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics;

// ADR-0810 (row S7.5, TASK-1632): the floor of a project, the contact shape of a body and the friction between the two.
public sealed class FloorRecordTests
{
    private static DocumentSession Session(IGeometryBackend? backend = null) => new(DesignHosting.CreateDefault(backend ?? new InProcessMeshBackend()));

    private static async Task<Guid> Applied(DocumentSession session, Command command, string output = "bodyId")
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : Guid.Empty;
    }

    private static async Task Refused(DocumentSession session, Command command, string code, string reason)
    {
        var result = await session.Apply(command);
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Contains(reason, result.Error!.Message, StringComparison.Ordinal);
    }

    private static Task<Guid> Box(DocumentSession session, double size = 20) => Applied(session, new CreateBoxCommand { SizeX = size, SizeY = size, SizeZ = size });

    private static async Task<Guid> Sheet(DocumentSession session, string key)
        => await Applied(session, new AddDataSheetCommand { Sheet = (await session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets.Single(sheet => sheet.Key == key).Text }, "sheetId");

    private static async Task Material(DocumentSession session, Guid body, string key)
        => await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = await Sheet(session, key), Filling = "full" });

    private static SetFloorCommand Floor(string surface = "steel", double height = 0, double x = 0, double z = 1) => new() { Height = height, NormalX = x, NormalY = 0, NormalZ = z, Surface = surface };

    private static SetContactShapeCommand Wheel(Guid body, string? surface = null, double radius = 20)
        => new() { BodyId = body, Kind = "wheel", CentreX = 1, CentreY = 2, CentreZ = 3, AxisX = 0, AxisY = 1, AxisZ = 0, Radius = radius, Width = 8, Surface = surface };

    private static SetContactShapeCommand Faces(Guid body, string? surface) => new() { BodyId = body, Kind = "faces", Surface = surface };

    private static AddInstanceCommand Copy(Guid source, double dx) => new() { SourceId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = dx, Dy = 0, Dz = 0 };

    private static async Task<FloorInfo> FloorOf(DocumentSession session) => (await session.Query<FloorInfo>(new GetFloorQuery())).Result!;

    private static async Task<IReadOnlyList<ContactShapeEntry>> Shapes(DocumentSession session) => (await session.Query<ContactShapesInfo>(new GetContactShapesQuery())).Result!.Shapes;

    private static async Task<ContactShapeEntry?> Of(DocumentSession session, Guid body) => (await Shapes(session)).SingleOrDefault(item => item.BodyId == body);

    [Fact]
    public async Task A_Floor_And_A_Contact_Shape_Survive_Undo_Redo_Save_And_Open()
    {
        var session = Session();
        var path = Path.Combine(Path.GetTempPath(), $"S7.5-{Guid.NewGuid()}{DocumentFile.Extension}");
        DocumentFile.Create(session, path);
        Assert.Null((await FloorOf(session)).Floor);
        var body = await Box(session);
        await Applied(session, Floor(height: 0.1 + 0.2, x: 0.1));
        await Applied(session, Wheel(body, "rubber", radius: 20.1));
        // The independent copy of a body with no contact shape has none. The open below runs this step again.
        var free = await Applied(session, new MakeIndependentCommand { BodyId = await Applied(session, Copy(await Box(session), 50)) });
        Assert.Null(await Of(session, free));
        var shape = (await Of(session, body))!;
        Assert.Equal(new ContactShapeRecord(body, "wheel", new(1, 2, 3), new(0, 1, 0), 20.1, 8, "rubber", shape.Shape.Geometry), shape.Shape);
        Assert.Equal((false, true), (shape.OfSource, shape.IsCurrent));

        // A second floor takes the place of the first one, and one Undo gives the first one again.
        await Applied(session, Floor("unknown"));
        Assert.Equal(new FloorRecord(0, 0, 0, 1, "unknown"), (await FloorOf(session)).Floor);
        await Applied(session, new UndoCommand());
        await Applied(session, new RemoveContactShapeCommand { BodyId = body });
        await Applied(session, new RemoveFloorCommand());
        Assert.Null((await FloorOf(session)).Floor);
        Assert.Empty(await Shapes(session));
        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        await Applied(session, new RedoCommand());
        await Applied(session, new UndoCommand());

        try
        {
            session.Close();
            var opened = Session();
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(new FloorRecord(0.1 + 0.2, 0.1, 0, 1, "steel"), (await FloorOf(opened)).Floor);
            Assert.Equal(shape, await Of(opened, body));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task A_Wrong_Floor_Or_Shape_Is_Refused()
    {
        var session = Session();
        var body = await Box(session);
        const string floor = DiagnosticCodes.FloorInvalid, shape = DiagnosticCodes.ContactShapeInvalid;
        await Refused(session, new RemoveFloorCommand(), DiagnosticCodes.FloorNotFound, "no floor");
        await Refused(session, Floor(height: double.NaN), floor, "height");
        await Refused(session, Floor(z: 0, x: 1), floor, "above 0");
        await Refused(session, Floor(z: -1), floor, "above 0");
        await Refused(session, Floor(z: 1e-200), floor, "normal");
        await Refused(session, Floor(""), floor, "surface");
        await Refused(session, Floor("Steel"), floor, "surface");
        await Refused(session, Floor("pla+steel"), floor, "surface");
        await Refused(session, Floor(new string('a', 50)), floor, "surface");
        await Applied(session, Floor(new string('a', 49)));
        await Refused(session, Floor(new string('a', 49)), floor, "changes nothing");

        await Refused(session, Wheel(Guid.NewGuid()), DiagnosticCodes.MakingBodyNotFound, "No live body");
        await Refused(session, new RemoveContactShapeCommand { BodyId = body }, shape, "no contact shape");
        await Refused(session, Wheel(body) with { Kind = "disc" }, shape, "not in the list");
        await Refused(session, Wheel(body) with { Kind = "ball" }, shape, "A ball and the faces have none");
        await Refused(session, Wheel(body) with { CentreZ = null }, shape, "three numbers of a centre");
        await Refused(session, Wheel(body) with { Width = null }, shape, "a width");
        await Refused(session, Wheel(body) with { AxisY = 0 }, shape, "length of 0");
        await Refused(session, Wheel(body) with { CentreX = double.PositiveInfinity }, shape, "not finite");
        await Refused(session, Wheel(body, radius: 0), shape, "above 0 mm");
        await Refused(session, Wheel(body, "a b"), shape, "surface");
        await Refused(session, Faces(body, null) with { Radius = 2 }, shape, "The faces have none");
        await Applied(session, Wheel(body));
        await Refused(session, Wheel(body), shape, "changes nothing");
    }

    // ADR-0810 item 3. The numbers stay on the same matter in a move, and they are of another shape after a cut.
    [NativeManifoldFact]
    public async Task A_Contact_Shape_Follows_The_Steps_Of_Its_Body()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var source = await Box(session);
        var (copy, own) = (await Applied(session, Copy(source, 50)), await Applied(session, Copy(source, 100)));
        await Applied(session, Wheel(source, "rubber"));
        Assert.Equal((true, true, "rubber"), ((await Of(session, copy))!.OfSource, (await Of(session, copy))!.IsCurrent, (await Of(session, copy))!.Shape.Surface));
        await Applied(session, Wheel(own, "wood"));

        // A place changes no number. A turn makes the shape again: x stays, y goes to z, and z goes to -y.
        await Applied(session, new PlaceBodyCommand { BodyId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 10, Dy = 0, Dz = 0 });
        Assert.Equal(new DatumPoint(1, 2, 3), (await Of(session, source))!.Shape.Centre);
        await Applied(session, new PlaceBodyCommand { BodyId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 0 });
        var turned = await Applied(session, new RotateCommand { BodyId = source, Qw = 1, Qx = 1, Qy = 0, Qz = 0 });
        foreach (var body in new[] { turned, copy, own })
        {
            var now = (await Of(session, body))!;
            Assert.Equal((new DatumPoint(1, -3, 2), new BodyDirection(0, 0, 1), true), (now.Shape.Centre, now.Shape.Axis, now.IsCurrent));
        }

        var free = await Applied(session, new MakeIndependentCommand { BodyId = copy });
        Assert.Equal((false, true, "rubber"), ((await Of(session, free))!.OfSource, (await Of(session, free))!.IsCurrent, (await Of(session, free))!.Shape.Surface));

        // A cut is another shape: the wheel stays, and the answer says that it is old.
        var cut = await Applied(session, new SubtractCommand { MinuendBodyId = turned, SubtrahendBodyId = await Box(session, 5) });
        Assert.False((await Of(session, cut))!.IsCurrent);
        Assert.Equal((source, "rubber"), ((await Of(session, cut))!.Shape.BodyId, (await Of(session, cut))!.Shape.Surface));
        await Applied(session, new UndoCommand());
        Assert.True((await Of(session, turned))!.IsCurrent);
    }

    [NativeManifoldFact]
    public async Task A_Mirrored_Copy_Has_The_Mirrored_Wheel()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var source = await Box(session);
        await Applied(session, Wheel(source, "rubber") with { AxisX = 1 });
        var mirrored = await Applied(session, new MirrorBodyCommand { BodyId = source, Mode = "new", Plane = "yz" });
        var used = (await Of(session, mirrored))!;
        Assert.Equal((new DatumPoint(-1, 2, 3), new BodyDirection(-1, 1, 0), true, true), (used.Shape.Centre, used.Shape.Axis, used.OfSource, used.IsCurrent));

        // The same numbers as its own record: a turn of the source gives the same answer in the two ways.
        await Applied(session, Wheel(mirrored, "rubber") with { CentreX = -1, AxisX = -1 });
        var turned = await Applied(session, new RotateCommand { BodyId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 1 });
        var own = (await Of(session, mirrored))!;
        await Applied(session, new RemoveContactShapeCommand { BodyId = mirrored });
        var shared = (await Of(session, mirrored))!;
        Assert.Equal((shared.Shape.Centre, shared.Shape.Axis, true, true), (own.Shape.Centre, own.Shape.Axis, own.IsCurrent, shared.IsCurrent));

        // With its source gone, the copy keeps what it used. It has the fault of a lost source, so its shape is not judged.
        await Applied(session, new RemoveBodyCommand { BodyId = turned });
        var alone = Assert.Single(await Shapes(session));
        Assert.Equal((mirrored, shared.Shape.Centre, shared.Shape.Axis, "rubber", false, false), (alone.BodyId, alone.Shape.Centre, alone.Shape.Axis, alone.Shape.Surface, alone.OfSource, alone.IsCurrent));
        var (key, fault) = await session.Read((document, _) => (document.Bodies.Single().GeometryKey, document.Bodies.Single().Fault));
        Assert.Equal(key, alone.Shape.Geometry);
        Assert.NotNull(fault);
        await Applied(session, new RemoveBodyCommand { BodyId = mirrored });
        Assert.Equal(0, await session.Read((document, _) => document.Records<ContactShapeRecord>().Count()));
    }

    // A union of two surfaces has no known surface, and one of the same surface keeps it.
    [NativeManifoldTheory]
    [InlineData("rubber", "rubber", "rubber")]
    [InlineData("rubber", "wood", "unknown")]
    [InlineData("rubber", null, "unknown")]
    [InlineData(null, "rubber", "unknown")]
    [InlineData(null, null, null)]
    public async Task A_Union_Keeps_A_Surface_Only_When_The_Two_Agree(string? first, string? second, string? expected)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var (one, two) = (await Box(session), await Box(session, 25));
        await Applied(session, Floor());
        await Material(session, one, "pla-basic");
        await Applied(session, new SetBodyMaterialCommand { BodyId = two, MaterialId = (await session.Query<MakingInfo>(new GetMakingQuery())).Result!.Bodies.Single(item => item.BodyId == one).MaterialId, Filling = "full" });
        if (first is not null)
            await Applied(session, Faces(one, first));
        if (second is not null)
            await Applied(session, Faces(two, second));
        var made = await Applied(session, new UnionCommand { FirstBodyId = one, SecondBodyId = two });
        Assert.Equal(expected, (await Of(session, made))?.Shape.Surface);
        Assert.Equal(expected ?? "pla", Assert.Single((await FloorOf(session)).Contacts).Surface);
    }

    // The ball of the second body is not lost in silence: its numbers stay, and the answer says that they are old.
    [NativeManifoldTheory]
    [InlineData(null, null, null)]
    [InlineData("rubber", "rubber", "rubber")]
    [InlineData("rubber", "wood", "unknown")]
    public async Task A_Union_Keeps_The_Numbers_Of_Its_Foot(string? leg, string? foot, string? expected)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var (one, two) = (await Box(session), await Box(session, 25));
        if (leg is not null)
            await Applied(session, Faces(one, leg));
        await Applied(session, Wheel(two, foot));
        var made = (await Of(session, await Applied(session, new UnionCommand { FirstBodyId = one, SecondBodyId = two })))!;
        Assert.Equal((one, "wheel", 20.0, expected, false), (made.Shape.BodyId, made.Shape.Kind, made.Shape.Radius, made.Shape.Surface, made.IsCurrent));
        await Applied(session, new UndoCommand());
        Assert.True((await Of(session, two))!.IsCurrent);
    }

    // The words of DAT-113 with the sheets of the library: the project gives the friction, and MachineStand gives the word.
    [Fact]
    public async Task The_Pair_Of_DAT_113_Decides_And_Never_A_Near_One()
    {
        var session = Session();
        var part = await Box(session);
        await Material(session, part, "pla-basic");
        foreach (var pair in new[] { "pla+pla", "pla+steel" })
            await Sheet(session, pair);

        async Task<FloorContact> On(string surface)
        {
            await Applied(session, Floor(surface));
            return await session.Read((document, _) => SurfaceFriction.Between(SectionView.Live(document), document.Bodies.Single(), surface));
        }

        // The block is flat on the slope and it pushes with 50 N.
        static StandAnswer Word(FloorContact contact, double degrees)
        {
            var turn = Slope(degrees, 0, out var normal);
            var mass = 50 / 9.81 / Math.Cos(degrees * Math.PI / 180);
            return MachineStand.Of(Alone(Solid(mass, BlockSize), normal * (BlockSize.Z / 2), turn), [],
                [.. Corners(0, BlockSize, new(null, default, normal), contact.Start.Low!.Value).Select(point => new StandPoint(point with { Status = contact.Start.State }, contact.Start.High, true))], [], []);
        }

        static double Until(FloorContact contact, Verdict last)
        {
            var (low, high) = (0.0, 30.0);
            while (high - low > 1e-9)
                (low, high) = (low + high) / 2 is var middle && Word(contact, middle).Word >= last ? (middle, high) : (low, middle);
            return low;
        }

        using var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Ground", "DAT-113.json"));
        JsonElement Expected(string name) => file.RootElement.GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == name);
        void Holds(string name, double found) => Assert.Equal(Expected(name).GetProperty("value").GetDouble(), found, Expected(name).GetProperty("tolerance").GetDouble());
        void Says(string name, FloorContact contact, double degrees)
            => Assert.Equal(Expected(name).GetProperty("verdict").GetString(), Word(contact, degrees).Word switch { Verdict.NotVerified => "not-verified", var word => word.ToString().ToLowerInvariant() });

        var steel = await On("steel");
        Assert.Equal(("pla", "pla+steel", ValueState.Published, ValueState.Published), (steel.Surface, steel.Pair, steel.Start.State, steel.Slide.State));
        Assert.Equal([0.20, 0.30, 0.14, 0.23], new[] { steel.Start.Low, steel.Start.High, steel.Slide.Low, steel.Slide.High }.Select(side => Math.Round(side!.Value, 12)));
        Holds("PLA on steel: good up to", Until(steel, Verdict.Good));
        Holds("PLA on steel: slope where it slips for sure", Until(steel, Verdict.Depends));
        Holds("PLA on steel: lowest slope where it can slip", Math.Atan(steel.Start.Low!.Value) * 180 / Math.PI);
        foreach (var degrees in new[] { 9, 10, 11, 17 })
            Says($"steel, {degrees} degrees: word", steel, degrees);

        var pla = await On("pla");
        Holds("PLA on PLA: good up to", Until(pla, Verdict.Good));
        Says("PLA on PLA, 5 degrees: word", pla, 5);
        Says("PLA on PLA, 6 degrees: word", pla, 6);
        // The sheet has the start of the slip only, so the query names the part.
        var onPla = await session.Query<FloorInfo>(new GetFloorQuery());
        Assert.Equal(DiagnosticCodes.FloorFrictionUnknown, Assert.Single(onPla.Diagnostics).Code);
        Assert.StartsWith("start of the slip", Assert.Single(Assert.Single(onPla.Result!.Contacts).Conditions));

        // Another state of the same steel has no sheet, and neither has a foot with no material.
        static void NotKnown(LowHigh range, double most) => Assert.Equal((0, null, most, ValueState.Unknown), (range.Low, range.Value, range.High, range.State));
        var painted = await On("painted-steel");
        Assert.Null(painted.Pair);
        NotKnown(painted.Start, 1.0);
        NotKnown(painted.Slide, 1.0);
        NotKnown(painted.Bounce, 0.9);
        Says("painted steel, 9 degrees: word", painted, 9);
        await Applied(session, new SetBodyMaterialCommand { BodyId = part, Filling = "full" });
        var bare = await On("steel");
        Assert.Equal((null, null), (bare.Surface, bare.Pair));
        NotKnown(bare.Start, 1.0);
        var warning = Assert.Single((await session.Query<FloorInfo>(new GetFloorQuery())).Diagnostics);
        Assert.Equal((Severity.Warning, DiagnosticCodes.FloorFrictionUnknown), (warning.Severity, warning.Code));
    }

    // "Mon sol accroche assez": the person types the friction of a floor that nobody knows. A surface of the part that nobody knows never has a pair.
    [Fact]
    public async Task A_Typed_Friction_Is_For_Its_Pair_Only()
    {
        var session = Session();
        var part = await Box(session);
        await Material(session, part, "pla-basic");
        await Applied(session, Floor("unknown"));
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = $$"""{"format":1,"family":"surface-pair","key":"pla+unknown","version":1,"name":"Test","values":[{{MotorRecordTests.Value("friction", "0.5", "1", state: "typed")}}]}""" }, "sheetId");
        var typed = Assert.Single((await FloorOf(session)).Contacts);
        Assert.Equal(("pla+unknown", 0.5, 0.5), (typed.Pair, typed.Start.Value, typed.Slide.Value));
        await Applied(session, Faces(part, "unknown"));
        Assert.Equal((null, 0.0, 1.0, "unknown"), (Assert.Single((await FloorOf(session)).Contacts) is var bare ? (bare.Pair, bare.Start.Low, bare.Start.High, bare.Start.State) : default));
        await Applied(session, new RemoveContactShapeCommand { BodyId = part });
        await Applied(session, new RemoveDataSheetCommand { SheetId = sheet });
        Assert.Null(Assert.Single((await FloorOf(session)).Contacts).Pair);
    }

    // The key of the kept result holds the floor and its friction, and a motion that holds no body is the one of a free machine (ADR-0821).
    [Fact]
    public async Task A_Changed_Floor_Changes_The_Key_Of_A_Motion()
    {
        var project = new MachineReaderTests.Project();
        var box = await project.Box((0, 0, 0), (20, 20, 20));
        await Material(project.Session, box, "pla-basic");
        await Refused(project.Session, new AddMotionCommand { MotionName = "M", Orders = "[]", HeldBodyIds = "", WeightX = 0, WeightY = 0, WeightZ = -1 }, DiagnosticCodes.MotionNoHolder, "no floor");
        var steel = await Sheet(project.Session, "pla+steel");
        var held = await project.Motion([box]);
        async Task<MachineReading> Reading(Guid motion) => await project.Session.Read((document, _) =>
            MachineReader.Begin(SectionView.Live(document), new InProcessMeshBackend(), document.Records<MotionRecord>().Single(item => item.Id == motion), CancellationToken.None));
        async Task<string> Key() => MotionInputs.Of("Test", 1, await Reading(held)).Key();

        var keys = new List<string> { await Key() };
        foreach (var change in new Command[]
        {
            Floor(), Floor(height: 5), Floor(x: 0.1), Floor("wood"), Floor(), Wheel(box), Wheel(box, radius: 21), Wheel(box, "rubber"),
            new RemoveContactShapeCommand { BodyId = box },
            new SetDataValueCommand { SheetId = steel, Key = "friction", Low = "0.1", High = "0.2", Unit = "1", State = "typed", Source = "Written for the test." },
        })
        {
            await Applied(project.Session, change);
            keys.Add(await Key());
            Assert.True(keys[^1] != keys[^2], $"{change.Name} keeps the key.");
        }

        // The second floor of steel gives the first key again.
        Assert.Equal(keys[1], keys[5]);
        var stands = await project.Motion([]);
        Assert.Equal((true, 1), ((await Reading(stands)).IsFree, (await Reading(stands)).Bodies.Count));
        Assert.False((await Reading(held)).IsFree);

        // With two bodies that no joint ties, nobody knows which one the motion speaks of.
        await project.Box((100, 0, 0), (20, 20, 20));
        Assert.Contains((await Reading(stands)).Findings, finding => finding is { Kind: MachineWords.NothingHeld, Best: Verdict.NotVerified });
        await Applied(project.Session, Wheel(box));
        await Applied(project.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 20, SizeY = 20, SizeZ = 21 });
        Assert.Equal([box], (await Reading(held)).Findings.Single(finding => finding.Kind == MachineWords.OldContactShape).Ids);
    }
}
