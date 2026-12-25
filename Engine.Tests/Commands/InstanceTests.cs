using System.Globalization;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Features;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// ADR-0262 (phase P20a, TASK-0578): an instance of a body. ADR-0262 names this file in enforced-by. An instance has the shape of
// its source at its own placement and no geometry of its own (item 1); AddInstance makes it (item 2); it follows each change of
// the shape of its source, and a step that consumes it is refused (item 3); it keeps its last shape with a fault when its source
// is gone (item 4).
public sealed class InstanceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-instance-" + Guid.NewGuid().ToString("N"));

    public InstanceTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // A general turn and an offset with no exact value in a short decimal.
    private static readonly BodyPlacement Where = new(0.9, 0.3, -0.2, 0.25, 12.5, -3.25, 7.1);

    private static DocumentSession NewSession(IGeometryBackend backend) => new(EngineHosting.CreateDefault(backend));

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task<string> Refused(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.Equal(CommandStatus.Rejected, result.Status);
        return result.Error!.Code;
    }

    private static Guid Output(CommandResult result, string name = "bodyId")
        => result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");

    private static async Task<T> Read<T>(DocumentSession session, Query query)
        where T : class
    {
        var result = await session.Query<T>(query);
        Assert.True(result.Error is null, $"{query.GetType().Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    private static AddInstanceCommand Instance(Guid source, BodyPlacement p)
        => new() { SourceId = source, Qw = p.Qw, Qx = p.Qx, Qy = p.Qy, Qz = p.Qz, Dx = p.Dx, Dy = p.Dy, Dz = p.Dz };

    private static PlaceBodyCommand Place(Guid body, BodyPlacement p)
        => new() { BodyId = body, Qw = p.Qw, Qx = p.Qx, Qy = p.Qy, Qz = p.Qz, Dx = p.Dx, Dy = p.Dy, Dz = p.Dz };

    private static Task<BodyRecord> Record(DocumentSession session, Guid id)
        => session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == id));

    private static void Near(Aabb expected, Aabb actual, string what)
    {
        double[] a = [expected.MinX, expected.MinY, expected.MinZ, expected.MaxX, expected.MaxY, expected.MaxZ];
        double[] b = [actual.MinX, actual.MinY, actual.MinZ, actual.MaxX, actual.MaxY, actual.MaxZ];
        for (var i = 0; i < a.Length; i++)
            Assert.True(Math.Abs(a[i] - b[i]) <= 1e-9, $"{what} [{i}]: {a[i].ToString("R", CultureInfo.InvariantCulture)} and {b[i].ToString("R", CultureInfo.InvariantCulture)}");
    }

    // Items 1 and 2: the instance has the kind, the geometry key and the source of its command, and its own placement. Its box, its
    // mass and its faces are the box, the mass and the faces of a second box at the same placement, so each reader of the geometry
    // sees it as a body.
    [NativeManifoldFact]
    public async Task An_Instance_Has_The_Shape_Of_Its_Source_At_Its_Own_Placement()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }));
        var added = await Applied(session, Instance(box, Where));
        var instance = Output(added);
        Assert.Equal(box, Output(added, "sourceId"));

        var record = await Record(session, instance);
        var source = await Record(session, box);
        Assert.Equal(new BodyRecord(new BodyHandle(instance), BodyRecord.InstanceKind, Geometry: source.GeometryKey, Placement: Where, Source: box), record);
        var info = await Read<BodyInfo>(session, new GetBodyInfoQuery { BodyId = instance });
        Assert.Equal((box, Where), (info.Source, info.Placement));

        var twin = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }));
        await Applied(session, Place(twin, Where));
        Near((Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = twin }), (Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = instance }), "box");
        var (mass, twinMass) = (await Read<MassProperties>(session, new GetMassPropertiesQuery { BodyId = instance }), await Read<MassProperties>(session, new GetMassPropertiesQuery { BodyId = twin }));
        Assert.True(Math.Abs(mass.Volume - twinMass.Volume) <= 1e-6, $"{mass.Volume} and {twinMass.Volume}");
        var faces = (await Read<FacesInfo>(session, new GetFacesQuery { BodyId = instance })).Faces;
        Assert.Equal(6, faces.Count);
        var twinFaces = (await Read<FacesInfo>(session, new GetFacesQuery { BodyId = twin })).Faces;
        Assert.Equal(twinFaces.Select(face => face.Area), faces.Select(face => face.Area));

        // Item 1: the owned kernel builds the solid of the instance from the solid of its source, at the placement of the instance.
        var solid = await session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), instance));
        var twinSolid = await session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), twin));
        Assert.NotNull(solid.Solid);
        Assert.Equal(twinSolid.Solid!.Polygons.Count, solid.Solid!.Polygons.Count);
        Assert.Equal(twinSolid.Solid.Polygons.SelectMany(polygon => polygon.Vertices), solid.Solid.Polygons.SelectMany(polygon => polygon.Vertices));
    }

    // Item 3: a preview measures an instance whose shape follows its source, and it checks its pairs.
    [Fact]
    public void A_Preview_Measures_An_Instance_Whose_Shape_Changes()
    {
        var source = new BodyRecord(new BodyHandle(Guid.NewGuid()), "Solid");
        var instance = new BodyRecord(new BodyHandle(Guid.NewGuid()), BodyRecord.InstanceKind, Geometry: source.GeometryKey, Placement: Where, Source: source.Handle.Id);
        var plan = Engine.Core.Preview.PreviewPlan.Of([source, instance], [source, instance with { Geometry = Guid.NewGuid() }], [], []);
        Assert.Equal([instance.Handle.Id], plan.Measured);
        Assert.Single(plan.Pairs);
    }

    // Item 3: an edit of the size of the source and a move of the source by a Translate change the shape of the instance in the same
    // step; one Undo gives the shape before, and a Redo the shape after.
    [NativeManifoldFact]
    public async Task An_Instance_Follows_Each_Change_Of_The_Shape_Of_Its_Source()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }));
        var instance = Output(await Applied(session, Instance(box, BodyPlacement.Identity with { Dx = 100 })));
        var before = await Record(session, instance);

        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 50, SizeY = 30, SizeZ = 10 });
        var resized = await Record(session, instance);
        Assert.Equal((await Record(session, box)).GeometryKey, resized.GeometryKey);
        Assert.NotEqual(before.GeometryKey, resized.GeometryKey);
        var aabb = (Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = instance });
        Assert.Equal(50, aabb.MaxX - aabb.MinX, 9);
        Assert.Equal(75, aabb.MinX, 9);

        await Applied(session, new UndoCommand());
        Assert.Equal(before, await Record(session, instance));
        await Applied(session, new RedoCommand());
        Assert.Equal(resized, await Record(session, instance));

        // A Translate consumes the source: the instance follows the live end of its chain, and keeps its own placement.
        var moved = Output(await Applied(session, new TranslateCommand { BodyId = box, Dx = 0, Dy = 0, Dz = 5 }));
        var after = await Record(session, instance);
        Assert.Equal((await Record(session, moved)).GeometryKey, after.GeometryKey);
        Assert.Equal(box, after.Source);
        var lifted = (Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = instance });
        Assert.Equal(75, lifted.MinX, 9);
        // The box is centred on its origin, so the move of 5 gives a height from 0 to 10.
        Assert.Equal(0, lifted.MinZ, 9);
        Assert.Equal(10, lifted.MaxZ, 9);
    }

    // Items 2 and 3: an instance moves by PlaceBody and goes by RemoveBody; a step that consumes it is refused, and an instance of an
    // instance has the source of that instance.
    [NativeManifoldFact]
    public async Task An_Instance_Moves_By_PlaceBody_Only_And_Names_The_First_Source()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 3, SizeZ = 1 }));
        var other = Output(await Applied(session, new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 8 }));
        var instance = Output(await Applied(session, Instance(box, BodyPlacement.Identity)));

        Assert.Equal(DiagnosticCodes.InstanceConsumed, await Refused(session, new TranslateCommand { BodyId = instance, Dx = 1, Dy = 0, Dz = 0 }));
        Assert.Equal(DiagnosticCodes.InstanceConsumed, await Refused(session, new SubtractCommand { MinuendBodyId = other, SubtrahendBodyId = instance }));
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, await Refused(session, Instance(Guid.NewGuid(), BodyPlacement.Identity)));
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Refused(session, Instance(box, new BodyPlacement(0, 0, 0, 0, 0, 0, 0))));

        await Applied(session, Place(instance, Where));
        Assert.Equal(Where, (await Record(session, instance)).Placement);

        var second = Output(await Applied(session, Instance(instance, BodyPlacement.Identity)));
        Assert.Equal(box, (await Record(session, second)).Source);

        await Applied(session, new RemoveBodyCommand { BodyId = instance });
        Assert.False(await session.Read((document, _) => document.Bodies.Any(body => body.Handle.Id == instance)));
        Assert.Equal(box, (await Record(session, second)).Source);
    }

    // Item 4: a RemoveBody of the source leaves the instance with its last shape and the fault W-INSTANCE-SOURCE-GONE; an Undo gives
    // the record before. AddInstance refuses an instance with no live source.
    [Fact]
    public async Task An_Instance_Whose_Source_Is_Gone_Keeps_Its_Last_Shape_With_A_Fault()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 3, SizeZ = 1 }));
        var instance = Output(await Applied(session, Instance(box, BodyPlacement.Identity)));
        var before = await Record(session, instance);

        await Applied(session, new RemoveBodyCommand { BodyId = box });
        var gone = await Record(session, instance);
        Assert.Equal(before.GeometryKey, gone.GeometryKey);
        Assert.Equal(DiagnosticCodes.InstanceSourceGone, gone.Fault?.Code);
        Assert.Equal(DiagnosticCodes.InstanceSourceGone, await Refused(session, Instance(instance, BodyPlacement.Identity)));

        await Applied(session, new UndoCommand());
        Assert.Equal(before, await Record(session, instance));
    }

    // Item 2: the log holds the source and the seven numbers, so an open of the file gives the same records and the same box.
    [NativeManifoldFact]
    public async Task An_Open_Gives_The_Same_Instances()
    {
        var path = Path.Combine(_folder, "instance" + DocumentFile.Extension);
        IReadOnlyList<BodyRecord> bodies;
        Aabb aabb;
        Guid instance;
        using (var backend = new ManifoldGeometryBackend())
        {
            var live = NewSession(backend);
            DocumentFile.Create(live, path);
            var box = Output(await Applied(live, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }));
            instance = Output(await Applied(live, Instance(box, Where)));
            await Applied(live, new SetBoxSizeCommand { BoxId = box, SizeX = 20, SizeY = 30, SizeZ = 10 });
            bodies = await live.Read((document, _) => document.Bodies.ToList());
            aabb = (Aabb)await Read<object>(live, new GetBoundingBoxQuery { BodyId = instance });
            live.Close();
        }

        using (var backend = new ManifoldGeometryBackend())
        {
            var opened = NewSession(backend);
            await DocumentFile.Open(opened, path);
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            Assert.Equal(aabb, (Aabb)await Read<object>(opened, new GetBoundingBoxQuery { BodyId = instance }));
            opened.Close();
        }
    }
}
