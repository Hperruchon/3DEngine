using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Features;

// The regeneration (ADR-0055, TASK-0174). ADR-0055 names this file in enforced-by. An edit calls the backend only for the
// steps downstream of it, with the ends in the order of the log, and an operand that fails gives its fault to the end.
// ChainRebuildTests, RebuildTests, ExtrudeDistanceTests and DatumTests hold the solid that each edit gives.
public sealed class RegenerationTests
{
    // A rectangle of 10 by 6 with its first corner at the origin, counter-clockwise.
    private static readonly (double X, double Y)[] Rectangle = [(0, 0), (10, 0), (10, 6), (0, 6)];

    private sealed record Sketch(Guid Id, Guid[] Points);

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string name)
        => result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");

    private static async Task<Sketch> NewSketch(DocumentSession session, Guid datum, (double X, double Y)[] corners)
    {
        var sketch = Output(await Applied(session, new CreateSketchCommand { DatumId = datum }), "sketchId");
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = Output(await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }), "pointId");
        for (var i = 0; i < points.Length; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] });
        return new Sketch(sketch, points);
    }

    // Item 1: a cut whose operand cannot be built again gives the fault to its end, for the first operand and for the second. A
    // cut that lost the fault of an operand kept its old solid and looked correct.
    [NativeManifoldFact]
    public async Task A_Cut_Whose_Operand_Fails_Has_The_Fault()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var a = await NewSketch(session, Datums.XY.Id, Rectangle);
        async Task<Guid> Extrude() => Output(await Applied(session, new ExtrudeCommand { SketchId = a.Id, Distance = 5 }), "bodyId");
        async Task<Guid> Box(double size) => Output(await Applied(session, new CreateBoxCommand { SizeX = size, SizeY = size, SizeZ = 2 }), "bodyId");
        var first = Output(await Applied(session, new SubtractCommand { MinuendBodyId = await Extrude(), SubtrahendBodyId = await Box(4) }), "bodyId");
        var second = Output(await Applied(session, new SubtractCommand { MinuendBodyId = await Box(40), SubtrahendBodyId = await Extrude() }), "bodyId");

        // The corner crosses the opposite side, so the two extrudes have no profile.
        await Applied(session, new MoveSketchPointCommand { SketchId = a.Id, PointId = a.Points[2], X = -5, Y = 3 });

        var faults = await session.Read((document, _) => document.Bodies.ToDictionary(body => body.Handle.Id, body => body.Fault?.Code));
        Assert.Equal((DiagnosticCodes.SketchRebuildFailed, DiagnosticCodes.SketchRebuildFailed), (faults[first], faults[second]));
    }

    // Item 1: an edit of one operand of a cut builds the other operand again with its distance in effect (ADR-0049 item 3), and
    // not with the distance of its Extrude. The top of the cut is the distance of the plate.
    [NativeManifoldFact]
    public async Task An_Edit_Of_One_Operand_Keeps_The_Distance_In_Effect_Of_The_Other()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var (a, b) = (await NewSketch(session, Datums.XY.Id, Rectangle), await NewSketch(session, Datums.XY.Id, [(2, 2), (4, 2), (4, 4), (2, 4)]));
        var plate = Output(await Applied(session, new ExtrudeCommand { SketchId = a.Id, Distance = 5 }), "bodyId");
        var pin = Output(await Applied(session, new ExtrudeCommand { SketchId = b.Id, Distance = 1 }), "bodyId");
        var cut = Output(await Applied(session, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = pin }), "bodyId");
        await Applied(session, new SetExtrudeDistanceCommand { ExtrudeId = plate, Distance = 8 });
        Task<double> Top() => session.ReadGeometry((document, geometry)
            => geometry.TryGet<IGeometryQuery>()!.GetBoundingBox(new BodyHandle(document.Bodies.Single(body => body.Handle.Id == cut).GeometryKey)).MaxZ);

        await Applied(session, new MoveSketchPointCommand { SketchId = b.Id, PointId = b.Points[2], X = 5, Y = 5 });
        Assert.Equal(8, await Top());
        await Applied(session, new SetExtrudeDistanceCommand { ExtrudeId = pin, Distance = 2 });
        Assert.Equal(8, await Top());
    }

    // Items 2 and 4: an edit calls the backend only for the steps downstream of it, each other body keeps its key, the
    // ends change in the log order of the command that creates each one, and an edit that changes no input calls
    // nothing.
    [NativeManifoldFact]
    public async Task An_Edit_Calls_The_Backend_Only_For_The_Steps_Downstream_Of_It_In_The_Order_Of_The_Log()
    {
        using var inner = new ManifoldGeometryBackend();
        var backend = new CountingBackend(inner);
        var kit = DesignHosting.CreateDefault(backend);
        var session = new DocumentSession(kit);
        var a = await NewSketch(session, Datums.XY.Id, Rectangle);
        var b = await NewSketch(session, Datums.XY.Id, [(20, 0), (26, 0), (26, 4), (20, 4)]);
        var first = Output(await Applied(session, new ExtrudeCommand { SketchId = a.Id, Distance = 5 }), "bodyId");
        var second = Output(await Applied(session, new ExtrudeCommand { SketchId = a.Id, Distance = 3 }), "bodyId");
        var up = Output(await Applied(session, new TranslateCommand { BodyId = second, Dx = 0, Dy = 0, Dz = 10 }), "bodyId");
        var moved = Output(await Applied(session, new TranslateCommand { BodyId = first, Dx = 0, Dy = 0, Dz = 20 }), "bodyId");
        var live = Output(await Applied(session, new ExtrudeCommand { SketchId = a.Id, Distance = 2 }), "bodyId");
        var other = Output(await Applied(session, new ExtrudeCommand { SketchId = b.Id, Distance = 4 }), "bodyId");
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 60, SizeY = 60, SizeZ = 2 }), "bodyId");
        var lifted = Output(await Applied(session, new TranslateCommand { BodyId = plate, Dx = 0, Dy = 0, Dz = 1 }), "bodyId");
        var cut = Output(await Applied(session, new SubtractCommand { MinuendBodyId = other, SubtrahendBodyId = lifted }), "bodyId");

        IReadOnlyList<Guid> Changed(CommandResult edit) => [.. kit.Events.Snapshot()
            .Where(e => e.Kind == "body.changed" && e.CauseCommandId == edit.CommandId)
            .Select(e => (Guid)((IReadOnlyDictionary<string, object?>)e.Payload!)["bodyId"]!)];
        Task<Guid> Key(Guid body) => session.Read((document, _) => document.Bodies.Single(record => record.Handle.Id == body).GeometryKey);
        var cutKey = await Key(cut);

        // An edit of the sketch a: the three ends in the log order of the command that creates each one, which is not the
        // order of their extrudes and does not put the live extrude first. The extrude of b and the cut keep their solids.
        backend.Counts.Clear();
        var edit = await Applied(session, new MoveSketchPointCommand { SketchId = a.Id, PointId = a.Points[2], X = 12, Y = 7 });
        Assert.Equal([up, moved, live], Changed(edit));
        Assert.Equal(new Dictionary<string, int> { ["Extrude"] = 3, ["Translate"] = 2 }, backend.Counts);
        Assert.Equal(cutKey, await Key(cut));
        var keys = new[] { await Key(up), await Key(moved), await Key(live) };
        Assert.Equal(new[] { up, moved, live }.Select(body => GeometryKeys.Derive(edit.CommandId, body)), keys);

        // A new distance of the extrude of b: the extrude and the cut. The moved plate keeps its solid, and nothing of the
        // sketch a runs.
        backend.Counts.Clear();
        var distance = await Applied(session, new SetExtrudeDistanceCommand { ExtrudeId = other, Distance = 6 });
        Assert.Equal([cut], Changed(distance));
        Assert.Equal(new Dictionary<string, int> { ["Extrude"] = 1, ["Subtract"] = 1 }, backend.Counts);

        // A move of the point to its place changes no input: no call and no change.
        backend.Counts.Clear();
        var same = await Applied(session, new MoveSketchPointCommand { SketchId = a.Id, PointId = a.Points[2], X = 12, Y = 7 });
        Assert.Empty(Changed(same));
        Assert.Empty(backend.Counts);
    }

    // Items 3 and 4: an end with a fault is evaluated again at the next edit that targets it, also when its inputs do not
    // change, so the end of a failure of the backend that does not come again loses its fault.
    [NativeManifoldFact]
    public async Task An_End_With_A_Fault_Is_Evaluated_Again_With_The_Same_Inputs()
    {
        using var inner = new ManifoldGeometryBackend();
        var backend = new CountingBackend(inner);
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var a = await NewSketch(session, Datums.XY.Id, Rectangle);
        var body = Output(await Applied(session, new ExtrudeCommand { SketchId = a.Id, Distance = 5 }), "bodyId");
        Task<BodyRecord> Record() => session.Read((document, _) => document.Bodies.Single(record => record.Handle.Id == body));

        var first = (await Record()).GeometryKey;
        backend.FailExtrude = true;
        await Applied(session, new SetExtrudeDistanceCommand { ExtrudeId = body, Distance = 6 });
        var failed = await Record();
        Assert.Equal((DiagnosticCodes.FeatureRebuildFailed, first), (failed.Fault?.Code, failed.GeometryKey));

        backend.FailExtrude = false;
        backend.Counts.Clear();
        var repair = await Applied(session, new SetExtrudeDistanceCommand { ExtrudeId = body, Distance = 6 });
        var mended = await Record();
        Assert.Equal((GeometryKeys.Derive(repair.CommandId, body), (BodyFault?)null), (mended.Geometry, mended.Fault));
        Assert.Equal(new Dictionary<string, int> { ["Extrude"] = 1 }, backend.Counts);
    }

    // The backend of Manifold, with a count of each call of an operation that makes a solid, and an extrude that throws
    // while FailExtrude is true.
    private sealed class CountingBackend(ManifoldGeometryBackend inner) : IGeometryBackend, IExtrudeOps, ITransformOps, IBooleanOps
    {
        // A release goes to the backend inside.
        public void Release(BodyHandle handle) => inner.Release(handle);

        public Dictionary<string, int> Counts { get; } = [];

        public bool FailExtrude { get; set; }

        public BackendCapabilities Capabilities => inner.Capabilities;

        public BackendIdentity Identity => inner.Identity;

        public T? TryGet<T>() where T : class
            => typeof(T) == typeof(IExtrudeOps) || typeof(T) == typeof(ITransformOps) || typeof(T) == typeof(IBooleanOps) ? this as T : inner.TryGet<T>();

        public void Extrude(BodyHandle handle, ExtrudeParameters parameters)
        {
            Count("Extrude");
            if (FailExtrude)
                throw new InvalidOperationException("The test fails this extrude.");
            inner.TryGet<IExtrudeOps>()!.Extrude(handle, parameters);
        }

        public void Translate(BodyHandle result, BodyHandle source, double dx, double dy, double dz)
        {
            Count("Translate");
            inner.TryGet<ITransformOps>()!.Translate(result, source, dx, dy, dz);
        }

        public void Rotate(BodyHandle result, BodyHandle source, Rotation rotation)
        {
            Count("Rotate");
            inner.TryGet<ITransformOps>()!.Rotate(result, source, rotation);
        }

        public void Subtract(BodyHandle result, BodyHandle minuend, BodyHandle subtrahend)
        {
            Count("Subtract");
            inner.TryGet<IBooleanOps>()!.Subtract(result, minuend, subtrahend);
        }

        public void Union(BodyHandle result, BodyHandle first, BodyHandle second)
        {
            Count("Union");
            inner.TryGet<IBooleanOps>()!.Union(result, first, second);
        }

        public void Intersect(BodyHandle result, BodyHandle first, BodyHandle second)
        {
            Count("Intersect");
            inner.TryGet<IBooleanOps>()!.Intersect(result, first, second);
        }

        private void Count(string operation) => Counts[operation] = Counts.GetValueOrDefault(operation) + 1;
    }
}
