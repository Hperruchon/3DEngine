using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;

namespace Design.Tests.Commands;

// ADR-0265 (phase P20b, TASK-0581): MakeIndependent gives an instance a shape of its own. ADR-0265 names this file in enforced-by.
// The new body keeps the shape that the source had at the step (item 1), and the owned kernel builds that shape from the steps in
// effect before the step (item 2), so a later edit of the source changes the source and its instances only.
public sealed class MakeIndependentTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-independent-" + Guid.NewGuid().ToString("N"));

    public MakeIndependentTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static DocumentSession NewSession(IGeometryBackend backend) => new(DesignHosting.CreateDefault(backend));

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

    private static Guid Output(CommandResult result, string key = "bodyId") => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static AddInstanceCommand Instance(Guid source, double dx) => new() { SourceId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = dx, Dy = 0, Dz = 0 };

    // The box of the backend and the box of the solid of the owned kernel, each as (min x, max x, max z), rounded.
    private static async Task<((double, double, double) Backend, (double, double, double) Kernel)> Extent(DocumentSession session, Guid body)
    {
        var aabb = (Aabb)(await session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result!;
        var solid = await session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid);
        Assert.NotNull(solid);
        var points = solid.Polygons.SelectMany(polygon => polygon.Vertices).Select(vertex => vertex.ToDoubles()).ToList();
        return ((Math.Round(aabb.MinX, 9), Math.Round(aabb.MaxX, 9), Math.Round(aabb.MaxZ, 9)),
            (Math.Round(points.Min(p => p.X), 9), Math.Round(points.Max(p => p.X), 9), Math.Round(points.Max(p => p.Z), 9)));
    }

    // Items 1 and 2: the new body keeps the size of the box at the step, at the placement of the instance; a later SetBoxSize
    // changes the source and the other instance only. The new body is no instance, so a Translate takes it. Undo gives the
    // instance back, and it follows the source again.
    [NativeManifoldFact]
    public async Task The_New_Body_Keeps_The_Shape_Of_The_Source_At_The_Step()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }));
        var kept = Output(await Applied(session, Instance(box, 100)));
        var other = Output(await Applied(session, Instance(box, 200)));
        var body = Output(await Applied(session, new MakeIndependentCommand { BodyId = kept }));
        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 20, SizeY = 30, SizeZ = 10 });

        var record = await session.Read((document, _) => document.Bodies.Single(b => b.Handle.Id == body));
        Assert.Null(record.Source);
        Assert.Equal(BodyPlacement.Identity with { Dx = 100 }, record.Placement);
        Assert.Equal(((80.0, 120.0, 5.0), (80.0, 120.0, 5.0)), await Extent(session, body));
        Assert.Equal(((190.0, 210.0, 5.0), (190.0, 210.0, 5.0)), await Extent(session, other));

        var moved = Output(await Applied(session, new TranslateCommand { BodyId = body, Dx = 0, Dy = 0, Dz = 5 }));
        Assert.Equal(((80.0, 120.0, 10.0), (80.0, 120.0, 10.0)), await Extent(session, moved));

        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        var instance = await session.Read((document, _) => document.Bodies.Single(b => b.Handle.Id == kept));
        Assert.Equal(box, instance.Source);
        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 20, SizeY = 30, SizeZ = 10 });
        Assert.Equal(((90.0, 110.0, 5.0), (90.0, 110.0, 5.0)), await Extent(session, kept));
    }

    // Item 2: the distance of an extrude and a Translate of it after the step do not change the new body, and the new body of a copy of a pattern
    // keeps the place of the copy. An open of the file gives the same records and the same solid.
    [NativeManifoldFact]
    public async Task A_Later_Distance_Does_Not_Change_The_New_Body_And_An_Open_Gives_The_Same_Body()
    {
        var path = Path.Combine(_folder, "independent" + DocumentFile.Extension);
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        DocumentFile.Create(session, path);
        var sketch = Output(await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(0, 0), (10, 0), (10, 10), (0, 10)];
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = Output(await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }), "pointId");
        for (var i = 0; i < points.Length; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] });
        var extrude = Output(await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 10 }));
        await Applied(session, new SetExtrudeDistanceCommand { ExtrudeId = extrude, Distance = 12 });
        var pattern = await Applied(session, new AddPatternCommand { SourceId = extrude, Kind = AddPatternCommand.Linear, Count = 3, Dx = 20, Dy = 0, Dz = 0 });
        Assert.True(pattern.Outputs.TryGet<IReadOnlyList<Guid>>("bodyIds", out var copies) && copies is not null);
        var body = Output(await Applied(session, new MakeIndependentCommand { BodyId = copies[1] }));
        await Applied(session, new SetExtrudeDistanceCommand { ExtrudeId = extrude, Distance = 30 });
        await Applied(session, new TranslateCommand { BodyId = extrude, Dx = 0, Dy = 0, Dz = 100 });

        Assert.Equal(((40.0, 50.0, 12.0), (40.0, 50.0, 12.0)), await Extent(session, body));
        Assert.Equal(((20.0, 30.0, 130.0), (20.0, 30.0, 130.0)), await Extent(session, copies[0]));
        var bodies = await session.Read((document, _) => document.Bodies.ToList());
        var solid = await session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid);
        session.Close();

        using var second = new ManifoldGeometryBackend();
        var opened = NewSession(second);
        await DocumentFile.Open(opened, path);
        Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
        var again = await opened.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid);
        Assert.Equal(solid!.Polygons.SelectMany(p => p.Vertices), again!.Polygons.SelectMany(p => p.Vertices));
        opened.Close();
    }

    // R-0103 (TASK-0634, ADR-0286): a move of a point of the sketch of the source after the step changes the source and not the
    // new body, in the backend and in the owned kernel, also after an open of the file and after an Undo and a Redo of the move.
    [NativeManifoldFact]
    public async Task A_Later_Move_Of_A_Sketch_Point_Does_Not_Change_The_New_Body()
    {
        var path = Path.Combine(_folder, "moved" + DocumentFile.Extension);
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        DocumentFile.Create(session, path);
        var sketch = Output(await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(0, 0), (10, 0), (10, 10), (0, 10)];
        var points = new Guid[corners.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = Output(await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = corners[i].X, Y = corners[i].Y }), "pointId");
        for (var i = 0; i < points.Length; i++)
            await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] });
        var extrude = Output(await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 10 }));
        var instance = Output(await Applied(session, Instance(extrude, 100)));
        var body = Output(await Applied(session, new MakeIndependentCommand { BodyId = instance }));
        await Applied(session, new MoveSketchPointCommand { SketchId = sketch, PointId = points[1], X = 20, Y = 0 });
        await Applied(session, new MoveSketchPointCommand { SketchId = sketch, PointId = points[2], X = 20, Y = 10 });

        Assert.Equal(((100.0, 110.0, 10.0), (100.0, 110.0, 10.0)), await Extent(session, body));
        Assert.Equal(((0.0, 20.0, 10.0), (0.0, 20.0, 10.0)), await Extent(session, extrude));
        await Applied(session, new UndoCommand());
        await Applied(session, new RedoCommand());
        Assert.Equal(((100.0, 110.0, 10.0), (100.0, 110.0, 10.0)), await Extent(session, body));
        var solid = await session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid);
        session.Close();

        using var second = new ManifoldGeometryBackend();
        var opened = NewSession(second);
        await DocumentFile.Open(opened, path);
        Assert.Equal(((100.0, 110.0, 10.0), (100.0, 110.0, 10.0)), await Extent(opened, body));
        var again = await opened.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid);
        Assert.Equal(solid!.Polygons.SelectMany(p => p.Vertices), again!.Polygons.SelectMany(p => p.Vertices));
        opened.Close();
    }

    // R-0300 (P0.512): a copy of a copy has the shape of the first source after the copy between them leaves or gets a shape of its own.
    [NativeManifoldTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Copy_Of_A_Copy_Keeps_Its_Exact_Solid(bool leaves)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 3, SizeZ = 1 }));
        var between = Output(await Applied(session, Instance(box, 10)));
        await Applied(session, Instance(between, 20));
        await Applied(session, new AddPatternCommand { SourceId = between, Kind = AddPatternCommand.Linear, Count = 2, Dx = 0, Dy = 10, Dz = 0 });
        await Applied(session, leaves ? new RemoveBodyCommand { BodyId = between } : new MakeIndependentCommand { BodyId = between });
        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 6, SizeY = 3, SizeZ = 1 });

        var bodies = await session.Read((document, _) => document.Bodies.Where(body => body.Source is not null)
            .Select(body => (body.Source, body.Fault, KernelProjection.OfRecord(SectionView.Live(document), body))).ToList());
        Assert.Equal(2, bodies.Count);
        Assert.All(bodies, body => Assert.Equal((box, null, 18.0, null), (body.Source, body.Fault, body.Item3.Solid?.Volume().ToDouble(), body.Item3.Reason)));
    }

    // E281 (P0.512): a hole on the first source gives it a new body, and a copy of its copy is still possible. It has the hole too.
    [NativeManifoldFact]
    public async Task A_Copy_Of_A_Copy_Is_Possible_After_A_Hole_On_The_Source()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 3, SizeZ = 1 }));
        var between = Output(await Applied(session, Instance(box, 10)));
        await Applied(session, new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 0, Y = 0, Z = 0.5, Diameter = 1 });
        await Applied(session, Instance(between, 20));
        await Applied(session, new AddPatternCommand { SourceId = between, Kind = AddPatternCommand.Linear, Count = 2, Dx = 0, Dy = 10, Dz = 0 });

        var volumes = await session.Read((document, _) => document.Bodies
            .Select(body => KernelProjection.OfRecord(SectionView.Live(document), body).Solid?.Volume().ToDouble()).ToList());
        Assert.Equal(4, volumes.Count);
        Assert.All(volumes, volume => Assert.InRange(volume ?? 0, 11, 11.5));
    }

    // Item 1: the refusals: no live body, a body that is not an instance, and an instance whose source is gone.
    [Fact]
    public async Task A_Body_That_Is_Not_A_Live_Instance_With_A_Source_Is_Refused()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 3, SizeZ = 1 }));
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, await Refused(session, new MakeIndependentCommand { BodyId = Guid.NewGuid() }));
        Assert.Equal(DiagnosticCodes.InstanceExpected, await Refused(session, new MakeIndependentCommand { BodyId = box }));
        var instance = Output(await Applied(session, Instance(box, 10)));
        await Applied(session, new RemoveBodyCommand { BodyId = box });
        Assert.Equal(DiagnosticCodes.InstanceSourceGone, await Refused(session, new MakeIndependentCommand { BodyId = instance }));
    }

    // R-0108 (TASK-1653): a body of two parts, one of which is an independent copy, follows a new size of its other part. The part of the copy
    // keeps its shape when the source changes. The triangles have the volume of the exact solid, and the volume is calculated by hand: a box
    // of 40 x 30 x 10, then of 50 x 30 x 10, and the copy of 20 x 10 x 10 whose centre is on the end of the first box.
    [NativeManifoldTheory]
    [InlineData("union", false, false, 13000, 15500)]
    [InlineData("union", false, true, 13000, 15500)]
    [InlineData("union", true, false, 13000, 15500)]
    [InlineData("union", true, true, 13000, 15500)]
    [InlineData("cut", false, false, 11000, 13500)]
    [InlineData("cut", false, true, 11000, 13500)]
    [InlineData("cut", true, false, 1000, 500)]
    [InlineData("cut", true, true, 1000, 500)]
    [InlineData("common", false, false, 1000, 1500)]
    [InlineData("common", false, true, 1000, 1500)]
    [InlineData("common", true, false, 1000, 1500)]
    [InlineData("common", true, true, 1000, 1500)]
    public async Task A_Body_With_An_Independent_Copy_Follows_Its_Other_Part(string kind, bool copyFirst, bool mirrored, double made, double sized)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var part = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }));
        var tool = Output(await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 10 }));
        var moved = mirrored ? Output(await Applied(session, new TranslateCommand { BodyId = tool, Dx = -20, Dy = 0, Dz = 0 })) : tool;
        var linked = Output(await Applied(session, mirrored ? new MirrorBodyCommand { BodyId = moved, Mode = "new", Plane = "yz" } : Instance(tool, 20)));
        var copy = Output(await Applied(session, new MakeIndependentCommand { BodyId = linked }));
        var (a, b) = copyFirst ? (copy, part) : (part, copy);
        var body = Output(await Applied(session, kind switch
        {
            "union" => new UnionCommand { FirstBodyId = a, SecondBodyId = b },
            "cut" => new SubtractCommand { MinuendBodyId = a, SubtrahendBodyId = b },
            _ => new IntersectCommand { FirstBodyId = a, SecondBodyId = b },
        }));
        await Same(session, body, made);

        // The box from -25 to 25 leaves 5 mm of the copy outside.
        await Applied(session, new SetBoxSizeCommand { BoxId = part, SizeX = 50, SizeY = 30, SizeZ = 10 });
        await Same(session, body, sized);

        await Applied(session, new SetBoxSizeCommand { BoxId = tool, SizeX = 2, SizeY = 2, SizeZ = 2 });
        await Same(session, body, sized);
    }

    // The body has no fault, and its triangles and its exact solid have the volume.
    private static async Task Same(DocumentSession session, Guid body, double volume)
    {
        Assert.Null(await session.Read((document, _) => document.Bodies.Single(b => b.Handle.Id == body).Fault));
        var solid = await session.Read((document, _) => KernelProjection.Of(SectionView.Live(document), body).Solid);
        Assert.Equal(volume, solid!.Volume().ToDouble());
        var mesh = (Tessellation)(await session.Query<object>(new GetTessellationQuery { BodyId = body })).Result!;
        Assert.Equal(volume, ManifoldTessellationTests.SignedVolume(mesh), 6);
    }
}
