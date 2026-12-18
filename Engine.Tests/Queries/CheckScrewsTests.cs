using Engine.Contracts;
using Engine.Contracts.Fasteners;
using Engine.Contracts.Geometry;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Fasteners;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Queries;

// ADR-0256 (row K18, TASK-0572): the check of a screw. ADR-0256 names this file in enforced-by. The scene is a top plate of
// 40 x 40 x 10 about the origin (z from -5 to 5) with a through hole on the z axis, and a bottom plate of the same size under it
// (z from -15 to -5). A screw M5 sits on the face +z of the top plate, so the axis goes down from z = 5 and the distance t along
// it is 5 - z.
public sealed class CheckScrewsTests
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

    // The top plate with a through hole of the diameter, and a bottom plate with a hole from its face +z of the diameter and the
    // depth (no hole for a diameter of 0, a through hole for no depth). The result is the top plate and the screw.
    private static async Task<(DocumentSession Session, Guid Top, Guid Bottom, Guid Screw)> Scene(
        IGeometryBackend backend, double top, double bottom, double? depth, double length, string head = ScrewRecord.SocketHead)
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
            Head = head,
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

    // Item 5: a hole at the seat as large as the head does not hold the head, and a body on the axis above the seat blocks the head.
    [NativeManifoldFact]
    public async Task The_Head_Needs_A_Smaller_Hole_And_Room_Above_The_Seat()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _, _, _) = await Scene(backend, 9, 4.2, 8, 12);
        var check = await Check(session);
        Assert.Equal((CheckScrewsQueryHandler.Fail, false), (check.Outcome, check.HeadSeated));

        using var second = new ManifoldGeometryBackend();
        (session, _, _, _) = await Scene(second, 5.5, 4.2, 8, 12);
        var cap = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        await Applied(session, new TranslateCommand { BodyId = cap, Dx = 0, Dy = 0, Dz = 10 });
        check = await Check(session);
        Assert.Equal((CheckScrewsQueryHandler.Fail, false), (check.Outcome, check.HeadSeated));

        // A countersunk head is under the seat, in the hole of the top plate, so the cap above the seat does not block it.
        using var third = new ManifoldGeometryBackend();
        (session, _, _, _) = await Scene(third, 5.5, 4.2, 8, 15, ScrewRecord.Countersunk);
        await Applied(session, new TranslateCommand { BodyId = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 })), Dx = 0, Dy = 0, Dz = 10 });
        check = await Check(session);
        Assert.Equal((CheckScrewsQueryHandler.Pass, true), (check.Outcome, check.HeadSeated));
        Assert.Equal(5, Math.Round(check.Engagement, 9));
        Assert.Equal((ScrewTable.Clearance, 3.1, 10), (check.Bodies[0].Class, Math.Round(check.Bodies[0].From, 9), Math.Round(check.Bodies[0].To, 9)));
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
