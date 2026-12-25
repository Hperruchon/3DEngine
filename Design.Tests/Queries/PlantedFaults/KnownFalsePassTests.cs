using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Geometry;

namespace Design.Tests.Queries.PlantedFaults;

// Row P0.275 (TASK-0801). Each object here is bad, and a check of today says that it is good. The test holds this wrong answer, so
// it fails when the check becomes right. The trait KnownFalsePass gives the row of docs/design/order.md that corrects the check.
// That row removes the test: its own cases hold the right answer. "dotnet test --filter KnownFalsePass~B" lists them.
public sealed class KnownFalsePassTests
{
    private const string Mark = "KnownFalsePass";

    private static async Task<ScrewCheck> Screw(PlantedObjects objects)
        => Assert.Single((await objects.Asked<ScrewChecksInfo>(new CheckScrewsQuery())).Screws);

    private static async Task<string> Tool(PlantedObjects objects, Guid screw)
        => (await objects.Asked<ToolAccessInfo>(new CheckToolAccessQuery { ScrewId = screw, Diameter = 4, Length = 25 })).Outcome;

    // W2: a wedge of 40 x 40 is 0.8 high at its ridge and thinner at each other place. Its three large faces meet at the edges, so
    // the check gives the length of the wedge, 40, as its thinnest wall. CheckPrintMeasuresTests holds this rule of the edges as right.
    [NativeManifoldFact]
    [Trait(Mark, "B1.5")]
    public async Task A_Wedge_Thinner_Than_The_Limit_Has_Its_Length_As_Wall()
    {
        using var objects = new PlantedObjects();
        await objects.Profile(40, (0, 0), (40, 0), (20, 0.8));

        var (wall, _, info) = await objects.Measures();

        Assert.Equal((LimitCheck.Pass, 40), (wall.Outcome, Assert.Single(info.Walls).Thickness!.Value));
    }

    // W3: two blocks of 10 that hold together by one edge only. The material has no thickness there, and the check gives 10.
    [NativeManifoldFact]
    [Trait(Mark, "B1.5")]
    public async Task Two_Blocks_That_Hold_By_One_Edge_Have_The_Wall_Of_One_Block()
    {
        using var objects = new PlantedObjects();
        await objects.Joined(await objects.Block(0, 10, 0, 10, 0, 10), await objects.Block(10, 20, 10, 20, 0, 10));

        var (wall, _, info) = await objects.Measures();

        Assert.Equal((LimitCheck.Pass, 10), (wall.Outcome, Assert.Single(info.Walls).Thickness!.Value));
    }

    // G1, G2, G3, G5: the groove of box 1 is 63.2 wide, and the two sides together need a gap of 0.14 to 0.52. The gaps here are 0,
    // 0.80, -0.05 and 0.10. The lid rests on the floor of the groove or enters the walls, so the pair is not apart, and the check of the gap
    // skips it. The check asks for a least gap only: it has no way to say that the lid of 62.40 is too wide.
    [NativeManifoldTheory]
    [Trait(Mark, "B1.2")]
    [InlineData(63.20)]
    [InlineData(62.40)]
    [InlineData(63.25)]
    [InlineData(63.10)]
    public async Task A_Resting_Lid_Of_A_Wrong_Width_Passes_The_Gap(double width)
    {
        using var objects = new PlantedObjects();
        await objects.Box1();
        await objects.Lid1(width);

        var (_, gap, info) = await objects.Measures();

        Assert.Equal((LimitCheck.Pass, 0, 1), (gap.Outcome, gap.Items.Count, info.Contacts));
    }

    // G4: a pin of 3.00 in a hole of 3.00 (fault 2-E) has no gap, and "Tourner large" needs 0.06 to 0.18 up to a size of 3. The
    // knuckle is a block here.
    [NativeManifoldFact]
    [Trait(Mark, "B1.2")]
    public async Task A_Pin_With_No_Gap_In_Its_Hole_Passes_The_Gap()
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(-3.5, 3.5, -3.5, 3.5, 0, 13.795), await objects.Bar(3, 0, 0, -1, 15));
        await objects.Bar(3, 0, 0, -8, 22);

        var (_, gap, info) = await objects.Measures();

        Assert.Equal((LimitCheck.Pass, 0, 1), (gap.Outcome, gap.Items.Count, info.Contacts));
    }

    // G1 in the pair check: the lid of 63.20 has no gap on its two sides. The rule of the gap has no item for a contact, and passes.
    [NativeManifoldFact]
    [Trait(Mark, "B1.4")]
    public async Task A_Contact_With_No_Function_Passes_The_Pair_Check()
    {
        using var objects = new PlantedObjects();
        await objects.Box1();
        await objects.Lid1(63.20);

        var info = await objects.Asked<InterferenceInfo>(new CheckInterferenceQuery { GapRequirementId = await objects.Limit(0.07) });

        Assert.Equal((PairClass.Touching, false), (Assert.Single(info.Pairs).Class, info.Pairs[0].Fault));
        Assert.Equal((LimitCheck.Pass, 0), (info.Gaps!.Outcome, info.Gaps.Items.Count));
    }

    // S2: a screw of 10.5 goes through 10 of plate, so 0.5 of it is in the tapped hole. One turn of an M5 is 0.8.
    [NativeManifoldFact]
    [Trait(Mark, "B1.5")]
    public async Task A_Screw_That_Holds_By_Less_Than_One_Turn_Passes()
    {
        using var objects = new PlantedObjects();
        await objects.Tapped(-15, -5);
        await objects.Screwed(10.5);

        var check = await Screw(objects);

        Assert.Equal((CheckScrewsQueryHandler.Pass, 0.5), (check.Outcome, Math.Round(check.Engagement, 9)));
    }

    // S3: a wall on the plate stands at 3.5 from the axis, and the head has a radius of 4.25. The head enters the wall by 0.75. The
    // check reads the material on the axis only.
    [NativeManifoldFact]
    [Trait(Mark, "B1.5")]
    public async Task A_Head_That_Enters_A_Wall_Beside_It_Passes()
    {
        using var objects = new PlantedObjects();
        await objects.Tapped(-15, -5);
        await objects.Screwed(16);
        await objects.Block(3.5, 10, -10, 10, 5, 15);

        var check = await Screw(objects);

        Assert.Equal((CheckScrewsQueryHandler.Pass, true), (check.Outcome, check.HeadSeated));
    }

    // S4: a bar between the two plates stands at 1.0 from the axis, and the shank has a radius of 2.5. The shank enters the bar by 1.5.
    [NativeManifoldFact]
    [Trait(Mark, "B1.5")]
    public async Task A_Shank_That_Enters_A_Bar_Beside_Its_Axis_Passes()
    {
        using var objects = new PlantedObjects();
        await objects.Tapped(-25, -15);
        await objects.Screwed(25);
        var bar = await objects.Block(1, 10, -10, 10, -15, -5);

        var check = await Screw(objects);

        Assert.Equal(CheckScrewsQueryHandler.Pass, check.Outcome);
        Assert.DoesNotContain(check.Bodies, crossing => crossing.BodyId == bar);
    }

    // S5: a cube of an STL file, with no hole, fills the axis between the two plates. The check skips a mesh body and does not say it.
    [NativeManifoldFact]
    [Trait(Mark, "B1.5")]
    public async Task A_Screw_Through_A_Mesh_With_No_Hole_Passes()
    {
        using var objects = new PlantedObjects();
        await objects.Tapped(-25, -15);
        await objects.Screwed(25);
        var cube = await objects.MeshCube(-5, -5, -15, 10);

        var check = await Screw(objects);

        Assert.Equal(CheckScrewsQueryHandler.Pass, check.Outcome);
        Assert.DoesNotContain(check.Bodies, crossing => crossing.BodyId == cube);
    }

    // T2: the plate has a closed room of 30 x 30 x 35 above the screw, in one piece with it. The tool has its place in the room, but no
    // opening lets it in. T3: the material of a cap in one piece with the plate starts at the top of the head (z = 10). No face of it
    // is in the cylinder of the tool, so the check does not see that the cylinder is full of material.
    [NativeManifoldTheory]
    [Trait(Mark, "B1.5")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_Tool_With_No_Way_To_The_Screw_Passes(bool room)
    {
        using var objects = new PlantedObjects();
        var (plate, screw) = await objects.Screwed(8);
        var inside = room ? await objects.Block(-15, 15, -15, 15, 0, 40) : await objects.Block(-4.5, 4.5, -4.5, 4.5, 0, 10);
        await objects.Joined(plate, await objects.Cut(await objects.Block(-20, 20, -20, 20, 5, 45), inside));

        Assert.Equal(CheckScrewsQueryHandler.Pass, await Tool(objects, screw));
    }

    // T4: a cube of an STL file stands on the axis, 5 above the head. The same cube made of faces blocks the tool.
    [NativeManifoldFact]
    [Trait(Mark, "B1.5")]
    public async Task A_Mesh_On_The_Axis_Does_Not_Block_The_Tool()
    {
        using var objects = new PlantedObjects();
        var (_, screw) = await objects.Screwed(8);
        await objects.MeshCube(-5, -5, 15, 10);

        Assert.Equal(CheckScrewsQueryHandler.Pass, await Tool(objects, screw));
    }

    // O4: a lid of 63.25 in a groove of 63.25 is pinched between two walls. Each number is exact in binary, so the two bodies touch and
    // share no volume. The order lets the lid slide out.
    [NativeManifoldFact]
    [Trait(Mark, "B1.5")]
    public async Task A_Lid_Pinched_Between_Two_Walls_Leaves_In_The_Order()
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(0, 106, 0, 66.5, 30, 37), await objects.Block(-10, 110, 1.625, 64.875, 32.5, 40));
        await objects.Block(2, 106, 1.625, 64.875, 32.5, 35);

        Assert.True((await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery())).Complete);
    }

    // O3: the plate has a roof in one piece with it, 3 above the head. The screw is 25 long with its head, so it can never come to its
    // hole. The order does not know the screws, and it says that the assembly is complete. No tapped plate is under it: with one, the order passes
    // the limit of its sweep and gives no answer.
    [NativeManifoldFact]
    [Trait(Mark, "B1.5")]
    public async Task An_Assembly_Whose_Screw_Cannot_Come_In_Is_Complete()
    {
        using var objects = new PlantedObjects();
        var (plate, _) = await objects.Screwed(20);
        await objects.Joined(plate, await objects.Block(-25, -20, -20, 20, -5, 15), await objects.Block(-25, 20, -20, 20, 13, 15));
        await objects.Block(-5, 5, -5, 5, 15, 20);

        Assert.True((await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery())).Complete);
    }
}
