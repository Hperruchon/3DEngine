using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Assembly;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// ADR-0245 (phase P12, TASK-0558): SetBoxSize and SetCylinderSize. The new size of a live box, an undo and a redo, the
// refusals, the size in effect in GetFeatures, a replay of the log, a cylinder that a Union consumed, a datum on a face of a
// box, and the acceptance of row P12: the collar of the knob of the lamp gets a new diameter, the knob rebuilds, and the
// check of the assembly reads the new knob.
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

    private static DocumentSession NewSession(IGeometryBackend backend) => new(EngineHosting.CreateDefault(backend));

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

    // The acceptance of row P12: a new diameter of the collar of the knob rebuilds the knob, with no STL and no manual history,
    // and the check of the assembly reads the new knob. A collar of 50 mm reaches the plate of the bracket; a collar of 12 mm,
    // the size of the case, gives the old answer again.
    [Trait(OneSystem.Trait, OneSystem.Linux)]
    [NativeManifoldFact]
    public async Task A_New_Diameter_Of_The_Collar_Rebuilds_The_Knob_And_The_Check_Reads_It()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var bodies = await LampSupportCase.Build(session);
        var (knob, bracket) = (bodies[LampSupportCase.Knob], bodies[LampSupportCase.Bracket]);
        var collar = (await Features(session)).Single(feature => feature.Kind == "CreateCylinder"
            && feature.Values is { } values && values["radius"] == 6 && values["height"] == 5).FeatureId;
        var first = await Pair(session, knob, bracket);
        Assert.NotEqual(PairClass.Overlapping, first.Class);
        var box = await Box(session, knob);

        await Applied(session, new SetCylinderSizeCommand { CylinderId = collar, Radius = 25, Height = 5 });

        var wide = await Box(session, knob);
        Assert.Equal(-45, wide.MinZ, 6);
        Assert.Equal(5, wide.MaxZ, 6);
        var overlap = await Pair(session, knob, bracket);
        Assert.Equal((PairClass.Overlapping, true), (overlap.Class, overlap.Fault));

        await Applied(session, new SetCylinderSizeCommand { CylinderId = collar, Radius = 6, Height = 5 });

        Assert.Equal(box, await Box(session, knob));
        Assert.Equal(first.Class, (await Pair(session, knob, bracket)).Class);
    }

    private static async Task<PairCheck> Pair(DocumentSession session, Guid a, Guid b)
    {
        var result = await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = $"{a},{b}" });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return Assert.Single(result.Result!.Pairs);
    }
}
