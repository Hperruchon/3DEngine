using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Fasteners;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Queries;

// ADR-0256 (row K18, TASK-0572): the check of a screw. ADR-0256 names this file in enforced-by. The scene is a top plate of
// 40 x 40 x 10 about the origin (z from -5 to 5) with a through hole on the z axis, and a bottom plate of the same size under it
// (z from -15 to -5). A screw M5 sits on the face +z of the top plate, so the axis goes down from z = 5 and the distance t along
// it is 5 - z.
public sealed class CheckScrewsTests
{
    private static DocumentSession NewSession(IGeometryBackend backend) => new(DesignHosting.CreateDefault(backend));

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key = "bodyId")
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    // The top plate with a through hole of the diameter, and a bottom plate with a hole from its face +z of the diameter and the
    // depth (no hole for a diameter of 0, a through hole for no depth). The result is the top plate and the screw.
    private static async Task<(DocumentSession Session, Guid Top, Guid Bottom, Guid Screw)> Scene(
        IGeometryBackend backend, double top, double bottom, double? depth, double length)
    {
        var session = NewSession(backend);
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 }));
        var holed = Output(await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = top }));
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 }));
        var lower = Output(await Applied(session, new TranslateCommand { BodyId = box, Dx = 0, Dy = 0, Dz = -10 }));
        if (bottom > 0)
            lower = Output(await Applied(session, new HoleCommand { BodyId = lower, FeatureId = box, Element = "+z", X = 0, Y = 0, Z = -5, Diameter = bottom, Depth = depth }));
        var screw = Output(await Applied(session, new AddScrewCommand
        {
            BodyId = holed,
            HoleFeatureId = holed,
            HoleElement = "wall",
            SeatFeatureId = plate,
            SeatElement = "+z",
            Size = "M5",
            Length = length,
            Head = ScrewRecord.SocketHead,
        }), "screwId");
        return (session, holed, lower, screw);
    }

    private static async Task<ScrewCheck> Check(DocumentSession session)
    {
        var result = await session.Query<ScrewChecksInfo>(new CheckScrewsQuery());
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return Assert.Single(result.Result!.Screws);
    }

    private static (Guid, string, double?, double, double) Row(ScrewCrossing crossing)
        => (crossing.BodyId, crossing.Class, crossing.HoleDiameter is { } d ? Math.Round(d, 9) : null, Math.Round(crossing.From, 9), Math.Round(crossing.To, 9));

    // Items 1 to 3: an M5 x 12 through a clearance hole of 5.5 into a tapped hole of 4.2, 8 deep, passes with an engagement of 2.
    [NativeManifoldFact]
    public async Task A_Screw_Through_A_Clearance_Hole_Into_A_Tapped_Hole_Passes()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, top, bottom, screw) = await Scene(backend, 5.5, 4.2, 8, 12);
        var check = await Check(session);
        Assert.Equal((screw, CheckScrewsQueryHandler.Pass, true, false, null), (check.ScrewId, check.Outcome, check.HeadSeated, check.TipBlocked, check.Fault));
        Assert.Equal([(top, ScrewTable.Clearance, 5.5, 0, 10), (bottom, ScrewTable.Tapped, 4.2, 10, 12)], check.Bodies.Select(Row));
        Assert.Equal(2, Math.Round(check.Engagement, 9));
    }

    // Item 4: an M5 x 20 reaches the bottom of the blind hole at t = 18, so the tip is blocked.
    [NativeManifoldFact]
    public async Task A_Screw_Longer_Than_The_Blind_Hole_Has_A_Blocked_Tip()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _, bottom, _) = await Scene(backend, 5.5, 4.2, 8, 20);
        var check = await Check(session);
        Assert.Equal((CheckScrewsQueryHandler.Fail, true), (check.Outcome, check.TipBlocked));
        Assert.Equal((bottom, ScrewTable.Tapped, 4.2, 10, 18), Row(check.Bodies[^1]));
        Assert.Equal(8, Math.Round(check.Engagement, 9));
    }

    // Items 2 and 3: with no hole in the bottom plate the shank cuts its material, and a hole of 5 (the nominal diameter) is
    // neither a clearance hole nor a tapped hole.
    [NativeManifoldFact]
    public async Task A_Screw_Into_Material_Or_A_Wrong_Hole_Is_An_Overlap()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _, bottom, _) = await Scene(backend, 5.5, 0, null, 16);
        var check = await Check(session);
        Assert.Equal(CheckScrewsQueryHandler.Fail, check.Outcome);
        Assert.Equal((bottom, ScrewTable.Overlap, (double?)null, 10, 16), Row(check.Bodies[^1]));
        Assert.Equal(0, check.Engagement);

        using var second = new ManifoldGeometryBackend();
        (session, _, bottom, _) = await Scene(second, 5.5, 5, null, 16);
        check = await Check(session);
        Assert.Equal((CheckScrewsQueryHandler.Fail, false), (check.Outcome, check.TipBlocked));
        Assert.Equal((bottom, ScrewTable.Overlap, 5, 10, 16), Row(check.Bodies[^1]));

        // Item 1: a screw in clearance holes only has no engagement, so nothing holds it.
        using var third = new ManifoldGeometryBackend();
        (session, _, _, _) = await Scene(third, 5.5, 5.5, null, 16);
        check = await Check(session);
        Assert.Equal((CheckScrewsQueryHandler.Fail, 0.0), (check.Outcome, check.Engagement));
        Assert.All(check.Bodies, crossing => Assert.Equal(ScrewTable.Clearance, crossing.Class));
    }

    // A plate of 5 with a through hole of the diameter on the z axis, and a screw M5 of 5 on its face +z for each head. The result is
    // the check of each screw in the order of the heads.
    private static async Task<IReadOnlyList<ScrewCheck>> Heads(IGeometryBackend backend, double diameter, bool cap, params string[] heads)
    {
        var session = NewSession(backend);
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 5 }));
        var body = Output(await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 2.5, Diameter = diameter }));
        if (cap)
        {
            var above = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
            await Applied(session, new PlaceBodyCommand { BodyId = above, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 7.5 });
        }

        foreach (var head in heads)
        {
            await Applied(session, new AddScrewCommand
            {
                BodyId = body, HoleFeatureId = body, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "+z", Size = "M5", Length = 5, Head = head,
            });
        }

        return (await session.Query<ScrewChecksInfo>(new CheckScrewsQuery())).Result!.Screws;
    }

    // Item 5: a hole of 9 at the seat is larger than the socket head of 8.5, so it does not hold the head.
    [NativeManifoldFact]
    public async Task A_Hole_As_Large_As_The_Head_Does_Not_Hold_It()
    {
        using var backend = new ManifoldGeometryBackend();
        Assert.False(Assert.Single(await Heads(backend, 9, cap: false, ScrewRecord.SocketHead)).HeadSeated);
    }

    // Items 1 and 5: a body on the axis in the span of the head blocks the head. The cap on the seat blocks a socket head, which is above
    // the seat, and not a countersunk head, which is under the seat. The hole of 4.2 is tapped, so the head alone decides the outcome.
    // The shank of the countersunk screw starts at the height of its head, 3.1.
    [NativeManifoldFact]
    public async Task A_Cap_On_The_Seat_Blocks_A_Head_Above_The_Seat_Only()
    {
        using var backend = new ManifoldGeometryBackend();
        ScrewCheck[] checks = [.. await Heads(backend, 4.2, cap: true, ScrewRecord.SocketHead), .. await Heads(backend, 4.2, cap: true, ScrewRecord.Countersunk)];
        Assert.Equal([(CheckScrewsQueryHandler.Fail, false), (CheckScrewsQueryHandler.Pass, true)], checks.Select(check => (check.Outcome, check.HeadSeated)));
        Assert.Equal(3.1, Assert.Single(checks[1].Bodies).From, 9);
    }

    // Item 3: the classes of the table for M5 (d = 5, P = 0.8): clearance from 5.3, tapped from 3.8 to 4.6.
    [Fact]
    public void The_Class_Of_A_Hole_Follows_The_Table()
    {
        var m5 = ScrewTable.SizeOf("M5")!;
        Assert.Equal(
            [ScrewTable.Overlap, ScrewTable.Tapped, ScrewTable.Tapped, ScrewTable.Overlap, ScrewTable.Clearance],
            new[] { 3.7, 3.8, 4.6, 5.29, 5.3 }.Select(hole => ScrewTable.ClassOf(m5, hole)));
    }

    // ADR-0256: a screw that is not in the Document is refused.
    [Fact]
    public async Task A_Screw_That_Is_Not_In_The_Document_Is_Refused()
    {
        var session = NewSession(new InProcessMeshBackend());
        var result = await session.Query<ScrewChecksInfo>(new CheckScrewsQuery { ScrewId = Guid.NewGuid() });
        Assert.Equal(DiagnosticCodes.ScrewNotFound, result.Error?.Code);
    }
}
