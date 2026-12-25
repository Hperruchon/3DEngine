using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Commands;

// ADR-0263 (phase K21, TASK-0579): a linear, a grid and a radial pattern of a body. ADR-0263 names this file in enforced-by. Each
// copy is an instance of the source (item 1), with the identifier and the placement of PatternSteps (items 2 and 3), so the
// follow of ADR-0262 item 3 holds for each copy.
public sealed class PatternTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-pattern-" + Guid.NewGuid().ToString("N"));

    public PatternTests() => Directory.CreateDirectory(_folder);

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

    private static Guid Output(CommandResult result) => result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : throw new InvalidOperationException("No output bodyId.");

    private static IReadOnlyList<Guid> Copies(CommandResult result)
        => result.Outputs.TryGet<IReadOnlyList<Guid>>("bodyIds", out var ids) && ids is not null ? ids : throw new InvalidOperationException("No output bodyIds.");

    private static async Task<T> Read<T>(DocumentSession session, Query query)
        where T : class
    {
        var result = await session.Query<T>(query);
        Assert.True(result.Error is null, $"{query.GetType().Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    private static Task<BodyRecord> Record(DocumentSession session, Guid id)
        => session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == id));

    private static AddPatternCommand Linear(Guid source, long count, double dx, double dy, double dz)
        => new() { SourceId = source, Kind = AddPatternCommand.Linear, Count = count, Dx = dx, Dy = dy, Dz = dz };

    // Items 1 to 3: a linear pattern of 4 places gives 3 instances of the source, each 50 further along x, in one step that one Undo
    // removes. An edit of the size of the source changes each copy.
    [NativeManifoldFact]
    public async Task A_Linear_Pattern_Gives_Instances_At_Each_Step_That_Follow_The_Source()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }));
        var result = await Applied(session, Linear(box, 4, 50, 0, 0));
        var copies = Copies(result);
        Assert.Equal(3, copies.Count);
        Assert.Equal(copies, copies.Select((_, k) => PatternSteps.Handle(result.CommandId, k + 1)));

        for (var k = 0; k < copies.Count; k++)
        {
            var record = await Record(session, copies[k]);
            Assert.Equal(BodyRecord.InstanceKind, record.Kind);
            Assert.Equal(box, record.Source);
            Assert.Equal(BodyPlacement.Identity with { Dx = 50 * (k + 1) }, record.Placement);
            var aabb = (Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = copies[k] });
            Assert.Equal((50 * (k + 1)) - 20, aabb.MinX, 9);
            Assert.Equal(6, (await Read<FacesInfo>(session, new GetFacesQuery { BodyId = copies[k] })).Faces.Count);
        }

        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 20, SizeY = 30, SizeZ = 10 });
        var last = (Aabb)await Read<object>(session, new GetBoundingBoxQuery { BodyId = copies[2] });
        Assert.Equal(20, last.MaxX - last.MinX, 9);

        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        Assert.Single(await session.Read((document, _) => document.Bodies.ToList()));
    }

    // Item 3: a grid pattern of 3 by 2 places gives 5 copies, i first; each copy of a pattern of a placed body keeps the turn of
    // that body; the owned kernel and the record give the same placement.
    [Fact]
    public async Task A_Grid_Pattern_Gives_Each_Place_But_The_Source_With_The_First_Direction_First()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 3, SizeZ = 1 }));
        var turned = new BodyPlacement(0.9, 0.3, -0.2, 0.25, 1, 2, 3);
        await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = turned.Qw, Qx = turned.Qx, Qy = turned.Qy, Qz = turned.Qz, Dx = 1, Dy = 2, Dz = 3 });
        var copies = Copies(await Applied(session, new AddPatternCommand
        {
            SourceId = box, Kind = AddPatternCommand.Grid, Count = 3, Dx = 10, Dy = 0, Dz = 0, Count2 = 2, Ex = 0, Ey = 20, Ez = 0,
        }));

        (double, double)[] expected = [(11, 2), (21, 2), (1, 22), (11, 22), (21, 22)];
        Assert.Equal(expected.Length, copies.Count);
        for (var k = 0; k < copies.Count; k++)
        {
            var record = await Record(session, copies[k]);
            Assert.Equal(turned with { Dx = expected[k].Item1, Dy = expected[k].Item2 }, record.Placement);
            var graph = await session.Read((document, _) => FeatureGraph.Of(SectionView.Live(document)).Placement(copies[k]));
            Assert.Equal(record.Placement, graph);
        }
    }

    // Item 3: copy k of a radial pattern is the source turned k times about the centre: each point of a copy is the point of the
    // copy before it, turned. The source has a turn of its own, so a product in the wrong order moves the points.
    [Fact]
    public async Task A_Radial_Pattern_Turns_Each_Copy_About_The_Centre()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 3, SizeZ = 1 }));
        var placed = new BodyPlacement(0.9, 0.3, -0.2, 0.25, 30, 5, 2);
        await Applied(session, new PlaceBodyCommand { BodyId = box, Qw = placed.Qw, Qx = placed.Qx, Qy = placed.Qy, Qz = placed.Qz, Dx = placed.Dx, Dy = placed.Dy, Dz = placed.Dz });

        // A quarter turn about z: cos 45° and sin 45° of the half angle, which the client computes.
        var half = Math.Sqrt(0.5);
        var copies = Copies(await Applied(session, new AddPatternCommand
        {
            SourceId = box, Kind = AddPatternCommand.Radial, Count = 4, Qw = half, Qx = 0, Qy = 0, Qz = half, Cx = 10, Cy = 0, Cz = 0,
        }));
        Assert.Equal(3, copies.Count);

        var quarter = new BodyPlacement(half, 0, 0, half, 0, 0, 0);
        (double X, double Y, double Z) Turn((double X, double Y, double Z) p)
        {
            var (x, y, z) = Placements.Apply(quarter, p.X - 10, p.Y, p.Z);
            return (x + 10, y, z);
        }

        (double, double, double)[] corners = [(2, 1.5, 0.5), (-2, 1.5, -0.5), (2, -1.5, -0.5)];
        var before = placed;
        foreach (var copy in copies)
        {
            var record = await Record(session, copy);
            var now = Placements.Of(record);
            foreach (var corner in corners)
            {
                var expected = Turn(Placements.Apply(before, corner.Item1, corner.Item2, corner.Item3));
                var actual = Placements.Apply(now, corner.Item1, corner.Item2, corner.Item3);
                Assert.Equal(expected.X, actual.X, 9);
                Assert.Equal(expected.Y, actual.Y, 9);
                Assert.Equal(expected.Z, actual.Z, 9);
            }

            before = now;
        }
    }

    // Item 2: the refusals: no live source, a kind that is not known, a count that gives no copy or too many copies, a missing
    // value, a quaternion with no turn, and a grid of more than the most copies. The most copies are taken, and a pattern of an
    // instance names the first source.
    [Fact]
    public async Task A_Pattern_With_No_Copy_Or_A_Missing_Value_Is_Refused()
    {
        var session = NewSession(new InProcessMeshBackend());
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 3, SizeZ = 1 }));
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, await Refused(session, Linear(Guid.NewGuid(), 2, 1, 0, 0)));
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Refused(session, Linear(box, 1, 1, 0, 0)));
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Refused(session, Linear(box, PatternSteps.MostCopies + 2, 1, 0, 0)));
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Refused(session, Linear(box, 2, double.NaN, 0, 0)));
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Refused(session, Linear(box, 2, 1, 0, 0) with { Kind = "spiral" }));
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Refused(session, Linear(box, 2, 1, 0, 0) with { Kind = AddPatternCommand.Grid }));
        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Refused(session, new AddPatternCommand
        {
            SourceId = box, Kind = AddPatternCommand.Radial, Count = 3, Qw = 0, Qx = 0, Qy = 0, Qz = 0, Cx = 0, Cy = 0, Cz = 0,
        }));

        Assert.Equal(DiagnosticCodes.GeomInvalidParam, await Refused(session, new AddPatternCommand
        {
            SourceId = box, Kind = AddPatternCommand.Grid, Count = 40, Dx = 1, Dy = 0, Dz = 0, Count2 = 30, Ex = 0, Ey = 1, Ez = 0,
        }));

        var copies = Copies(await Applied(session, Linear(box, PatternSteps.MostCopies + 1, 1, 0, 0)));
        Assert.Equal(PatternSteps.MostCopies, copies.Count);
        Assert.Equal(box, (await Record(session, copies[^1])).Source);

        // A pattern of an instance gives instances of its source, around the place of the instance.
        var again = Copies(await Applied(session, Linear(copies[0], 2, 0, 5, 0)));
        var record = await Record(session, Assert.Single(again));
        Assert.Equal(box, record.Source);
        Assert.Equal(BodyPlacement.Identity with { Dx = 1, Dy = 5 }, record.Placement);
    }

    // Items 2 and 3: the log holds the numbers of one step, so an open of the file gives the same records.
    [Fact]
    public async Task An_Open_Gives_The_Same_Copies()
    {
        var path = Path.Combine(_folder, "pattern" + DocumentFile.Extension);
        IReadOnlyList<BodyRecord> bodies;
        var live = NewSession(new InProcessMeshBackend());
        DocumentFile.Create(live, path);
        var box = Output(await Applied(live, new CreateBoxCommand { SizeX = 4, SizeY = 3, SizeZ = 1 }));
        await Applied(live, Linear(box, 3, 1.0 / 3, 0.1, 0));
        await Applied(live, new AddPatternCommand { SourceId = box, Kind = AddPatternCommand.Radial, Count = 3, Qw = 0.8, Qx = 0, Qy = 0.6, Qz = 0, Cx = 1, Cy = 2, Cz = 3 });
        bodies = await live.Read((document, _) => document.Bodies.ToList());
        live.Close();

        var opened = NewSession(new InProcessMeshBackend());
        await DocumentFile.Open(opened, path);
        Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
        opened.Close();
    }
}
