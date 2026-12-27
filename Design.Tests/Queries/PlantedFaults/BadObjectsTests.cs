using Design.Core.Commands;
using Design.Core.Fasteners;
using Design.Contracts.Fasteners;
using Design.Core.Queries;
using Design.Kernel;
using Design.Tests.Geometry;

namespace Design.Tests.Queries.PlantedFaults;

// Rows P0.275 (TASK-0801) and B1.5 (TASK-0667, ADR-0305). Each bad object here had the word "good" before ADR-0305. Now a check refuses it, or it
// says that it does not know. Beside each bad object there is a good one that is nearly the same, and it keeps its "good".
public sealed class BadObjectsTests
{
    private const string Pass = CheckScrewsQueryHandler.Pass, Fail = CheckScrewsQueryHandler.Fail, Undecided = CheckScrewsQueryHandler.Undecided;

    private static async Task<ScrewCheck> Screw(PlantedObjects objects)
        => Assert.Single((await objects.Asked<ScrewChecksInfo>(new CheckScrewsQuery())).Screws);

    private static async Task<string> Tool(PlantedObjects objects, Guid screw, double length = 25)
        => (await objects.Asked<ToolAccessInfo>(new CheckToolAccessQuery { ScrewId = screw, Diameter = 4, Length = length })).Outcome;

    private static Task<AssemblyOrderInfo> Order(PlantedObjects objects) => objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery());

    // W2: a wedge of 40 x 40 is 0.8 high at its ridge and thinner at each other place. Its three large faces meet at two sharp edges.
    [NativeManifoldFact]
    public async Task A_Wedge_Thinner_Than_The_Limit_Has_No_Known_Wall()
    {
        using var objects = new PlantedObjects();
        await objects.Profile(40, (0, 0), (40, 0), (20, 0.8));

        var (wall, _, info) = await objects.Measures();

        Assert.Equal((LimitCheck.Undecided, 40), (wall.Outcome, Assert.Single(info.Walls).Thickness!.Value));
    }

    // W3: two blocks of 10 that hold together by one edge, or by one corner. The material has no thickness there. With a third block between
    // them, the same edge is in the material.
    [NativeManifoldTheory]
    [InlineData(0, false, LimitCheck.Undecided)]
    [InlineData(10, false, LimitCheck.Undecided)]
    [InlineData(0, true, LimitCheck.Pass)]
    public async Task Two_Blocks_That_Hold_By_One_Edge_Have_No_Known_Wall(double z, bool filled, string word)
    {
        using var objects = new PlantedObjects();
        var both = await objects.Joined(await objects.Block(0, 10, 0, 10, 0, 10), await objects.Block(10, 20, 10, 20, z, z + 10));
        if (filled)
            await objects.Joined(both, await objects.Block(10, 20, 0, 10, 0, 10));

        var (wall, _, info) = await objects.Measures();

        Assert.Equal((word, 10), (wall.Outcome, Assert.Single(info.Walls).Thickness!.Value));
    }

    // W3: a notch of 40 degrees goes down from the top of a block. At 0 its tip lies in the bottom, and the two halves hold by one edge. At 0.005 the
    // two faces are nearer than the length value of the app, so no thickness is given. At 0.02 the thin place is measured.
    [NativeManifoldTheory]
    [InlineData(0, LimitCheck.Undecided, 10)]
    [InlineData(0.005, LimitCheck.Undecided, 10)]
    [InlineData(0.02, LimitCheck.Fail, 0.02)]
    [InlineData(2, LimitCheck.Pass, 2)]
    public async Task A_Notch_That_Goes_Down_To_The_Bottom_Has_No_Known_Wall(double tip, string word, double thickness)
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(-20, 20, 0, 10, 0, 10), await objects.Moved(await objects.Profile(12, (0, tip), (4, tip + 11), (-4, tip + 11)), 0, 0, -1));

        var (wall, _, info) = await objects.Measures();

        Assert.Equal((word, thickness), (wall.Outcome, Math.Round(Assert.Single(info.Walls).Thickness!.Value, 9)));
    }

    // Finding E292 (P0.504): two parallel faces at 0.01 or less are nearer than the length value of the app. The check left this wall out and said
    // "pass". A plate has no other thin place, and the second body is a box whose wall is as thin as the plate.
    [NativeManifoldTheory]
    [InlineData(0.005, false, LimitCheck.Undecided)]
    [InlineData(0.0099, true, LimitCheck.Undecided)]
    [InlineData(0.0101, true, LimitCheck.Fail)]
    public async Task A_Wall_Of_A_Hundredth_Does_Not_Pass(double thickness, bool box, string word)
    {
        using var objects = new PlantedObjects();
        var body = await objects.Block(0, 20, 0, 20, 0, box ? 20 : thickness);
        if (box)
            await objects.Cut(body, await objects.Block(thickness, 15, 5, 15, 5, 21));

        var (wall, _, _) = await objects.Measures();

        Assert.Equal(word, wall.Outcome);
    }

    // Item 2.2: the search of the pinched places has its own limit, so it takes nothing from the search of the walls. Above its limit the wall is still
    // measured, and the answer is not complete.
    [NativeManifoldFact]
    public async Task The_Search_Of_The_Pinched_Places_Has_Its_Own_Limit()
    {
        using var objects = new PlantedObjects();
        var tree = Tree(await objects.Solid(await objects.Made(new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 5 })));
        const long limit = 100;

        var wall = CheckWallsAndGapsQueryHandler.Thinnest(tree, new NearestPoints.WorkCount(limit), CancellationToken.None);
        var cut = CheckWallsAndGapsQueryHandler.Thinnest(tree, new NearestPoints.WorkCount(limit), CancellationToken.None, pinchedLimit: limit);

        Assert.Null(PinchedPlaces.Any(tree, new NearestPoints.WorkCount(limit)));
        Assert.Equal((25, true), (wall!.Pair!.Value.Squared.ToDouble(), wall.Complete));
        Assert.Equal((25, false), (cut!.Pair!.Value.Squared.ToDouble(), cut.Complete));
    }

    // Item 2.2: a plate with holes stays far under that limit.
    [NativeManifoldFact]
    public async Task A_Plate_With_Holes_Has_No_Pinched_Place()
    {
        using var objects = new PlantedObjects();
        var plate = await objects.Cut(await objects.Block(0, 40, 0, 20, 0, 5), await objects.Bar(5, 10, 10, -1, 6), await objects.Bar(5, 30, 10, -1, 6));
        var work = new NearestPoints.WorkCount(PinchedPlaces.WorkLimit);

        Assert.False(PinchedPlaces.Any(Tree(await objects.Solid(plate)), work));
        Assert.InRange(work.Used, 1, PinchedPlaces.WorkLimit / 50);
    }

    private static NearestPoints.Tree Tree(KernelSolid solid) => new([.. solid.Polygons.Select(polygon => new NearestPoints.Piece(polygon.Vertices))]);

    // W3: two ridges that cross. The two bodies meet on an edge of each one, away from its middle, and no corner is there.
    [Theory]
    [InlineData(0, true)]
    [InlineData(0.001, false)]
    public void Two_Ridges_That_Cross_Are_A_Pinched_Place(double gap, bool pinched)
    {
        IEnumerable<NearestPoints.Piece> Ridge(Func<double, double, double, Vector3R> at)
            => [new([at(-5, 0, 0), at(5, 0, 0), at(5, 9, 5), at(-5, 9, 5)]), new([at(5, 0, 0), at(-5, 0, 0), at(-5, -9, 5), at(5, -9, 5)])];
        NearestPoints.Piece[] pieces = [.. Ridge((x, y, z) => Vector3R.FromDoubles(x, y, -z)), .. Ridge((x, y, z) => Vector3R.FromDoubles(y + 2, x - 1, z + gap))];

        // The two free ends of each ridge are no pinched place: each fan is one.
        Assert.Equal(pinched, PinchedPlaces.Any(new NearestPoints.Tree(pieces), new NearestPoints.WorkCount(long.MaxValue)));
    }

    // R-0114: a face of the rounding only, whose three corners are one point in doubles. It is beside an edge and it holds no other place.
    [Fact]
    public void A_Speck_Of_The_Rounding_Is_No_Pinched_Place()
    {
        var (speck, small) = (Vector3R.FromDoubles(5, 4, 2), Rational.FromDouble(1e-30));
        NearestPoints.Piece[] pieces =
        [
            new([Vector3R.FromDoubles(-5, 0, 0), Vector3R.FromDoubles(5, 0, 0), Vector3R.FromDoubles(5, 9, 5), Vector3R.FromDoubles(-5, 9, 5)]),
            new([speck, speck + (Vector3R.FromDoubles(0, 1, 0) * small), speck + (Vector3R.FromDoubles(0, 0, 1) * small)]),
        ];

        Assert.False(PinchedPlaces.Any(new NearestPoints.Tree(pieces), new NearestPoints.WorkCount(long.MaxValue)));
    }

    // W3: a notch whose two walls pass beside each other along the bottom. The bottom goes through under both walls only from 4 to 8, between two corners of
    // the walls. The two ends of that part and the middle of each whole edge look sound.
    [Theory]
    [InlineData(0, true)]
    [InlineData(0.001, false)]
    public void A_Pinched_Part_Between_Two_Corners_Is_Found(double gap, bool pinched)
    {
        NearestPoints.Piece Piece(params (double X, double Y, double Z)[] corners) => new([.. corners.Select(at => Vector3R.FromDoubles(at.X, at.Y, at.Z))]);
        NearestPoints.Piece[] pieces =
        [
            Piece((0, gap, 0), (0, gap, 8), (4, 11, 8), (4, 11, 0)),
            Piece((-4, 11, 4), (-4, 11, 20), (0, gap, 20), (0, gap, 4)),
            Piece((0, 0, 0), (10, 0, 0), (10, 0, 7), (0, 0, 4)),
            Piece((-10, 0, 20), (-10, 0, 5), (0, 0, 8), (0, 0, 20)),
            Piece((-10, 0, 4), (0, 0, 4), (10, 0, 7), (10, 0, 8), (0, 0, 8), (-10, 0, 5)),
        ];

        Assert.Equal(pinched, PinchedPlaces.Any(new NearestPoints.Tree(pieces), new NearestPoints.WorkCount(long.MaxValue)));
    }

    // S2: the turn of an M5 is 0.8. A screw of 10.5 goes through 10 of plate, so 0.5 of it is in the tapped hole. With 10.8 it has one turn, and that is less than two diameters.
    [NativeManifoldTheory]
    [InlineData(10.5, Fail)]
    [InlineData(10.79, Fail)]
    [InlineData(10.8, Undecided)]
    public async Task A_Screw_That_Holds_By_Less_Than_One_Turn_Fails(double length, string word)
    {
        using var objects = new PlantedObjects();
        await objects.Tapped(-15, -5);
        await objects.Screwed(length);

        var check = await Screw(objects);

        Assert.Equal((word, Math.Round(length - 10, 9)), (check.Outcome, Math.Round(check.Engagement, 9)));
    }

    // S2: two plates of 0.6 with an air of 1 between them. The screw is in 1.2 of tapped hole, and no plate holds one whole turn.
    [NativeManifoldFact]
    public async Task Two_Thin_Plates_Do_Not_Make_One_Turn()
    {
        using var objects = new PlantedObjects();
        await objects.Tapped(-5.6, -5);
        await objects.Tapped(-7.2, -6.6);
        await objects.Screwed(16);

        var check = await Screw(objects);

        Assert.Equal((Fail, 1.2), (check.Outcome, Math.Round(check.Engagement, 9)));
    }

    // S2: a slot cuts the block of a tapped hole of 15 across the axis, and two legs of the hole are left. No leg of 0.4 holds one whole turn.
    [NativeManifoldTheory]
    [InlineData(0.4, Fail)]
    [InlineData(5, Pass)]
    public async Task Two_Legs_Of_One_Hole_Do_Not_Make_One_Turn(double leg, string word)
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Tapped(-20, -5), await objects.Block(-10, 10, -10, 10, -20 + leg, -5 - leg));
        await objects.Screwed(30);

        var check = await Screw(objects);

        Assert.Equal((word, 2 * leg), (check.Outcome, Math.Round(check.Engagement, 9)));
    }

    // S2: the block of a tapped hole of 4.2 is cut away beside the axis. A cut at 2 opens the hole on that side, so the thread can hold or not. When
    // the cut goes down to -14 only, the lower half of the hole is whole.
    [NativeManifoldTheory]
    [InlineData(2, -26, Undecided)]
    [InlineData(-1.5, -26, Undecided)]
    [InlineData(3, -26, Pass)]
    [InlineData(2, -14, Pass)]
    public async Task A_Tapped_Hole_That_Is_Open_On_A_Side_Has_No_Known_Thread(double side, double bottom, string word)
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Tapped(-25, -5), await objects.Block(side, 21, -21, 21, bottom, -4));
        await objects.Screwed(30);

        var check = await Screw(objects);

        Assert.Equal((word, word == Pass), (check.Outcome, check.Fault is null));
    }

    // S2: the end of one screw goes down in the air under its tapped block, and a second screw goes across it from the side. The two axes meet at 0,
    // and at 5.4 the two shanks of 5 pass beside each other.
    [NativeManifoldTheory]
    [InlineData(0, Undecided)]
    [InlineData(4.8, Undecided)]
    [InlineData(5.4, Pass)]
    public async Task Two_Screws_That_Cross_Have_No_Known_Space(double y, string word)
    {
        using var objects = new PlantedObjects();
        await objects.Tapped(-15, -5);
        await objects.Screwed(30);
        var block = await objects.Made(new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 8 });
        var holed = await objects.Made(new HoleCommand { BodyId = block, FeatureId = block, Element = "+x", X = 5, Y = y, Z = 0, Diameter = 4.2 });
        var placed = await objects.Moved(holed, 13, 0, -20);
        await objects.Made(new AddScrewCommand { BodyId = placed, HoleFeatureId = holed, HoleElement = "wall", SeatFeatureId = block, SeatElement = "+x", Size = "M5", Length = 30, Head = ScrewRecord.SocketHead }, "screwId");

        var checks = (await objects.Asked<ScrewChecksInfo>(new CheckScrewsQuery())).Screws;

        Assert.Equal(2, checks.Count);
        Assert.All(checks, check => Assert.Equal((word, word == Pass), (check.Outcome, check.Fault is null)));
    }

    // S2, the finding R-0110: a round bar of 4.2 has the diameter of a tapped hole, and its round face turns outward. A square hole goes through it. The
    // screw does not hold in it: its shank goes into the bar.
    [NativeManifoldTheory]
    [InlineData(false, Fail)]
    [InlineData(true, Pass)]
    public async Task A_Round_Bar_Is_No_Tapped_Hole(bool tapped, string word)
    {
        using var objects = new PlantedObjects();
        if (tapped)
            await objects.Tapped(-15, -5);
        else
            await objects.Cut(await objects.Bar(4.2, 0, 0, -15, -5), await objects.Block(-1.25, 1.25, -1.25, 1.25, -16, -4));
        await objects.Screwed(25);

        var check = await Screw(objects);

        Assert.Equal((word, tapped ? 10 : 0), (check.Outcome, Math.Round(check.Engagement, 9)));
    }

    // Item 3.2: the tapped hole opens as a cone of 45 degrees at its end, 0.4 high. The shank goes through the cone, and that is the cone of the thread.
    [NativeManifoldFact]
    public async Task The_Cone_At_The_End_Of_A_Tapped_Hole_Is_No_Obstacle()
    {
        using var objects = new PlantedObjects();
        var cone = await objects.Made(new CreateConeCommand { Radius = 3.5, Height = 3.5 });
        await objects.Cut(await objects.Tapped(-17, -5), await objects.Moved(cone, 0, 0, -18 + (3.5 / 2)));
        await objects.Screwed(25);

        var check = await Screw(objects);

        Assert.Equal((Pass, 11.6), (check.Outcome, Math.Round(check.Engagement, 6)));
    }

    // S3: a wall on the plate stands at 3.5 from the axis, and the largest head has a radius of 4.36 (ADR-0875). At 4.36 the wall touches the head only.
    [NativeManifoldTheory]
    [InlineData(3.5, false)]
    [InlineData(4.25, false)]
    [InlineData(4.36, true)]
    public async Task A_Head_That_Enters_A_Wall_Beside_It_Is_Not_Seated(double wall, bool seated)
    {
        using var objects = new PlantedObjects();
        await objects.Tapped(-15, -5);
        await objects.Screwed(25);
        await objects.Block(wall, 10, -10, 10, 5, 15);

        var check = await Screw(objects);

        Assert.Equal((seated ? Pass : Fail, seated), (check.Outcome, check.HeadSeated));
    }

    // S4: a bar between the two plates stands at 1.0 from the axis, and the shank has a radius of 2.5. At 2.5 the bar touches the shank only.
    [NativeManifoldTheory]
    [InlineData(1, true)]
    [InlineData(2.5, false)]
    public async Task A_Shank_That_Enters_A_Bar_Beside_Its_Axis_Fails(double side, bool enters)
    {
        using var objects = new PlantedObjects();
        await objects.Tapped(-25, -15);
        await objects.Screwed(35);
        var bar = await objects.Block(side, 10, -10, 10, -15, -5);

        var check = await Screw(objects);

        Assert.Equal(enters ? Fail : Pass, check.Outcome);
        Assert.Equal(enters, check.Bodies.Any(crossing => crossing.BodyId == bar && crossing.Class == ScrewTable.Overlap));
    }

    // T2: the plate has a closed room above the screw, in one piece with it. The tool has its place in the room, but no opening lets it in. When
    // one side of the room is open and as wide as the tool, the tool comes in from the side. When the opening is lower than the tool, it does not.
    [NativeManifoldTheory]
    [InlineData(15, 40, Undecided)]
    [InlineData(25, 40, Pass)]
    [InlineData(25, 30, Undecided)]
    public async Task A_Tool_In_A_Room_Needs_An_Opening(double side, double top, string word)
    {
        using var objects = new PlantedObjects();
        var (plate, screw) = await objects.Screwed(8);
        var room = await objects.Cut(await objects.Block(-20, 20, -20, 20, 5, 45), await objects.Block(-15, 15, -15, 15, 0, 40), await objects.Block(-15, side, -5, 5, 0, top));
        await objects.Joined(plate, room);

        Assert.Equal(word, await Tool(objects, screw));
    }

    // T2: a mesh closes the only opening of the room. The check knows its box only, and the box is a block on the way of the tool.
    [NativeManifoldTheory]
    [InlineData(-20, Undecided)]
    [InlineData(30, Pass)]
    public async Task A_Mesh_Before_The_Opening_Closes_The_Room(float y, string word)
    {
        using var objects = new PlantedObjects();
        var (plate, screw) = await objects.Screwed(8);
        var room = await objects.Cut(await objects.Block(-20, 20, -20, 20, 5, 45), await objects.Block(-15, 15, -15, 15, 0, 40), await objects.Block(-15, 25, -5, 5, 0, 40));
        await objects.Joined(plate, room);
        await objects.MeshCube(20, y, 5, 40);

        Assert.Equal(word, await Tool(objects, screw));
    }

    // T3: the material of a cap in one piece with the plate starts at the top of the head (z = 10). No face of it is in the cylinder of the
    // tool, and the cylinder is full of material.
    [NativeManifoldFact]
    public async Task A_Tool_In_The_Middle_Of_Material_Fails()
    {
        using var objects = new PlantedObjects();
        var (plate, screw) = await objects.Screwed(8);
        await objects.Joined(plate, await objects.Cut(await objects.Block(-20, 20, -20, 20, 5, 45), await objects.Block(-4.5, 4.5, -4.5, 4.5, 0, 10)));

        Assert.Equal(Fail, await Tool(objects, screw));
    }

    // The tool of 25 is in a well with an open side above z = 38 only, under a roof at z = 65. It goes up by 28 at most, and then out by the side.
    [NativeManifoldTheory]
    [InlineData(65, Pass)]
    [InlineData(60, Undecided)]
    public async Task A_Tool_Can_Go_Up_And_Then_Out_By_The_Side(double roof, string word)
    {
        using var objects = new PlantedObjects();
        var (_, screw) = await objects.Screwed(8);
        await objects.Cut(await objects.Block(-20, 20, -20, 20, 5, 80), await objects.Block(-10, 10, -10, 10, 0, roof), await objects.Block(-10, 30, -10, 10, 38, roof));

        Assert.Equal(word, await Tool(objects, screw));
    }

    // O4: a lid of 63.25 in a groove of 63.25 is pinched between two walls. Each number is exact in binary, so the two bodies touch and share no
    // volume. A lid that is 0.125 smaller touches one wall and the floor of the groove, and it leaves.
    [NativeManifoldTheory]
    [InlineData(1.625, true)]
    [InlineData(1.75, false)]
    public async Task A_Lid_Pinched_Between_Two_Walls_Has_No_Known_Order(double side, bool pinched)
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(0, 106, 0, 66.5, 30, 37), await objects.Block(-10, 110, 1.625, 64.875, 32.5, 40));
        await objects.Block(2, 106, side, 64.875, 32.5, 35);

        var order = await Order(objects);

        Assert.Equal((pinched ? Undecided : Pass, !pinched), (order.Outcome, order.Complete));
        Assert.Equal(pinched, order.Fault?.Contains("no gap", StringComparison.Ordinal) ?? false);
        Assert.Empty(order.Stuck);
    }

    // O4: a block can go to +x, where it slides between two walls with no gap, and to each other side, where nothing is. It leaves by a side with a gap.
    [NativeManifoldFact]
    public async Task A_Block_With_Another_Way_Out_Does_Not_Take_The_Pinched_One()
    {
        using var objects = new PlantedObjects();
        var lid = await objects.Block(0, 10, 0, 10, 0, 10);
        await objects.Cut(await objects.Block(20, 40, -10, 20, -5, 10), await objects.Block(19, 41, 0, 10, 0, 11));

        var order = await Order(objects);

        Assert.Equal((Pass, true), (order.Outcome, order.Complete));
        Assert.NotEqual((lid, "+x"), (order.Steps[0].BodyIds[0], order.Steps[0].Direction));
    }

    // O4: a bar with a square section stands on one edge in a V, in a closed channel. At 8 its upper edge touches the roof of the channel. A move to the side
    // enters a side of the V, so nothing opens the two contacts.
    [NativeManifoldTheory]
    [InlineData(8, Undecided)]
    [InlineData(9, Pass)]
    public async Task A_Bar_Between_A_V_And_A_Roof_Is_Pinched(double roof, string word)
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(-12, 12, -4, 12, 0, 20), await objects.Moved(await objects.Profile(30, (0, 0), (8, 4), (8, roof), (-8, roof), (-8, 4)), 0, 0, -5));
        await objects.Moved(await objects.Profile(10, (0, 0), (4, 4), (0, 8), (-4, 4)), 0, 0, 5);

        Assert.Equal(word, (await Order(objects)).Outcome);
    }

    // O4: the bar leaves its box by one side only, and its lower edge passes on the ridge of a sill. The two edges meet for one moment, and the check does not judge it.
    [NativeManifoldTheory]
    [InlineData(0, Undecided)]
    [InlineData(-0.5, Pass)]
    public async Task A_Bar_That_Passes_On_A_Ridge_Has_No_Known_Gap(double ridge, string word)
    {
        using var objects = new PlantedObjects();
        await objects.Joined(
            await objects.Profile(20, (-10, -6), (14, -6), (14, -2), (12, -2), (10, ridge), (8, -2), (-8, -2), (-8, 12), (14, 12), (14, 16), (-10, 16)),
            await objects.Block(-10, 14, -6, 16, -5, 0), await objects.Block(-10, 14, -6, 16, 20, 25));
        await objects.Moved(await objects.Profile(10, (0, 0), (4, 4), (0, 8), (-4, 4)), 0, 0, 5);

        Assert.Equal(word, (await Order(objects)).Outcome);
    }

    // O3: the plate has a roof in one piece with it, 3 above the head. The screw is 25 long with its head, so it can never come to its hole. No
    // tapped plate is under it: with one, the order passes the limit of its sweep and gives no answer.
    [NativeManifoldTheory]
    [InlineData(0, Undecided)]
    [InlineData(6, Undecided)]
    [InlineData(10, Pass)]
    public async Task An_Assembly_Whose_Screw_Cannot_Come_In_Has_No_Known_Order(double opening, string word)
    {
        using var objects = new PlantedObjects();
        var (plate, screw) = await objects.Screwed(20);
        var post = await objects.Block(-25, -20, -20, 20, -5, 15);
        var roof = await objects.Block(-25, 20, -20, 20, 13, 15);
        if (opening > 0)
            roof = await objects.Cut(roof, await objects.Block(-opening / 2, opening / 2, -opening / 2, opening / 2, 12, 16));
        await objects.Joined(plate, post, roof);
        await objects.Block(12, 18, -5, 5, 15, 20);

        var order = await Order(objects);

        Assert.Equal((word, word == Pass), (order.Outcome, order.Complete));
        Assert.Equal(word != Pass, order.Fault?.Contains($"{screw}", StringComparison.Ordinal) ?? false);
    }

    // O3: two screws in one hole. Each one alone comes in.
    [NativeManifoldFact]
    public async Task Two_Screws_In_One_Hole_Have_No_Known_Order()
    {
        using var objects = new PlantedObjects();
        var (plate, _) = await objects.Screwed(20);
        await objects.Block(12, 18, -5, 5, 15, 20);
        var first = Assert.Single(await objects.Session.Read((document, _) => document.Screws.ToList()));
        await objects.Made(new AddScrewCommand { BodyId = plate, HoleFeatureId = plate, HoleElement = "wall", SeatFeatureId = first.Seat.FeatureId, SeatElement = "+z", Size = "M5", Length = 12, Head = ScrewRecord.SocketHead }, "screwId");

        var order = await Order(objects);

        Assert.Equal((Undecided, false), (order.Outcome, order.Complete));
    }

    // The way of the screw is free above its seat, and its tip is in a full block. The check of the screw refuses it, so it is not in the order.
    [NativeManifoldTheory]
    [InlineData(20, Undecided)]
    [InlineData(12, Pass)]
    public async Task A_Screw_In_Full_Material_Has_No_Known_Order(double length, string word)
    {
        using var objects = new PlantedObjects();
        var (_, screw) = await objects.Screwed(length);
        await objects.Block(-5, 5, -5, 5, -15, -10);

        var order = await Order(objects);

        Assert.Equal(word, order.Outcome);
        Assert.Equal(word != Pass, order.Fault?.Contains($"{screw}", StringComparison.Ordinal) ?? false);
    }

    // The plate has a wall on it, in one piece with it. The shank of the screw of the wall goes across the axis of the screw of the plate. With the short screw it stops before.
    [NativeManifoldTheory]
    [InlineData(25, true)]
    [InlineData(8, false)]
    public async Task A_Screw_Under_Another_Screw_Has_No_Known_Way_Out(double length, bool held)
    {
        using var objects = new PlantedObjects();
        var plate = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 });
        var wall = await objects.Made(new CreateBoxCommand { SizeX = 5, SizeY = 16, SizeZ = 25 });
        var joined = await objects.Joined(plate, await objects.Moved(wall, 17.5, 0, 17.5));
        var first = await objects.Made(new HoleCommand { BodyId = joined, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 5.5 });
        var second = await objects.Made(new HoleCommand { BodyId = first, FeatureId = wall, Element = "+x", X = 20, Y = 0, Z = 20, Diameter = 5.5 });
        var screws = new List<Guid>();
        foreach (var (hole, seat, element, own) in new[] { (first, plate, "+z", 8), (second, wall, "+x", length) })
        {
            screws.Add(await objects.Made(new AddScrewCommand
            {
                BodyId = second, HoleFeatureId = hole, HoleElement = "wall", SeatFeatureId = seat, SeatElement = element, Size = "M5", Length = own, Head = ScrewRecord.SocketHead,
            }, "screwId"));
        }

        Assert.Equal(held ? screws[0] : null, await objects.HeldScrew(second));
    }

    // Item 6: a block that rests on another block with the rounding of 6E-17 is free. A true overlap of 0.02 beside the same layer stops it.
    [NativeManifoldTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Small_True_Overlap_Beside_A_Layer_Of_Rounding_Stops_A_Block(bool bump)
    {
        using var objects = new PlantedObjects();
        var plate = await objects.Made(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 0.6 });
        if (bump)
            await objects.Joined(plate, await objects.Block(-0.01, 0.01, -0.01, 0.01, 0, 0.32));
        await objects.Moved(await objects.Made(new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 0.8 }), 0, 0, 0.3 + 0.4);

        Assert.Equal(!bump, (await Order(objects)).Complete);
    }
}
