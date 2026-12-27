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
    private const string ShortThread = "The thread holds on";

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

    // Items 1 to 3: an M5 x 25 through a clearance hole of 5.5 into a tapped hole of 4.2, 10 long, passes with an engagement of 10, two diameters.
    [NativeManifoldFact]
    public async Task A_Screw_Through_A_Clearance_Hole_Into_A_Tapped_Hole_Passes()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, top, bottom, screw) = await Scene(backend, 5.5, 4.2, null, 25);
        var check = await Check(session);
        Assert.Equal((screw, CheckScrewsQueryHandler.Pass, true, false, null), (check.ScrewId, check.Outcome, check.HeadSeated, check.TipBlocked, check.Fault));
        Assert.Equal([(top, ScrewTable.Clearance, 5.5, 0, 10), (bottom, ScrewTable.Tapped, 4.2, 10, 20)], check.Bodies.Select(Row));
        Assert.Equal(10, Math.Round(check.Engagement, 9));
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
        Assert.Equal((bottom, ScrewTable.Overlap, (double?)null, 10, 16.35), Row(check.Bodies[^1]));
        Assert.Equal(0, check.Engagement);

        using var second = new ManifoldGeometryBackend();
        (session, _, bottom, _) = await Scene(second, 5.5, 5, null, 16);
        check = await Check(session);
        Assert.Equal((CheckScrewsQueryHandler.Fail, false), (check.Outcome, check.TipBlocked));
        Assert.Equal((bottom, ScrewTable.Overlap, 5, 10, 16.35), Row(check.Bodies[^1]));

        // Item 1: a screw in clearance holes only has no engagement, so nothing holds it.
        using var third = new ManifoldGeometryBackend();
        (session, _, _, _) = await Scene(third, 5.5, 5.5, null, 16);
        check = await Check(session);
        Assert.Equal((CheckScrewsQueryHandler.Fail, 0.0), (check.Outcome, check.Engagement));
        Assert.All(check.Bodies, crossing => Assert.Equal(ScrewTable.Clearance, crossing.Class));
    }

    private static Task<IReadOnlyList<ScrewCheck>> Heads(IGeometryBackend backend, double diameter, bool cap, params string[] heads)
        => Heads(backend, diameter, cap, 0, "M5", heads);

    // A plate of 5 with a through hole of the diameter on the z axis, and a screw of 5 on its face +z for each head. A countersink above 0 is the radius
    // on the face +z of a cone of 90 degrees that is cut around the hole. The result is the check of each screw in the order of the heads.
    private static Task<IReadOnlyList<ScrewCheck>> Heads(IGeometryBackend backend, double diameter, bool cap, double countersink, string size, params string[] heads)
        => Heads(backend, diameter, cap, countersink, 0, _ => Task.CompletedTask, size, heads);

    // The same with the axis of the countersink beside the axis of the hole, and with one more step before the screws.
    private static async Task<IReadOnlyList<ScrewCheck>> Heads(
        IGeometryBackend backend, double diameter, bool cap, double countersink, double beside, Func<DocumentSession, Task> more, string size, params string[] heads)
    {
        var session = NewSession(backend);
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 5 }));
        var body = Output(await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 2.5, Diameter = diameter }));
        var hole = body;
        if (countersink > 0)
        {
            var cone = Output(await Applied(session, new CreateConeCommand { Radius = countersink, Height = countersink }));
            await Applied(session, new PlaceBodyCommand { BodyId = cone, Qw = 0, Qx = 1, Qy = 0, Qz = 0, Dx = beside, Dy = 0, Dz = 2.5 - (countersink / 2) });
            body = Output(await Applied(session, new SubtractCommand { MinuendBodyId = body, SubtrahendBodyId = cone }));
        }

        if (cap)
        {
            var above = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
            await Applied(session, new PlaceBodyCommand { BodyId = above, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 7.5 });
        }

        await more(session);
        foreach (var head in heads)
        {
            await Applied(session, new AddScrewCommand
            {
                BodyId = body, HoleFeatureId = hole, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "+z", Size = size, Length = 5, Head = head,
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
    // The shank of the countersunk screw starts at the height of its head, 3.1. R-0111: its head has a countersink here.
    [NativeManifoldFact]
    public async Task A_Cap_On_The_Seat_Blocks_A_Head_Above_The_Seat_Only()
    {
        using var backend = new ManifoldGeometryBackend();
        ScrewCheck[] checks = [.. await Heads(backend, 4.2, cap: true, ScrewRecord.SocketHead), .. await Heads(backend, 4.2, cap: true, 5.6, "M5", ScrewRecord.Countersunk)];
        Assert.Equal([(CheckScrewsQueryHandler.Fail, false), (CheckScrewsQueryHandler.Undecided, true)], checks.Select(check => (check.Outcome, check.HeadSeated)));
        Assert.Equal(3.5, Assert.Single(checks[1].Bodies).From, 9);
    }

    // R-0111 (P0.512): the cone of a countersunk head, M5 with 11.2 on the seat, 5 below it and 3.1 high, against a countersink of the radius.
    // No countersink stops the head, as the fault 4-C of docs/design/objects.md for M4. A cone of 5.3 stops it. A cone that lacks 0.02 is in the size of the
    // flat pieces of a round wall, and in a cone of 6.1 the head goes 0.5 lower, so nobody knows the word.
    [NativeManifoldTheory]
    [InlineData("M5", 4.2, 0, CheckScrewsQueryHandler.Fail)]
    [InlineData("M4", 4.5, 0, CheckScrewsQueryHandler.Fail)]
    [InlineData("M5", 4.2, 5.3, CheckScrewsQueryHandler.Fail)]
    [InlineData("M5", 4.2, 5.58, CheckScrewsQueryHandler.Undecided, "The head touches")]
    [InlineData("M5", 4.2, 5.6, CheckScrewsQueryHandler.Undecided, ShortThread)]
    [InlineData("M5", 4.2, 5.8, CheckScrewsQueryHandler.Undecided, ShortThread)]
    [InlineData("M5", 4.2, 6.1, CheckScrewsQueryHandler.Undecided, "The countersink is wider")]
    public async Task A_Countersunk_Head_Needs_Its_Countersink(string size, double hole, double countersink, string word, string? reason = null)
    {
        using var backend = new ManifoldGeometryBackend();
        var check = Assert.Single(await Heads(backend, hole, cap: false, countersink, size, ScrewRecord.Countersunk));
        Assert.Equal((word, word != CheckScrewsQueryHandler.Fail, reason is null), (check.Outcome, check.HeadSeated, check.Fault is null));
        Assert.StartsWith(reason ?? "", check.Fault ?? "", StringComparison.Ordinal);
    }

    // R-0111: a cone of 5.8 lets the head go 0.2 lower. A block 0.1 below the tip then stops the screw before its head holds.
    [NativeManifoldTheory]
    [InlineData(5.6, ShortThread)]
    [InlineData(5.8, "The countersink is wider")]
    public async Task A_Head_That_Goes_Lower_Needs_Room_Below_Its_Tip(double countersink, string reason)
    {
        using var backend = new ManifoldGeometryBackend();
        var check = Assert.Single(await Heads(backend, 4.2, cap: false, countersink, 0, Below, "M5", ScrewRecord.Countersunk));
        Assert.Equal(CheckScrewsQueryHandler.Undecided, check.Outcome);
        Assert.StartsWith(reason, check.Fault, StringComparison.Ordinal);

        static async Task Below(DocumentSession session)
        {
            var block = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 2 }));
            await Applied(session, new PlaceBodyCommand { BodyId = block, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = -3.6 });
        }
    }

    // R-0111: a countersink of 7 that is 1.35 beside the axis touches the head on one side only. A large round bar enters the cone by 0.06, and its flat
    // pieces do not. A hole of 5.5 starts on one side of the head only, so its wall does not hold the head.
    // No thread holds the screw in that hole, so its word is fail, and its reason names the head.
    [NativeManifoldTheory]
    [InlineData(4.2, 7, 1.35, false)]
    [InlineData(5.5, 7, 1.35, false)]
    [InlineData(5.5, 6.5, 0.85, false)]
    [InlineData(4.2, 5.6, 0, true)]
    public async Task A_Head_With_A_Face_Beside_Its_Axis_Has_No_Word(double hole, double countersink, double beside, bool bar)
    {
        using var backend = new ManifoldGeometryBackend();
        var check = Assert.Single(await Heads(backend, hole, cap: false, countersink, beside, Bar, "M5", ScrewRecord.Countersunk));
        Assert.Equal((hole > 5 ? CheckScrewsQueryHandler.Fail : CheckScrewsQueryHandler.Undecided, true), (check.Outcome, check.Fault is not null));

        async Task Bar(DocumentSession session)
        {
            if (!bar)
                return;
            // The middle of a flat piece of the bar, one of 64, is the nearest to the axis: 50 + 5.541 along the direction of 180 / 64 degrees.
            var round = Output(await Applied(session, new CreateCylinderCommand { Radius = 50, Height = 20 }));
            await Applied(session, new PlaceBodyCommand
            {
                BodyId = round, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 55.541 * 0.9987954562051724, Dy = 55.541 * 0.049067674327418015, Dz = 0,
            });
        }
    }

    // The room of the cone against many points of a triangle. No point has less room, and the points come near to the least one.
    [Fact]
    public void The_Room_Of_A_Cone_Is_The_Least_Of_All_Points()
    {
        var random = new Random(512);
        double Next(double size) => size * ((2 * random.NextDouble()) - 1);
        var cone = new AxisCylinder((0, 0, 0), (0, 0, 1), 0, 3, 5);
        for (var i = 0; i < 300; i++)
        {
            var (a, b, c) = ((X: Next(6), Y: Next(6), Z: Next(4)), (X: Next(6), Y: Next(6), Z: Next(4)), (X: Next(6), Y: Next(6), Z: Next(4)));
            var (u, v) = ((X: b.X - a.X, Y: b.Y - a.Y, Z: b.Z - a.Z), (X: c.X - a.X, Y: c.Y - a.Y, Z: c.Z - a.Z));
            var normal = ((u.Y * v.Z) - (u.Z * v.Y), (u.Z * v.X) - (u.X * v.Z), (u.X * v.Y) - (u.Y * v.X));
            var least = double.PositiveInfinity;
            const int Steps = 120;
            for (var j = 0; j <= Steps; j++)
            {
                for (var k = 0; j + k <= Steps; k++)
                {
                    var (s, t) = ((double)j / Steps, (double)k / Steps);
                    var (x, y, z) = (a.X + (s * u.X) + (t * v.X), a.Y + (s * u.Y) + (t * v.Y), a.Z + (s * u.Z) + (t * v.Z));
                    if (z is >= 0 and <= 3)
                        least = Math.Min(least, Math.Sqrt((x * x) + (y * y)) - (5 - (z * 2.5 / 3)));
                }
            }

            var room = cone.ConeRoom([a, b, c], normal, 2.5);
            if (least < double.PositiveInfinity)
                Assert.InRange(least - room!.Value, -1e-9, 0.2);
            else
                Assert.True(room is null or > -5);
        }
    }

    // Item 3: the classes of the table for M5 (d = 5, P = 0.8): clearance from 5.3, tapped from 3.8 to 4.6.
    [Fact]
    public void The_Class_Of_A_Hole_Follows_The_Table()
    {
        var m5 = ScrewTable.SizeOf("M5")!;
        Assert.Equal(
            [ScrewTable.Overlap, ScrewTable.Tapped, ScrewTable.Tapped, ScrewTable.Overlap, ScrewTable.Clearance],
            new[] { 3.7, 3.8, 4.6, 5.29, 5.3 }.Select(hole => ScrewTable.ClassOf(m5, hole, 5.3)));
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
