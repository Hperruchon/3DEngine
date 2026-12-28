using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Core.Commands;
using Design.Core.Fasteners;
using Design.Core.Queries;
using Design.Tests.Queries.PlantedFaults;
using Design.Tests.Geometry;
using Design.Values;
using static Design.Core.Fasteners.ScrewHold;

namespace Design.Tests.Queries;

// ADR-0882 (row B11.5): the hold of a screw. The cases C16 to C19 and C33 of Design.Tests/Assembly/Cases.
public sealed class ScrewHoldTests
{
    private static readonly LowHigh Pla = PullOf(new(31, 35, 39, ValueState.Published), new(28, 31, 34, ValueState.Published));
    private static readonly LowHigh Doubted = new(20, null, 30, ValueState.Unconfirmed);
    private static readonly LowHigh Steel = LowHigh.Exact(20);

    private static LowHigh Is(double value) => LowHigh.Exact(value);

    // C16: the screw 3 of the bench, 6 mm in the plastic. A washer has the outside 7, and its smallest outside 6.64 has a state.
    private static Hold Third(string washer = "none", double boss = 6, double hole = 2.4, double length = 6, LowHigh? pull = null)
        => Of(new Plastic(Is(3), Is(length), Is(hole), Is(boss), pull ?? Pla),
            new Lid(Is(3), Is(3.4), new(5.30, null, 5.68, ValueState.Standard), Pla,
                washer == "none" ? null : new(6.64, null, null, Enum.Parse<ValueState>(washer)), washer == "none" ? null : Is(7)),
            ScrewHold.Core(ScrewTable.SizeOf("M3")!));

    [Theory]
    [InlineData("Unconfirmed", 239.9, 438.9, HeadSinks, 400, Verdict.NotVerified)]
    [InlineData("Typed", 438.9, 438.9, Boss, 400, Verdict.Good)]
    [InlineData("Typed", 438.9, 438.9, Boss, 700, Verdict.Depends)]
    [InlineData("Unconfirmed", 239.9, 438.9, HeadSinks, 1000, Verdict.Refused)]
    [InlineData("none", 239.9, 239.9, HeadSinks, 400, Verdict.Depends)]
    [InlineData("Typed", 438.9, 438.9, Boss, double.Epsilon, Verdict.Good)]
    [InlineData("Typed", 438.9, 438.9, Boss, 0, Verdict.NotVerified)]
    public void C16_The_Weakest_Mode_Gives_The_Hold(string washer, double low, double possible, string weakest, double asked, Verdict word)
    {
        var hold = Third(washer);
        Assert.Equal((low, possible, 926.3, weakest), (Math.Round(hold.Low!.Value, 1), Math.Round(hold.Possible!.Value, 1), Math.Round(hold.High!.Value, 1), hold.Weakest));
        Assert.Equal((word, word == Verdict.Refused ? word : Verdict.NotVerified), (hold.Word(Is(asked)), hold.Word(Is(asked), forMonths: true)));
    }

    // Out of the rules of the makers, or with a value that nobody confirmed, there is no low side and no "good".
    [Theory]
    [InlineData(5.9, 2.4, 6, true)]
    [InlineData(6, 2.05, 6, true)]
    [InlineData(6, 2.6, 6, true)]
    [InlineData(6, 2.4, 5.9, true)]
    [InlineData(6, 2.4, 6, false)]
    public void A_Thread_With_No_Rule_Is_Never_Good(double boss, double hole, double length, bool isSure)
    {
        var hold = Third("Typed", boss, hole, length, isSure ? null : new(18.48, null, 39, ValueState.Unconfirmed));
        Assert.Null(hold.Low);
        Assert.Contains(ScrewHold.Thread, hold.Unsure);
        Assert.Equal(Verdict.NotVerified, hold.Word(Is(1)));
    }

    // C17: three measured screws of 3.5 in 10 mm of plastic of 63 MPa. Each is between the low and the high side of the thread.
    [Theory]
    [InlineData(96.82)]
    [InlineData(99.12)]
    [InlineData(108.41)]
    public void C17_The_Thread_Is_Around_The_Measured_Screws(double stress)
    {
        // The study divides the force by the diameter and the length.
        var force = stress * 3.5 * 10;
        var hold = Of(new Plastic(Is(3.5), Is(10), Is(2.8), Is(40), Is(63)), new Lid(Is(40), Is(3.6), Is(40), Steel), Is(100));
        Assert.Equal(ScrewHold.Thread, hold.Weakest);
        Assert.InRange(force, hold.Low!.Value, hold.High!.Value);
    }

    // C18 and C19: a nut in a print. The low side counts the solid skin only, and the high side the whole thickness.
    [Theory]
    [InlineData(6, 8.9, 6.4, 14, 14, 555.2, 8814, 100, Verdict.Good)]
    [InlineData(6, 8.9, 6.4, 0.8, 14, 186.0, 8814, 100, Verdict.Good)]
    [InlineData(6, 8.9, 6.4, 0.8, 14, 186.0, 8814, 300, Verdict.Depends)]
    [InlineData(4, 5.9, 4.5, 0.8, 8, 123.3, 3338.8, 435, Verdict.Depends)]
    [InlineData(4, 5.9, 4.5, 0.8, 8, 123.3, 3338.8, 885, Verdict.Depends)]
    public void C18_And_C19_A_Nut_Counts_The_Solid_Skin(double size, double face, double hole, double skin, double whole, double low, double high, double asked, Verdict word)
    {
        var hold = Of(new Nut(Is(face), Is(hole), new(skin, null, whole, ValueState.Measured), Pla), new Lid(Is(40), Is(4), Is(40), Steel), ScrewHold.Core(ScrewTable.SizeOf($"M{size}")!));
        Assert.Equal((low, high, word), (Math.Round(hold.Low!.Value, 1), Math.Round(hold.High!.Value, 1), hold.Word(Is(asked))));
    }

    // C33: the turning force of the nut of C18, with no friction.
    [Fact]
    public void C33_The_Torque_Is_The_Force_On_The_Pitch() => Assert.Equal(88, new Hold(555.2, 555.2, null, NutSinks, []).SafeTorque(1)!.Value, 0);

    // No force is known, so no mode is named the weakest.
    [Fact]
    public void A_Strength_That_Is_Not_Confirmed_Names_No_Mode()
    {
        var hold = Of(new Plastic(Is(3), Is(6), Is(2.4), Is(6), Doubted), new Lid(Is(3), Is(3.4), Is(5.5), Doubted), Is(4.5));
        Assert.Equal((null, null, null, Verdict.NotVerified), (hold.Low, hold.High, hold.Weakest, hold.Word(Is(1))));
    }

    // The head of the query has its bearing face of ISO 4762, at least 5.07 wide.
    // The query: a full print has the two sides, and another filling or a boss that is too thin has no low side. A screw with no word "pass" has no force.
    [NativeManifoldTheory]
    [InlineData("full", 10, 20.4, 12, "pla-basic", CheckScrewsQueryHandler.Pass, true, HeadSinks)]
    [InlineData("15", 10, 20.4, 12, "pla-basic", CheckScrewsQueryHandler.Pass, false, LidPulled)]
    [InlineData("full", 2.9, 20.4, 12, "pla-basic", CheckScrewsQueryHandler.Pass, false, LidPulled)]
    [InlineData("full", 10, 11, 12, "pla-basic", CheckScrewsQueryHandler.Undecided, false, null)]
    [InlineData("full", 10, 20.4, 12, "c24", CheckScrewsQueryHandler.Undecided, false, null)]
    public async Task The_Query_Gives_The_Force_Of_A_Screw_That_Passes(string filling, double half, double depth, double length, string material, string word, bool hasLow, string? weakest)
    {
        using var objects = new PlantedObjects();
        var check = await RealScrewSizesTests.Checked(objects, "M3", 3, 3.4, 2.5, depth, length, true, filling, material, half);
        Assert.Equal((word, weakest, hasLow ? 205.3 : (double?)null), (check.Outcome, check.Hold!.Weakest, check.Hold.LowN is { } low ? Math.Round(low, 1) : null));
        Assert.Equal((weakest is not null, 6.0), (check.Hold.HighN is not null, check.Hold.Needed));
    }

    // The findings of the review: 0.25 mm free under the tip of a screw of 12 (12.35 at most), with the material in any body. Only a known metal needs no room.
    [NativeManifoldTheory]
    [InlineData(9.6, 1.5, "pla-basic", false, CheckScrewsQueryHandler.Undecided)]
    [InlineData(20.4, 0, "pla-basic", true, CheckScrewsQueryHandler.Undecided)]
    [InlineData(9.6, 0, "my-pla", false, CheckScrewsQueryHandler.Undecided)]
    [InlineData(9.6, 0, "my-6082-t6", false, CheckScrewsQueryHandler.Undecided)]
    [InlineData(9.6, 0, null, false, CheckScrewsQueryHandler.Undecided)]
    [InlineData(9.6, 0, "6082-t6", false, CheckScrewsQueryHandler.Pass)]
    public async Task A_Plastic_Needs_Room_Under_The_Tip(double depth, double pilot, string? material, bool other, string word)
    {
        using var objects = new PlantedObjects();
        if (other)
            await objects.Bar(1, 0, 0, -15, -11.1);
        var check = await RealScrewSizesTests.Checked(objects, "M3", 3, 3.4, 2.5, depth, 12, material is not null, "full", material ?? "", pilot: pilot);
        Assert.Equal((word, word == CheckScrewsQueryHandler.Undecided), (check.Outcome, check.Fault?.Contains("under the tip", StringComparison.Ordinal) ?? false));
    }

    // The finding of the review: a plate of 10 under a lid of 0.5 holds the head too. The lid alone gave a high side of 200.9 N.
    [NativeManifoldFact]
    public async Task A_Second_Piece_Under_The_Head_Takes_The_High_Side_Of_The_Lid_Away()
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(-10, 10, -10, 10, -10.25, -0.25), await objects.Bar(3.4, 0, 0, -11, 0));
        var check = await RealScrewSizesTests.Checked(objects, "M3", 0.5, 3.4, 2.5, 20.4, 20, true, "full", gap: 10);
        Assert.Equal((CheckScrewsQueryHandler.Pass, 1850.5), (check.Outcome, Math.Round(check.Hold!.HighN!.Value, 1)));
    }

    // The second look: a plate of 9.5 in the slot of a lid with two layers of 0.5 holds the head too. The lid gave a high side of 401.8 N.
    [NativeManifoldFact]
    public async Task A_Piece_In_The_Slot_Of_The_Lid_Takes_Its_High_Side_Away()
    {
        using var objects = new PlantedObjects();
        var solid = await RealScrewSizesTests.Checked(objects, "M3", 10.5, 3.4, 2.5, 20.4, 20, true, "full");
        await objects.Cut(solid.Bodies[0].BodyId, await objects.Block(-8, 11, -11, 11, -4.75, 4.75));
        var empty = await First(objects);
        await objects.Cut(await objects.Block(-7.9, 10, -10, 10, -4.75, 4.75), await objects.Bar(3.4, 0, 0, -6, 6));
        var filled = await First(objects);
        Assert.Equal((CheckScrewsQueryHandler.Pass, 401.8), (empty.Outcome, Math.Round(empty.Hold!.HighN!.Value, 1)));
        Assert.Equal((CheckScrewsQueryHandler.Pass, 1850.5), (filled.Outcome, Math.Round(filled.Hold!.HighN!.Value, 1)));
    }

    // The second look: a screw of 12 from the other side in the same hole. The two longest tips are the gap apart, and a plastic needs 1.8 mm.
    [NativeManifoldTheory]
    [InlineData(0.3, CheckScrewsQueryHandler.Undecided)]
    [InlineData(1.0, CheckScrewsQueryHandler.Undecided)]
    [InlineData(2.0, CheckScrewsQueryHandler.Pass)]
    public async Task Another_Screw_Takes_The_Room_Under_The_Tip(double gap, string word)
    {
        using var objects = new PlantedObjects();
        Assert.Equal(CheckScrewsQueryHandler.Pass, (await RealScrewSizesTests.Checked(objects, "M3", 3, 3.4, 2.5, 20.4, 12, true, "full")).Outcome);
        var seat = 1.5 - (2 * 12.35) - gap;
        var plate = await objects.Made(new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 3 });
        var moved = await objects.Moved(plate, 0, 0, seat + 1.5);
        var holed = await objects.Made(new HoleCommand { BodyId = moved, FeatureId = plate, Element = "-z", X = 0, Y = 0, Z = seat, Diameter = 3.4 });
        await objects.Made(new AddScrewCommand
        {
            BodyId = holed, HoleFeatureId = holed, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "-z", Size = "M3", Length = 12, Head = ScrewRecord.SocketHead,
        }, "screwId");
        var check = await First(objects);
        Assert.Equal((word, word == CheckScrewsQueryHandler.Undecided), (check.Outcome, check.Fault?.Contains("under the tip", StringComparison.Ordinal) ?? false));
    }

    private static async Task<ScrewCheck> First(PlantedObjects objects) => (await objects.Asked<ScrewChecksInfo>(new CheckScrewsQuery())).Screws[0];
}
