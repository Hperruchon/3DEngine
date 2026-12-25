using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Geometry;

namespace Design.Tests.Queries.PlantedFaults;

// Row P0.275 (TASK-0801). Each object here is good (docs/design/objects.md, sections 3 to 5), and a check of today refuses it or
// gives no answer. The test holds this wrong answer, so it fails when the check becomes right. The trait KnownFalseRefusal gives the
// row of docs/design/order.md that corrects the check. That row removes the test.
public sealed class KnownFalseRefusalTests
{
    private const string Mark = "KnownFalseRefusal";

    // The thinnest wall of box 1 is 1.6 (section 4.2). The check takes the crest of a bump, 0.4 long, as a wall: the two flanks of the
    // crest are at 90 degrees, and the rounding of a double makes their normals a little opposite. The volume is the one of section 3.2.
    [NativeManifoldFact]
    [Trait(Mark, "B1.2")]
    public async Task The_Crest_Of_The_Bumps_Of_Box_1_Is_A_Wall_That_Is_Too_Thin()
    {
        using var objects = new PlantedObjects();
        var box = await objects.Bumps(await objects.Box1());
        Assert.Equal(52119.70, (await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = box })).Volume, 0.01);

        var (wall, _, info) = await objects.Measures();

        Assert.Equal((LimitCheck.Fail, 0.4), (wall.Outcome, Math.Round(Assert.Single(info.Walls).Thickness!.Value, 9)));
    }

    // The arm of the lid of box 1 is 5.6 wide, and the material beside the slit is wider. The check takes the sharp corner where the
    // round end of 5.6 cuts the slit as a wall of 0.128. The object is the part of the lid around this end, from x = 50 to x = 70.
    [NativeManifoldFact]
    [Trait(Mark, "B1.2")]
    public async Task The_Round_End_Of_The_Slit_Of_Lid_1_Is_A_Wall_That_Is_Too_Thin()
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(50, 70, 1.765, 20, 32.4, 34.8), await objects.Block(40, 58.6, 7.365, 8.965, 30, 40), await objects.Bar(5.6, 58.6, 10.165, 30, 40));

        var (wall, _, info) = await objects.Measures();

        Assert.Equal((LimitCheck.Fail, 0.128), (wall.Outcome, Math.Round(Assert.Single(info.Walls).Thickness!.Value, 3)));
    }

    // The good lid of box 1 leaves its box along +x. The order needs 158,976 tests for the box with no catch, and its limit is 100,000.
    [NativeManifoldFact]
    [Trait(Mark, "B5.1")]
    public async Task The_Good_Box_1_Has_No_Order()
    {
        using var objects = new PlantedObjects();
        await objects.Box1();
        await objects.Lid1(62.87);

        await NoOrder(objects);
    }

    // The pin of 3.000 of the hinge box leaves the knuckle of the lid, with its hole of 3.113, along its axis. The order needs more than
    // 100,000 products for this pair alone.
    [NativeManifoldFact]
    [Trait(Mark, "B5.1")]
    public async Task The_Pin_Of_The_Hinge_Box_In_The_Knuckle_Of_The_Lid_Has_No_Order()
    {
        using var objects = new PlantedObjects();
        await Knuckle(objects, 13.795, 3.113);

        await NoOrder(objects);
    }

    // The same pin in one knuckle of the base, 8 long, with its hole of 2.989: the tightening of 0.011 is in the range of "serrer"
    // (section 5.2), so a push along the axis puts the pin in. The order says that the pin is blocked at once in each direction.
    // No function exists today. Row B5.8 frees only a pair with the function "press": it gives this pair the function, and then the test fails.
    [NativeManifoldFact]
    [Trait(Mark, "B5.8")]
    public async Task The_Pressed_Pin_Of_The_Hinge_Box_Is_Stuck()
    {
        using var objects = new PlantedObjects();
        await Knuckle(objects, 8, 2.989);

        await Stuck(objects);
    }

    // A block of 5 x 5 x 0.8 rests on a block of 10 x 10 x 0.6 and nothing holds it. Its centre is at 0.3 + 0.4, so in doubles its lower
    // face is 6E-17 under the face at 0.3. The pair check takes this as a contact, and the order as an overlap that blocks each move.
    [NativeManifoldFact]
    [Trait(Mark, "B1.5")]
    public async Task A_Block_That_Rests_On_Another_Is_Stuck_By_The_Rounding()
    {
        using var objects = new PlantedObjects();
        await objects.Made(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 0.6 });
        await objects.Moved(await objects.Made(new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 0.8 }), 0, 0, 0.3 + 0.4);

        Assert.Equal(PairClass.Touching, Assert.Single((await objects.Asked<InterferenceInfo>(new CheckInterferenceQuery())).Pairs).Class);
        await Stuck(objects);
    }

    // A round knuckle of 7 along z with its hole, and the pin of 3.000 and 30 long through it.
    private static async Task Knuckle(PlantedObjects objects, double length, double hole)
    {
        await objects.Cut(await objects.Bar(7, 0, 0, 0, length), await objects.Bar(hole, 0, 0, -1, length + 1));
        await objects.Bar(3, 0, 0, -8, 22);
    }

    private static async Task Stuck(PlantedObjects objects)
    {
        var info = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());
        Assert.False(info.Complete);
        Assert.All(info.Stuck.SelectMany(part => part.Blocks), block => Assert.Equal(0, block.Distance));
    }

    private static async Task NoOrder(PlantedObjects objects)
        => Assert.Equal(DiagnosticCodes.CheckWorkLimit, (await objects.Session.Query<AssemblyOrderInfo>(new CheckAssemblyOrderQuery())).Error?.Code);
}
