using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Contracts.Fasteners;
using Engine.Contracts.Geometry;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Hosting;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Queries;

// ADR-0264 (row K20, TASK-0580): the access of a tool to a screw. ADR-0264 names this file in enforced-by. The scene is a plate of
// 40 x 40 x 10 about the origin (z from -5 to 5) with a through hole on the z axis and a screw M5 on its face +z. A socket head is
// 5 high, so the tool starts at z = 10 and goes up; a countersunk head is under the seat, so the tool starts at z = 5.
public sealed class CheckToolAccessTests
{
    private static DocumentSession NewSession(IGeometryBackend backend) => new(EngineHosting.CreateDefault(backend));

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key = "bodyId")
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<(DocumentSession Session, Guid Plate, Guid Screw)> Scene(IGeometryBackend backend, string head = ScrewRecord.SocketHead)
    {
        var session = NewSession(backend);
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 }));
        var holed = Output(await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 5.5 }));
        var screw = Output(await Applied(session, new AddScrewCommand
        {
            BodyId = holed, HoleFeatureId = holed, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "+z", Size = "M5", Length = 8, Head = head,
        }), "screwId");
        return (session, holed, screw);
    }

    // A box of the size, with its centre at the point.
    private static async Task<Guid> Box(DocumentSession session, double size, double x, double y, double z)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = size, SizeY = size, SizeZ = size }));
        return Output(await Applied(session, new TranslateCommand { BodyId = box, Dx = x, Dy = y, Dz = z }));
    }

    private static async Task<ToolAccessInfo> Access(DocumentSession session, Guid screw, double diameter, double length, string? pose = null)
    {
        var result = await session.Query<ToolAccessInfo>(new CheckToolAccessQuery { ScrewId = screw, Diameter = diameter, Length = length, Pose = pose });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    // Items 1 and 2: with nothing above the head, a key of 4 by 100 passes. A box of 10 at z = 30 blocks it at 15 from the top of
    // the head, and a shorter tool does not reach the box.
    [NativeManifoldFact]
    public async Task A_Body_On_The_Axis_Above_The_Head_Blocks_The_Tool()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _, screw) = await Scene(backend);
        Assert.Equal((CheckScrewsQueryHandler.Pass, 0), ((await Access(session, screw, 4, 100)).Outcome, (await Access(session, screw, 4, 100)).Obstacles.Count));

        var cap = await Box(session, 10, 0, 0, 30);
        var access = await Access(session, screw, 4, 100);
        Assert.Equal(CheckScrewsQueryHandler.Fail, access.Outcome);
        var obstacle = Assert.Single(access.Obstacles);
        Assert.Equal((cap, 15), (obstacle.BodyId, Math.Round(obstacle.Distance, 6)));
        Assert.Equal(CheckScrewsQueryHandler.Pass, (await Access(session, screw, 4, 14)).Outcome);
    }

    // Item 2: a box beside the axis blocks a wide tool and not a narrow one; a box that touches the cylinder does not block it.
    // The face of the box at x = 3 is in a tool of 8, touches a tool of 6 and is out of a tool of 4; the axis does not cross the box.
    [NativeManifoldFact]
    public async Task A_Body_Beside_The_Axis_Blocks_Only_A_Tool_That_Reaches_It()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _, screw) = await Scene(backend);
        var side = await Box(session, 10, 8, 0, 30);
        Assert.Equal(CheckScrewsQueryHandler.Pass, (await Access(session, screw, 4, 100)).Outcome);
        Assert.Equal(CheckScrewsQueryHandler.Pass, (await Access(session, screw, 6, 100)).Outcome);
        var wide = await Access(session, screw, 8, 100);
        Assert.Equal((side, 15), (Assert.Single(wide.Obstacles).BodyId, Math.Round(wide.Obstacles[0].Distance, 6)));

        // A box whose corner only comes near the axis: the corner at (2.5, 2.5) is 3.54 from the axis.
        var corner = await Box(session, 10, -7.5, -7.5, 30);
        Assert.Empty((await Access(session, screw, 6, 100)).Obstacles);
        Assert.Equal(new[] { side, corner }.Order(), (await Access(session, screw, 8, 100)).Obstacles.Select(o => o.BodyId).Order());
        Assert.Contains(corner, (await Access(session, screw, 7.2, 100)).Obstacles.Select(o => o.BodyId));
        Assert.DoesNotContain(corner, (await Access(session, screw, 7, 100)).Obstacles.Select(o => o.BodyId));
    }

    // Item 1: a countersunk head is under the seat, so the tool starts at the seat; the plate under the seat does not block it.
    [NativeManifoldFact]
    public async Task The_Tool_Of_A_Countersunk_Head_Starts_At_The_Seat()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _, screw) = await Scene(backend, ScrewRecord.Countersunk);
        Assert.Equal(CheckScrewsQueryHandler.Pass, (await Access(session, screw, 4, 100)).Outcome);
        var cap = await Box(session, 10, 0, 0, 12);
        Assert.Equal((cap, 2), (Assert.Single((await Access(session, screw, 4, 100)).Obstacles).BodyId, Math.Round((await Access(session, screw, 4, 100)).Obstacles[0].Distance, 6)));
    }

    // Item 3: a pose is the state to check. The parent of each slider is a box of 10 about the origin, under the head. A cap on a
    // slider over the head blocks the tool at the place of the Document, and a pose that slides the cap 20 along x frees it. A pose
    // that slides the plate of the screw moves the axis with the plate, so the cap that stays no longer blocks it. The Document
    // does not change, and a query with two poses is refused.
    [NativeManifoldFact]
    public async Task A_Pose_Moves_The_Bodies_And_The_Axis_Of_The_Screw()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, plate, screw) = await Scene(backend);
        var cap = await Box(session, 10, 0, 0, 30);
        var floor = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var slider = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = floor, ParentFeatureId = floor, ParentElement = "-x", ChildBodyId = cap, AsPlaced = true,
        }), "jointId");
        var version = await session.Read((document, _) => document.Version);
        Assert.Equal(CheckScrewsQueryHandler.Fail, (await Access(session, screw, 4, 100, "")).Outcome);
        Assert.Equal(CheckScrewsQueryHandler.Fail, (await Access(session, screw, 4, 100, $"{slider}:0")).Outcome);
        Assert.Equal(CheckScrewsQueryHandler.Pass, (await Access(session, screw, 4, 100, $"{slider}:20")).Outcome);
        Assert.Equal(version, await session.Read((document, _) => document.Version));

        using var second = new ManifoldGeometryBackend();
        (session, plate, screw) = await Scene(second);
        cap = await Box(session, 10, 0, 0, 30);
        floor = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var carriage = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Slider, ParentBodyId = floor, ParentFeatureId = floor, ParentElement = "-x", ChildBodyId = plate, AsPlaced = true,
        }), "jointId");
        Assert.Equal(cap, Assert.Single((await Access(session, screw, 4, 100, $"{carriage}:0")).Obstacles).BodyId);
        Assert.Equal(CheckScrewsQueryHandler.Pass, (await Access(session, screw, 4, 100, $"{carriage}:20")).Outcome);
        Assert.Equal(DiagnosticCodes.CheckPoseInvalid, (await session.Query<ToolAccessInfo>(new CheckToolAccessQuery { ScrewId = screw, Diameter = 4, Length = 100, Pose = $"{carriage}:0|{carriage}:1" })).Error?.Code);
    }

    // Item 1: the refusals, and a screw with no place now.
    [NativeManifoldFact]
    public async Task A_Wrong_Screw_Or_Size_Is_Refused_And_A_Screw_With_No_Place_Is_Undecided()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, plate, screw) = await Scene(backend);
        Assert.Equal(DiagnosticCodes.ScrewNotFound, (await session.Query<ToolAccessInfo>(new CheckToolAccessQuery { ScrewId = Guid.NewGuid(), Diameter = 4, Length = 10 })).Error?.Code);
        foreach (var (diameter, length) in new[] { (0.0, 10.0), (4, -1), (double.NaN, 10), (4, double.PositiveInfinity) })
            Assert.Equal(DiagnosticCodes.GeomInvalidParam, (await session.Query<ToolAccessInfo>(new CheckToolAccessQuery { ScrewId = screw, Diameter = diameter, Length = length })).Error?.Code);

        await Applied(session, new RemoveBodyCommand { BodyId = plate });
        var access = await Access(session, screw, 4, 10);
        Assert.Equal(CheckScrewsQueryHandler.Undecided, access.Outcome);
        Assert.NotNull(access.Fault);
    }
}
