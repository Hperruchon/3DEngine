using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;
using Design.Values;
using static Design.Tests.Lids.LidTests;

namespace Design.Tests.Lids;

// ADR-0618 (row B5.5, TASK-1229): the catch of a lid, and what the travel and the order of assembly say about it. ObjectFileTests holds the shape and
// the answers of box 1. The space of box 1 is a box at the origin here, so a point of the case is less (53.2, 33.2, 17.4) here.
public sealed class LidCatchTests
{
    private const double Near = 0.01;

    // The hook of box 1 touches its bump here.
    private const double Touch = 0.565;

    // The lid of a short travel is past its bumps, and the travel has few samples.
    private const double Short = 7;

    private static CutForLidCommand Caught(Guid body) => Cut(body) with
    {
        Catch = CutForLidCommand.Arms, HookLength = 2, ArmLength = 55, ArmWidth = 5.6, SlitWidth = 1.6, NotchLength = 3.2, NotchDepth = 1.4, BumpHeight = 1, BumpCrest = 0.4,
    };

    private static async Task<(Guid Space, Guid Cut, Guid Lid)> Made(PlantedObjects objects)
    {
        var (space, hollow) = await Hollowed(objects);
        var cut = await objects.Made(Caught(hollow));
        return (space, cut, await objects.Made(new CreateLidCommand { CutId = cut }));
    }

    // A block between two points of the case.
    private static Task<Guid> Block(PlantedObjects objects, double x0, double x1, double y0, double y1, double z0, double z1)
        => objects.Block(x0 - 53.2, x1 - 53.2, y0 - 33.2, y1 - 33.2, z0 - 17.4, z1 - 17.4);

    private static async Task<TravelInfo> Travel(PlantedObjects objects, Guid cut, Guid body, string back = "-x", double way = Short)
        => await objects.Asked<TravelInfo>(new CheckTravelQuery
        {
            JointId = await objects.Made(new AddJointCommand
            {
                Kind = JointRecord.Slider, ParentBodyId = cut, ParentFeatureId = cut, ParentElement = "groove" + back, ChildBodyId = body, AsPlaced = true, LowerDistance = 0, UpperDistance = way,
            }, "jointId"),
        });

    private static void Stops(TravelInfo travel, double place, Guid moving, Guid still)
    {
        Assert.False(travel.Free);
        Assert.InRange(travel.Contact!.Distance, place - 1e-9, place + 1e-3);
        Assert.Equal((moving, still, null), (travel.MovingBodyId, travel.FixedBodyId, travel.Catches));
    }

    private static void Same(IEnumerable<(double Touch, double Overlap)> asked, IReadOnlyList<CatchTouch>? found)
    {
        var (first, second) = (asked.OrderBy(item => item.Touch).ToList(), (found ?? []).OrderBy(item => item.Touch).ToList());
        Assert.Equal(first.Count, second.Count);
        Assert.All(first.Zip(second), pair => Assert.True(
            Math.Abs(pair.First.Touch - pair.Second.Touch) < 1e-6 && Math.Abs(pair.First.Overlap - pair.Second.Overlap) < 1e-6, $"{pair.First}, and not {pair.Second}"));
    }

    // The arm keeps its length in a longer box, so the catch does not change.
    [NativeManifoldFact]
    public async Task The_Arm_Keeps_Its_Length_In_A_Longer_Box()
    {
        using var objects = new PlantedObjects();
        var (space, cut, lid) = await Made(objects);
        var lost = Answer("plate: volume") - await Volume(objects.Session, lid);
        Assert.Equal(15813.06 - 15089.51, lost, 0.2);

        await objects.Made(new SetBoxSizeCommand { BoxId = space, SizeX = 140, SizeY = 60, SizeZ = 30 }, "boxId");

        Assert.Equal((144.8 * 62.87 * 2.4) - lost, await Volume(objects.Session, lid), Near);
        Assert.Equal((146.4 * 66.4 * 37.32) - (140 * 60 * 30) - (144.8 * 63.2 * 2.52) - (143.2 * 60 * 2.4) + 7.056, await Volume(objects.Session, cut), Near);
        var travel = await Travel(objects, cut, lid);
        Assert.True(travel.Free);
        Same([(Touch, 0.835), (Touch, 0.835)], travel.Catches);
    }

    // The control of box 1: the lid against one side of the groove. The order says the same as the travel.
    [NativeManifoldTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_Lid_Against_Its_Side_Goes_Deeper_On_That_Side(bool order)
    {
        using var objects = new PlantedObjects();
        var (_, cut, lid) = await Made(objects);
        var moved = await objects.Moved(lid, 0, -0.165, 0);

        var catches = order ? (await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery { BodyIds = $"{cut},{moved}" })).Catches : (await Travel(objects, cut, moved)).Catches;

        Same([(0.4, 1), (0.73, 0.67)], catches);
    }

    // Only the hook that the lid has can go past its bump. An arm with no hook touches nothing, and a hook in another place is a contact: here it is
    // 0.2 mm nearer to the bump.
    [NativeManifoldTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Hook_That_Another_Step_Moves_Is_A_Contact(bool moved)
    {
        using var objects = new PlantedObjects();
        var (_, cut, lid) = await Made(objects);
        var body = await objects.Cut(lid, await Block(objects, 1, 3.6, 1, 3.165, 32, 35));
        if (moved)
            body = await objects.Joined(body, await Block(objects, 1.8, 3.8, 1.765, 3.4, 32.4, 34.8));

        var travel = await Travel(objects, cut, body);

        if (moved)
        {
            Stops(travel, Touch - 0.2, body, cut);
            return;
        }

        Assert.True(travel.Free);
        Same([(Touch, 0.835)], travel.Catches);
    }

    // The lid of the fault K-B: its arm cannot bend, because another step fills the slit.
    [NativeManifoldFact]
    public async Task A_Lid_With_A_Full_Slit_Stops_At_The_Bump()
    {
        using var objects = new PlantedObjects();
        var (_, cut, lid) = await Made(objects);
        var full = await objects.Joined(lid, await Block(objects, 1.6, 58.6, 7.365, 8.965, 32.4, 34.8));

        Stops(await Travel(objects, cut, full), Touch, full, cut);
    }

    // A pin in a slit: one that stays is in the way of the arm at the start, and one that goes with the lid keeps the arm straight.
    [NativeManifoldTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Pin_In_A_Slit_Stops_The_Lid(bool goes)
    {
        using var objects = new PlantedObjects();
        var (_, cut, lid) = await Made(objects);
        var pin = await Block(objects, 30, 32, 7.5, 8.5, 32.5, 34);
        if (goes)
            await objects.Made(new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = lid, ParentFeatureId = lid, ParentElement = "+z", ChildBodyId = pin, AsPlaced = true }, "jointId");

        Stops(await Travel(objects, cut, lid), goes ? Touch : 0, lid, goes ? cut : pin);
        Assert.Null((await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery { BodyIds = $"{cut},{lid},{pin}" })).Catches);
    }

    // A content near the lid and a part beside the box do not hold an arm.
    [NativeManifoldFact]
    public async Task Parts_Near_An_Arm_Let_The_Lid_Pass()
    {
        using var objects = new PlantedObjects();
        var (_, cut, lid) = await Made(objects);
        var (content, beside) = (await Block(objects, 10, 60, 4, 30, 3, 32.4), await Block(objects, 0, 40, -5, -0.5, 20, 37));

        var order = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery { BodyIds = $"{cut},{lid},{content},{beside}" });
        Assert.Equal(("pass", 2), (order.Outcome, order.Catches?.Count));
    }

    // A plate that is fixed to the lid holds the arm when it touches it.
    [NativeManifoldTheory]
    [InlineData(34.8, true)]
    [InlineData(34.82, false)]
    public async Task A_Plate_On_The_Arm_Stops_The_Lid(double low, bool holds)
    {
        using var objects = new PlantedObjects();
        var (_, cut, lid) = await Made(objects);
        var plate = await Block(objects, 30, 40, 4, 6, low, 36);
        await objects.Made(new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = lid, ParentFeatureId = lid, ParentElement = "+z", ChildBodyId = plate, AsPlaced = true }, "jointId");

        var travel = await Travel(objects, cut, lid);
        if (holds)
            Stops(travel, Touch, lid, cut);
        else
            Assert.Equal((true, 2), (travel.Free, travel.Catches?.Count));
    }

    // The order of assembly knows the fixed joints, also through a body that it does not get.
    [NativeManifoldTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_Order_Knows_A_Plate_That_Joints_Fix_To_The_Lid(bool beyond)
    {
        using var objects = new PlantedObjects();
        var (_, cut, lid) = await Made(objects);
        var holder = beyond ? await Fixed(lid, await objects.Made(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 })) : lid;
        var plate = await Fixed(holder, await Block(objects, 30, 40, 4, 6, 34.8, 36));

        Assert.Null((await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery { BodyIds = $"{cut},{lid},{plate}" })).Catches);

        async Task<Guid> Fixed(Guid parent, Guid child)
        {
            await objects.Made(new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+z", ChildBodyId = child, AsPlaced = true }, "jointId");
            return child;
        }
    }

    // A second part between the hook and the bump: only the hook and the bump may meet.
    [NativeManifoldFact]
    public async Task A_Second_Part_At_The_Place_Of_The_Bump_Is_A_Contact()
    {
        using var objects = new PlantedObjects();
        var (_, cut, lid) = await Made(objects);
        var part = await Block(objects, 3.7, 3.9, 1.9, 2.9, 33, 34);

        Stops(await Travel(objects, cut, lid), 0.1, lid, part);
    }

    [NativeManifoldFact]
    public async Task A_Catch_That_Cannot_Work_Is_Refused_With_Its_Reason()
    {
        using var objects = new PlantedObjects();
        var (_, cut, _) = await Made(objects);
        var good = Caught((await Hollowed(objects)).Hollow);
        foreach (var (command, code, reason) in new (CutForLidCommand, string, string)[]
        {
            (good with { HookLength = 0 }, DiagnosticCodes.LidInvalid, "bump with no hook"),
            (good with { HookLength = null }, DiagnosticCodes.LidInvalid, "bump with no hook"),
            (good with { SlitWidth = 0 }, DiagnosticCodes.LidInvalid, "cannot bend past the bumps"),
            (good with { Catch = "magnet" }, DiagnosticCodes.LidInvalid, "'magnet'"),
            (good with { Catch = null }, DiagnosticCodes.LidInvalid, "has no catch"),
            (good with { Catch = CutForLidCommand.NoCatch }, DiagnosticCodes.LidInvalid, "has no catch"),
            (good with { BumpCrest = double.PositiveInfinity }, DiagnosticCodes.LidInvalid, "bumpCrest"),
            (good with { ArmLength = null }, DiagnosticCodes.LidInvalid, "armLength"),
            (good with { HookLength = 1.1 }, DiagnosticCodes.LidNoRoom, "The hook of 1.1 mm"),
            (good with { SlitWidth = 1.5 }, DiagnosticCodes.LidNoRoom, "too narrow for the bump"),
            (good with { SlitWidth = 6 }, DiagnosticCodes.LidNoRoom, "round end"),
            (good with { ArmWidth = 2.5 }, DiagnosticCodes.LidNoRoom, "left at the notch"),
            (good with { NotchDepth = 1 }, DiagnosticCodes.LidNoRoom, "not deeper than the bump"),
            (good with { NotchLength = 2.4 }, DiagnosticCodes.LidNoRoom, "does not fit in the notch"),
            (good with { ArmLength = 4 }, DiagnosticCodes.LidNoRoom, "ends at the notch"),
            (good with { BumpHeight = 1.6, SlitWidth = 2.2, NotchDepth = 2, NotchLength = 5 }, DiagnosticCodes.LidNoRoom, "past the groove"),
            (good with { ArmLength = 99 }, DiagnosticCodes.LidNoRoom, "no room for two arms"),
            (good with { ArmWidth = 15.5 }, DiagnosticCodes.LidNoRoom, "no room for two arms"),
            (good with { LidThickness = 1.9 }, DiagnosticCodes.LidNoRoom, "the finger"),
        })
        {
            foreach (var asked in new Command[] { command with { CommandId = Guid.NewGuid() }, Set(command, cut) })
            {
                var result = await objects.Session.Apply(asked);
                Assert.True(result.Error?.Code == code && result.Error.Message.Contains(reason, StringComparison.Ordinal), $"{asked}: {result.Error?.Code} {result.Error?.Message}");
            }
        }
    }

    // A lid of row B5.2 keeps its text in the log and its shape. SetLid gives it a catch, and takes it away again.
    [NativeManifoldFact]
    public async Task A_Lid_With_No_Catch_Stays_The_Same()
    {
        using var objects = new PlantedObjects();
        var (_, hollow) = await Hollowed(objects);
        var plain = Cut(hollow);
        Assert.DoesNotContain(new CutForLidCommandHandler().Encode(plain).Keys, key => key == "catch" || key.StartsWith("bump", StringComparison.Ordinal));
        var cut = await objects.Made(plain);
        var lid = await objects.Made(new CreateLidCommand { CutId = cut });
        Assert.Equal(Answer("plate: volume"), await Volume(objects.Session, lid), Near);

        await objects.Made(Set(Caught(hollow), cut), "cutId");
        Assert.Equal(15089.51, await Volume(objects.Session, lid), 0.2);
        Assert.Equal(52119.70, await Volume(objects.Session, cut), Near);
        Assert.Equal("arms", (await objects.Asked<FeaturesInfo>(new GetFeaturesQuery())).Features.Single(item => item.FeatureId == cut).Choices!["catch"]);

        await objects.Made(Set(plain, cut), "cutId");
        Assert.Equal(Answer("plate: volume"), await Volume(objects.Session, lid), Near);
        Assert.Equal(Answer("box with no bumps: volume"), await Volume(objects.Session, cut), Near);
    }

    // The gap on each side is 0.165 mm.
    [NativeManifoldTheory]
    [InlineData(1.285, true)]
    [InlineData(1.295, false)]
    public async Task An_Overlap_Over_1_125_Is_A_Contact(double bump, bool goes)
    {
        using var objects = new PlantedObjects();
        var (_, hollow) = await Hollowed(objects);
        var cut = await objects.Made(Caught(hollow) with { BumpHeight = bump, SlitWidth = 2, NotchLength = 3.6, NotchDepth = 1.6, GrooveDepth = 1.8, WallSide = 3.4 });
        var travel = await Travel(objects, cut, await objects.Made(new CreateLidCommand { CutId = cut }));
        Assert.Equal((goes, goes ? 2 : null), (travel.Free, travel.Catches?.Count));
        Assert.All(travel.Catches ?? [], item => Assert.Equal(bump - 0.165, item.Overlap, 1e-6));
    }

    // A second calculation with no solid: a hook touches the slope of its bump, which goes 1 mm in for each millimetre along the lid. The way of the lid has
    // each axis and each sign.
    [NativeManifoldTheory]
    [InlineData(1, "+x", "+z")]
    [InlineData(2, "-x", "-z")]
    [InlineData(3, "+y", "-x")]
    [InlineData(4, "-z", "+y")]
    [InlineData(5, "+z", "-y")]
    [InlineData(6, "-y", "+x")]
    public async Task The_Touch_And_The_Overlap_Agree_With_A_Second_Calculation(int seed, string way, string open)
    {
        var random = new Random(seed);
        double Between(double from, double to) => Math.Round(from + (random.NextDouble() * (to - from)), 2);
        var (hook, crest, bump, width) = (Between(1.3, 3), Between(0.2, 1), seed % 2 == 0 ? Between(1.35, 1.6) : Between(0.6, 1.2), Between(5, 6));
        var (deep, notch, depth) = (bump + Between(0.2, 0.8), crest + (2 * bump) + Between(0.2, 1), bump + Between(0.2, 0.6));
        var size = new double[3];
        var (along, up) = ("xyz".IndexOf(way[1]), "xyz".IndexOf(open[1]));
        (size[along], size[up], size[3 - along - up]) = (75, 12, 50);
        using var objects = new PlantedObjects();
        var hollow = await objects.Made(LidTests.Hollow(await objects.Made(new CreateBoxCommand { SizeX = size[0], SizeY = size[1], SizeZ = size[2] }), open: open));
        var sign = way[0] == '+' ? 1 : -1;
        var cut = await objects.Made(Caught(hollow) with
        {
            OpenFace = open, DirectionX = along == 0 ? sign : 0, DirectionY = along == 1 ? sign : 0, DirectionZ = along == 2 ? sign : 0, WallSide = depth + 1.6, GrooveDepth = depth,
            HookLength = hook, ArmLength = Between(20, 30), ArmWidth = width, SlitWidth = bump + Between(0.6, 2), NotchLength = notch, NotchDepth = deep, BumpHeight = bump, BumpCrest = crest,
        });
        var lid = await objects.Made(new CreateLidCommand { CutId = cut });
        var gap = FitTable.Range("H11/c11", 50 + (2 * depth)) is var range ? (range!.Minimum + range.Maximum) / 4 : 0;
        var move = Math.Round(gap * ((random.NextDouble() * 1.8) - 0.9), 3);
        var shift = new double[3];
        shift[3 - along - up] = move;
        var moved = await objects.Moved(lid, shift[0], shift[1], shift[2]);

        // On each side the edge of the lid is this far from the side of the groove.
        var touches = new[] { gap - move, gap + move }.Select(space => (Touch: ((notch - crest) / 2) - bump + space, Overlap: bump - space)).ToList();
        var travel = await Travel(objects, cut, moved, (sign > 0 ? "-" : "+") + way[1], 9);

        if (touches.TrueForAll(item => item.Overlap <= 1.125))
        {
            Assert.True(travel.Free);
            Same(touches.Where(item => item.Overlap > 0), travel.Catches);
        }
        else
        {
            Stops(travel, touches.Min(item => item.Touch), moved, cut);
        }
    }
}
