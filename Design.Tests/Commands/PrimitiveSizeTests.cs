using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Commands;

// ADR-0245 (phase P12, TASK-0558): SetBoxSize and SetCylinderSize. The new size of a live box, an undo and a redo, the
// refusals, the size in effect in GetFeatures, a replay of the log, a cylinder that a Union consumed, and a datum on a face of
// a box.
public sealed class PrimitiveSizeTests
{
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string name)
        => result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");

    private static DocumentSession NewSession(IGeometryBackend backend) => new(DesignHosting.CreateDefault(backend));

    private static async Task<Aabb> Box(DocumentSession session, Guid body)
    {
        var result = await session.Query<object>(new GetBoundingBoxQuery { BodyId = body });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return (Aabb)result.Result!;
    }

    private static async Task<IReadOnlyList<FeatureInfo>> Features(DocumentSession session)
        => (await session.Query<FeaturesInfo>(new GetFeaturesQuery())).Result!.Features;

    private static (double X, double Y, double Z) Size(Aabb box) => (box.MaxX - box.MinX, box.MaxY - box.MinY, box.MaxZ - box.MinZ);

    [Fact]
    public async Task A_New_Size_Rebuilds_A_Live_Box_And_An_Undo_Gives_The_Old_Box()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 30 }), "bodyId");

        var set = await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 12, SizeY = 22, SizeZ = 32 });

        Assert.Equal(box, Output(set, "boxId"));
        Assert.Equal((12.0, 22.0, 32.0), Size(await Box(session, box)));
        var row = (await Features(session)).Single(feature => feature.FeatureId == box);
        Assert.Equal(new Dictionary<string, double> { ["sizeX"] = 12, ["sizeY"] = 22, ["sizeZ"] = 32 }, row.Values);

        await Applied(session, new UndoCommand());
        Assert.Equal((10.0, 20.0, 30.0), Size(await Box(session, box)));
        Assert.Equal(10, (await Features(session)).Single(feature => feature.FeatureId == box).Values!["sizeX"]);

        await Applied(session, new RedoCommand());
        Assert.Equal((12.0, 22.0, 32.0), Size(await Box(session, box)));
    }

    // A new size keeps the place of the box, and the size of the create comes back when a command gives it again.
    [Fact]
    public async Task A_Placed_Box_Keeps_Its_Place_And_Takes_Its_First_Size_Again()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 }), "bodyId");
        await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 10, Dy = 0, Dz = 0 });

        foreach (var size in new[] { 4.0, 2.0 })
        {
            await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = size, SizeY = 2, SizeZ = 2 });
            var now = await Box(session, box);
            Assert.Equal((10 - (size / 2), 10 + (size / 2)), (now.MinX, now.MaxX));
        }
    }

    // The in-process backend makes no cylinder, so each test with a cylinder uses the native backend.
    [NativeManifoldFact]
    public async Task The_Last_Size_In_Effect_Wins_And_A_Cylinder_Gives_Its_Radius_And_Height()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), "bodyId");
        var cylinder = Output(await Applied(session, new CreateCylinderCommand { Radius = 3, Height = 8 }), "bodyId");

        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 4, SizeY = 4, SizeZ = 4 });
        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 6, SizeY = 7, SizeZ = 8 });
        await Applied(session, new SetCylinderSizeCommand { CylinderId = cylinder, Radius = 5, Height = 9 });

        Assert.Equal((6.0, 7.0, 8.0), Size(await Box(session, box)));
        var size = Size(await Box(session, cylinder));
        Assert.Equal(10, size.X, 9);
        Assert.Equal(9, size.Z, 9);
        var rows = await Features(session);
        Assert.Equal(new Dictionary<string, double> { ["radius"] = 5, ["height"] = 9 }, rows.Single(feature => feature.FeatureId == cylinder).Values);
        Assert.All(rows.Where(feature => feature.FeatureId != box && feature.FeatureId != cylinder), feature => Assert.Null(feature.Values));
    }

    // The check of a pair reads the size in effect of a cylinder and of a box, and not the size of the create. The cylinder is
    // about the origin with the radius 1, then 2. The box goes to x = 4, and its size on x is 2, then 3. So the gap is 0.5, and
    // it is 1.5 with the old cylinder and 1 with the old box.
    [NativeManifoldFact]
    public async Task The_Check_Of_A_Pair_Reads_The_New_Size()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var cylinder = Output(await Applied(session, new CreateCylinderCommand { Radius = 1, Height = 2 }), "bodyId");
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 }), "bodyId");
        await Applied(session, new TranslateCommand { BodyId = box, Dx = 4, Dy = 0, Dz = 0 });
        await Applied(session, new SetCylinderSizeCommand { CylinderId = cylinder, Radius = 2, Height = 2 });
        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 3, SizeY = 2, SizeZ = 2 });

        var pair = await OnePair(session);
        Assert.Equal((PairClass.Apart, 0.5), (pair.Class, Math.Round(pair.Gap, 9)));

        // With the radius 3 the cylinder goes into the box, and that is a fault.
        await Applied(session, new SetCylinderSizeCommand { CylinderId = cylinder, Radius = 3, Height = 2 });
        pair = await OnePair(session);
        Assert.Equal((PairClass.Overlapping, true), (pair.Class, pair.Fault));
    }

    private static async Task<PairCheck> OnePair(DocumentSession session)
    {
        var result = await session.Query<InterferenceInfo>(new CheckInterferenceQuery());
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return Assert.Single(result.Result!.Pairs);
    }

    [NativeManifoldFact]
    public async Task Each_Refusal_Gives_Its_Code()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), "bodyId");
        var cylinder = Output(await Applied(session, new CreateCylinderCommand { Radius = 3, Height = 8 }), "bodyId");

        async Task<string?> Code(Command command) => (await session.Apply(command)).Error?.Code;

        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Code(new SetBoxSizeCommand { BoxId = box, SizeX = 0, SizeY = 1, SizeZ = 1 }));
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Code(new SetBoxSizeCommand { BoxId = box, SizeX = 1, SizeY = double.NaN, SizeZ = 1 }));
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Code(new SetCylinderSizeCommand { CylinderId = cylinder, Radius = -1, Height = 1 }));
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Code(new SetCylinderSizeCommand { CylinderId = cylinder, Radius = 1, Height = double.PositiveInfinity }));
        Assert.Equal(DiagnosticCodes.FeatureSizeNotFound, await Code(new SetBoxSizeCommand { BoxId = Guid.NewGuid(), SizeX = 1, SizeY = 1, SizeZ = 1 }));
        Assert.Equal(DiagnosticCodes.FeatureSizeNotFound, await Code(new SetBoxSizeCommand { BoxId = cylinder, SizeX = 1, SizeY = 1, SizeZ = 1 }));
        Assert.Equal(DiagnosticCodes.FeatureSizeNotFound, await Code(new SetCylinderSizeCommand { CylinderId = box, Radius = 1, Height = 1 }));

        var set = new SetBoxSizeCommand { CommandId = Guid.NewGuid(), BoxId = box, SizeX = 2, SizeY = 2, SizeZ = 2 };
        await Applied(session, set);
        // The bus answers a command sent again from its cache of 1024 results (ExtrudeDistanceTests), so the cache forgets it first.
        for (var i = 0; i < 1024; i++)
            await session.Apply(new RedoCommand());
        Assert.Equal(DiagnosticCodes.FeatureSizeIdInUse, await Code(set with { SizeX = 3 }));

        // An undone box is not in effect.
        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        Assert.Equal(DiagnosticCodes.FeatureSizeNotFound, await Code(new SetBoxSizeCommand { BoxId = box, SizeX = 1, SizeY = 1, SizeZ = 1 }));
    }

    [Fact]
    public async Task A_Saved_File_Opens_With_The_Size_In_Effect()
    {
        var folder = Directory.CreateTempSubdirectory("p12-").FullName;
        try
        {
            var path = Path.Combine(folder, "box" + DocumentFile.Extension);
            var session = NewSession(new InProcessMeshBackend());
            DocumentFile.Create(session, path);
            var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), "bodyId");
            await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 3, SizeY = 4, SizeZ = 5 });
            session.Close();

            var opened = NewSession(new InProcessMeshBackend());
            await DocumentFile.Open(opened, path);
            Assert.Equal((3.0, 4.0, 5.0), Size(await Box(opened, box)));
            opened.Close();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    // A datum on the top of a box reads the size in effect, so a sketch on it follows the new height.
    [Fact]
    public async Task A_Datum_On_A_Face_Follows_The_New_Size()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), "bodyId");
        var datum = Output(await Applied(session, new CreateDatumCommand { FeatureId = box, Element = "+z" }), "datumId");

        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 10, SizeY = 10, SizeZ = 16 });

        var frame = await session.Read((document, _) => document.Datums.Single(item => item.Id == datum).Frame);
        Assert.Equal(new DatumPoint(0, 0, 8), frame.Origin);
    }

    // ADR-0245 item 3: a cylinder that a Union consumed rebuilds, and the live body at the end of its chain takes the new solid.
    [NativeManifoldFact]
    public async Task A_Consumed_Cylinder_Rebuilds_The_Body_At_The_End_Of_Its_Chain()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), "bodyId");
        var cylinder = Output(await Applied(session, new CreateCylinderCommand { Radius = 2, Height = 10 }), "bodyId");
        var moved = Output(await Applied(session, new TranslateCommand { BodyId = cylinder, Dx = 0, Dy = 0, Dz = 8 }), "bodyId");
        var union = Output(await Applied(session, new UnionCommand { FirstBodyId = box, SecondBodyId = moved }), "bodyId");
        Assert.Equal(13, (await Box(session, union)).MaxZ, 9);

        var set = await Applied(session, new SetCylinderSizeCommand { CylinderId = cylinder, Radius = 2, Height = 20 });

        Assert.Empty(set.Diagnostics);
        Assert.Equal(18, (await Box(session, union)).MaxZ, 9);
        Assert.Null(await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == union).Fault));
    }

    // ADR-0313 (row B2.16): a cone and a sphere take a new size as a cylinder does. The judge is a new body of that size.
    [NativeManifoldFact]
    public async Task A_Cone_And_A_Sphere_Take_A_New_Size_And_The_Later_Steps_Follow()
    {
        using var backend = new ManifoldGeometryBackend();
        (Command Old, Command New, Func<Guid, double, Command> Set, string Values)[] cases =
        [
            (new CreateConeCommand { Radius = 2, Height = 10 }, new CreateConeCommand { Radius = 7, Height = 20 }, (id, radius) => new SetConeSizeCommand { ConeId = id, Radius = radius, Height = 20 }, "height=20 radius=7"),
            (new CreateSphereCommand { Radius = 2 }, new CreateSphereCommand { Radius = 7 }, (id, radius) => new SetSphereSizeCommand { SphereId = id, Radius = radius }, "radius=7"),
        ];
        foreach (var (old, wanted, set, values) in cases)
        {
            var session = NewSession(backend);
            var round = Output(await Applied(session, old), "bodyId");
            var moved = Output(await Applied(session, new TranslateCommand { BodyId = round, Dx = 0, Dy = 0, Dz = 8 }), "bodyId");
            var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }), "bodyId");
            var union = Output(await Applied(session, new UnionCommand { FirstBodyId = moved, SecondBodyId = box }), "bodyId");
            var before = await Box(session, union);
            var judge = await Box(session, Output(await Applied(session, wanted), "bodyId"));

            Assert.Empty((await Applied(session, set(round, 7))).Diagnostics);
            var after = await Box(session, union);
            Assert.Equal((judge.MinX, judge.MaxX, judge.MinY, judge.MaxY), (after.MinX, after.MaxX, after.MinY, after.MaxY));
            Assert.Equal(judge.MaxZ + 8, after.MaxZ, 9);
            var row = (await Features(session)).Single(feature => feature.FeatureId == round);
            Assert.Equal(values, string.Join(' ', row.Values!.OrderBy(value => value.Key, StringComparer.Ordinal).Select(value => $"{value.Key}={value.Value}")));

            await Applied(session, new UndoCommand());
            Assert.Equal(before, await Box(session, union));
            await Applied(session, new RedoCommand());
            Assert.Equal(after, await Box(session, union));

            foreach (var radius in new[] { 0, -1, double.NaN })
                Assert.Equal(DiagnosticCodes.GeomInvalidParam, (await session.Apply(set(round, radius))).Error?.Code);
            Assert.Equal(DiagnosticCodes.FeatureSizeNotFound, (await session.Apply(set(box, 7))).Error?.Code);
        }
    }

    // ADR-0245 item 5: a rebuild that fails keeps the last solid, gives the body a fault and never refuses the command.
    [Fact]
    public async Task A_Rebuild_That_Fails_Gives_A_Fault_And_Not_A_Refusal()
    {
        var backend = new NoBoxAfterCreate(new InProcessMeshBackend());
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), "bodyId");

        // The backend then has no IMeshOps, so the rebuild cannot make the box again.
        backend.Off = true;
        var set = await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 3, SizeY = 3, SizeZ = 3 });

        Assert.Contains(set.Diagnostics, diagnostic => diagnostic.Code == DiagnosticCodes.FeatureSizeRebuildFailed);
        Assert.Equal(DiagnosticCodes.FeatureSizeRebuildFailed, await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == box).Fault?.Code));
        Assert.Equal((10.0, 10.0, 10.0), Size(await Box(session, box)));

        // A later edit whose rebuild succeeds clears the fault.
        backend.Off = false;
        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 4, SizeY = 4, SizeZ = 4 });
        Assert.Null(await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == box).Fault));
        Assert.Equal((4.0, 4.0, 4.0), Size(await Box(session, box)));
    }

    // A backend that loses IMeshOps when Off is true.
    private sealed class NoBoxAfterCreate(InProcessMeshBackend inner) : IGeometryBackend
    {
        // A release goes to the backend inside.
        public void Release(BodyHandle handle) => inner.Release(handle);

        public bool Off { get; set; }

        public BackendCapabilities Capabilities => inner.Capabilities;

        public BackendIdentity Identity => inner.Identity;

        public T? TryGet<T>() where T : class => Off && typeof(T) == typeof(IMeshOps) ? null : inner.TryGet<T>();
    }
}
