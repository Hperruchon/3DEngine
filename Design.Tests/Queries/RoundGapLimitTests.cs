using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Fits;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Queries;

// ADR-0403 (row P0.504, TASK-0811): the word of a gap holds for the true round faces, and one function gives it to CheckInterference and to
// CheckWallsAndGaps. ADR-0403 names this file in enforced-by. Each true gap comes from the sizes of the case and not from the drawing. A bar that
// turns by half a facet has the middle of a facet toward the block, so the drawing shows the largest false gap.
public sealed class RoundGapLimitTests
{
    private const double HalfFacet = Math.PI / 64;

    private static Task<Guid> Turned(PlantedObjects objects, Guid body, double angle)
        => objects.Made(new RotateCommand { BodyId = body, Qw = Math.Cos(angle / 2), Qx = 0, Qy = 0, Qz = Math.Sin(angle / 2) });

    private static Task<Guid> Common(PlantedObjects objects, Guid first, Guid second)
        => objects.Made(new IntersectCommand { FirstBodyId = first, SecondBodyId = second });

    // The word of CheckInterference for the two bodies of the Document.
    private static async Task<string> PairWord(PlantedObjects objects, double limit)
    {
        var gaps = (await objects.Asked<InterferenceInfo>(new CheckInterferenceQuery { GapRequirementId = await objects.Limit(limit) })).Gaps!;
        Assert.Equal(gaps.Outcome, Assert.Single(gaps.Items).Outcome);
        return gaps.Outcome;
    }

    // The word of each of the two checks. They are the same. The search of the walls of a ball or of two shafts is above one second, so their tests
    // ask the pair only.
    private static async Task<string> Word(PlantedObjects objects, double limit)
    {
        var rule = await objects.Limit(limit);
        var pairs = (await objects.Asked<InterferenceInfo>(new CheckInterferenceQuery { GapRequirementId = rule })).Gaps!;
        var walls = Assert.Single((await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { GapRequirementId = rule })).Limits);
        var item = Assert.Single(pairs.Items);
        Assert.Equal(item, Assert.Single(walls.Items));
        Assert.Equal((item.Outcome, item.Outcome), (pairs.Outcome, walls.Outcome));
        return item.Outcome;
    }

    // Finding E290: each limit is between the true gap and the gap of the drawing, or it is above the true gap by less than the depth of the
    // facets, so the check does not know. The drawing passed each one. The depth of the facet is 0.1205 for the radius 100.
    [NativeManifoldTheory]
    [InlineData(100, 0, 0.07)]
    [InlineData(100, -0.04, 0.07)]
    [InlineData(15, 0.2, 0.21)]
    public async Task A_Shaft_Beside_A_Plate_Does_Not_Pass_With_The_Gap_Of_Its_Drawing(double radius, double gap, double limit)
    {
        using var objects = new PlantedObjects();
        await Turned(objects, await objects.Bar(2 * radius, 0, 0, -10, 10), HalfFacet);
        await objects.Block(radius + gap, radius + 30, -20, 20, -10, 10);

        Assert.Equal(LimitCheck.Undecided, await Word(objects, limit));
    }

    [NativeManifoldFact]
    public async Task Two_Shafts_In_Contact_Do_Not_Pass()
    {
        using var objects = new PlantedObjects();
        await Turned(objects, await objects.Bar(200, 0, 0, -10, 10), HalfFacet);
        var second = await Turned(objects, await objects.Made(new CreateCylinderCommand { Radius = 100, Height = 20 }), HalfFacet);
        await objects.Moved(second, 200, 0, 0);

        Assert.Equal(LimitCheck.Undecided, await PairWord(objects, 0.2));
    }

    // The true gap 0.1001 of a ball of 20 against the limit 0.1: the centre and the radius decide, and the drawing with its depth does not.
    [NativeManifoldFact]
    public async Task The_Centre_Of_A_Ball_Decides()
    {
        using var objects = new PlantedObjects();
        await objects.Made(new CreateSphereCommand { Radius = 20 });
        await Turned(objects, await objects.Moved(await objects.Made(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), 25.1001, 0, 0), HalfFacet);

        Assert.Equal(LimitCheck.Pass, await PairWord(objects, 0.1));
    }

    // The plate touches the ball at the middle of a facet, so the gap of the drawing is 0.2402.
    [NativeManifoldFact]
    public async Task A_Ball_On_A_Plate_Does_Not_Pass()
    {
        using var objects = new PlantedObjects();
        await objects.Made(new CreateSphereCommand { Radius = 100 });
        var plate = await objects.Moved(await objects.Made(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), 105, 0, 0);
        await Turned(objects, await objects.Made(new RotateCommand { BodyId = plate, Qw = Math.Cos(HalfFacet / 2), Qx = 0, Qy = Math.Sin(HalfFacet / 2), Qz = 0 }), HalfFacet);

        Assert.Equal(LimitCheck.Undecided, await PairWord(objects, 0.2));
    }

    // The gap of a hole is larger than its drawing, and the gap of its shaft is smaller. The true gap is 0.4, and the depths are 0.0361 and 0.0366.
    [NativeManifoldTheory]
    [InlineData(0.3, LimitCheck.Pass)]
    [InlineData(0.38, LimitCheck.Undecided)]
    [InlineData(0.42, LimitCheck.Fail)]
    public async Task A_Shaft_In_A_Hole_Has_The_Word_Of_Its_True_Gap(double limit, string word)
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(0, 40, 0, 40, -5, 5), await objects.Bar(60.8, 0, 0, -6, 6));
        await Turned(objects, await objects.Bar(60, 0, 0, -10, 10), HalfFacet);

        Assert.Equal(word, await PairWord(objects, limit));
    }

    // Good parts whose flat faces are on the limit, beside a round face of the radius 40 or 100. The round face ends at the flat face, or it is far.
    [NativeManifoldTheory]
    [InlineData("the end of a shaft")]
    [InlineData("a flat arm on a shaft")]
    [InlineData("a box with round edges")]
    [InlineData("a plate with a hole")]
    public async Task Two_Flat_Faces_On_The_Limit_Pass_Beside_A_Large_Round_Face(string what)
    {
        using var objects = new PlantedObjects();
        if (what == "the end of a shaft")
        {
            await Turned(objects, await objects.Bar(200, 0, 0, -5, 5), HalfFacet);
            await objects.Block(-110, 110, -110, 110, 5.3, 9);
        }
        else if (what == "a flat arm on a shaft")
        {
            await objects.Joined(await objects.Bar(200, 0, 0, -5, 5), await objects.Block(0, 103, -1, 1, -4, 4));
            await objects.Block(103.3, 110, -100, 100, -10, 10);
        }
        else if (what == "a box with round edges")
        {
            var box = await objects.Made(new CreateBoxCommand { SizeX = 90, SizeY = 90, SizeZ = 20 });
            await objects.Made(new RoundEdgesCommand { BodyId = box, Edges = $"face:{box}:+x,face:{box}:+y", Radius = 40 });
            await objects.Block(45.3, 60, -45, 45, -10, 10);
        }
        else
        {
            await objects.Cut(await objects.Block(-130, 130, -110, 110, -5, 5), await objects.Bar(200, 0, 0, -6, 6));
            await objects.Block(105, 120, -5, 5, 5.3, 12);
        }

        Assert.Equal(LimitCheck.Pass, await Word(objects, 0.3));
        Assert.Equal(LimitCheck.Fail, await Word(objects, 0.301));
    }

    // Finding E282: 13 - 12.8 is 0.1999999999999993 in doubles, and the gap is on its limit.
    [NativeManifoldFact]
    public async Task A_Gap_On_Its_Limit_Passes_In_The_Two_Checks()
    {
        using var objects = new PlantedObjects();
        await objects.Block(0, 12.8, 0, 10, 0, 10);
        await objects.Block(13, 20, 0, 10, 0, 10);

        Assert.Equal(LimitCheck.Pass, await Word(objects, 0.2));
        Assert.Equal(LimitCheck.Fail, await Word(objects, 0.2001));
    }

    // An overlap of flat parts, or of a shaft that goes in a plate, is sure. A shaft that is 0.02 in the drawing of its hole is 0.05 clear of it.
    [NativeManifoldTheory]
    [InlineData("two blocks", LimitCheck.Fail)]
    [InlineData("a shaft in a plate", LimitCheck.Fail)]
    [InlineData("a shaft in the drawing of its hole", LimitCheck.Undecided)]
    public async Task Only_An_Overlap_Of_The_True_Bodies_Fails(string what, string word)
    {
        using var objects = new PlantedObjects();
        if (what == "a shaft in the drawing of its hole")
        {
            await Turned(objects, await objects.Cut(await objects.Block(-110, 110, -110, 110, -5, 5), await objects.Bar(200, 0, 0, -6, 6)), HalfFacet);
            await objects.Bar(199.9, 0, 0, -10, 10);
        }
        else
        {
            await (what == "two blocks" ? objects.Block(-10, 10, -10, 10, -5, 5) : objects.Bar(20, 0, 0, -5, 5));
            await objects.Block(9.9, 20, -5, 5, -5, 5);
        }

        Assert.Equal(word, await Word(objects, 0.04));
    }

    // ADR-0403 item 3: the smallest gap of the drawing is 0.3, between two blocks on the limit. The drawing gives 0.3205 to the shaft, whose true gap
    // is 0.2, so its pair is the one that decides.
    // A flat cut that meets the round face at a small angle moves its sharp edge by more than the depth of a facet. The slice of the radius 100 is
    // 1.082 high: the block is 0.1 from its true edge and 0.921 from the drawn one. The last cut has a larger angle, and its word is sure.
    [NativeManifoldTheory]
    [InlineData(100, 1.5, 0.1, 0.5, LimitCheck.Undecided)]
    [InlineData(15, 1.5, 0.05, 0.15, LimitCheck.Undecided)]
    [InlineData(100, 5.5, 0.6, 0.3, LimitCheck.Pass)]
    public async Task The_Sharp_Edge_Of_A_Cut_Shaft_Decides(double radius, double facets, double gap, double limit, string word)
    {
        using var objects = new PlantedObjects();
        var (across, half) = (radius * Math.Cos(facets * 2 * HalfFacet), radius * Math.Sin(facets * 2 * HalfFacet));
        await Common(objects, await objects.Bar(2 * radius, 0, 0, -5, 5), await objects.Block(across, radius + 10, -radius, radius, -5, 5));
        await objects.Block(across - 1, radius + 1, half + gap, half + gap + 5, -5, 5);

        Assert.Equal(word, await Word(objects, limit));
    }

    // A round that comes out of a flat face at a small angle: its true surface goes past the drawn edge, over the flat face. It comes out by 1.082 or
    // 0.295. In the first case the true bodies share a place, and in the others the true gap is 0.016 and 0.0215.
    [NativeManifoldTheory]
    [InlineData(98.9177, 0, 0.05, 14.0981, 0.05)]
    [InlineData(98.9177, 0, 0.1, 14.0981, 0.1)]
    [InlineData(99.7053, 0.02771, 0.1, 6.5725, 0.1)]
    public async Task A_Round_That_Comes_Out_Of_A_Flat_Face_Decides(double face, double turn, double gap, double low, double limit)
    {
        using var objects = new PlantedObjects();
        await objects.Joined(await objects.Block(0, face, -60, 60, -5, 5), await Turned(objects, await objects.Bar(200, 0, 0, -8, 8), turn));
        await objects.Block(face + gap, face + 5, low, low + 20, -5, 5);

        Assert.Equal(LimitCheck.Undecided, await Word(objects, limit));
    }

    // A steep end goes across the inner edge, so the true corner is farther from the drawn one than the true edge. The true bodies share a place there.
    [NativeManifoldFact]
    public async Task The_Corner_Of_A_Round_That_Comes_Out_Of_A_Flat_Face_Decides()
    {
        using var objects = new PlantedObjects();
        var half = Math.Atan(4) / 2;
        var part = await objects.Joined(await objects.Block(0, 98.9177, -60, 60, -20, 20), await objects.Bar(200, 0, 0, -20, 20));
        var below = await objects.Made(new RotateCommand { BodyId = await objects.Block(-300, 300, -300, 300, -600, 0), Qw = Math.Cos(half), Qx = Math.Sin(half), Qy = 0, Qz = 0 });
        await Common(objects, part, await objects.Moved(below, 0, 14.2, 0));
        await objects.Block(98.9677, 104, 14.2, 20, 0, 5);

        Assert.Equal(LimitCheck.Undecided, await Word(objects, 0.05));
    }

    // The same flat face is on its limit far from the round, so its word is sure.
    [NativeManifoldFact]
    public async Task A_Flat_Face_Passes_Far_From_The_Round_That_Comes_Out_Of_It()
    {
        using var objects = new PlantedObjects();
        await objects.Joined(await objects.Block(0, 98.9177, -60, 60, -5, 5), await objects.Bar(200, 0, 0, -5, 5));
        await objects.Block(99.2177, 104, 40, 50, -5, 5);

        Assert.Equal(LimitCheck.Pass, await Word(objects, 0.3));
        Assert.Equal(LimitCheck.Fail, await Word(objects, 0.301));
    }

    // The drawing leaves a wall of 0.07 beside the hole, and the true hole removes it. The true gap of the first block is 3.07, and its drawn gap is
    // 0.2. The second block is in the drawn wall. The third wall is 2 thick and stays, so its word is sure.
    [NativeManifoldTheory]
    [InlineData(99.95, 100.15, LimitCheck.Undecided)]
    [InlineData(99.95, 99.93, LimitCheck.Undecided)]
    [InlineData(102, 102.2, LimitCheck.Fail)]
    public async Task A_Wall_That_The_True_Hole_Removes_Does_Not_Fail(double wall, double from, string word)
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(-120, wall, -120, 120, -5, 5), await Turned(objects, await objects.Bar(200, 0, 0, -6, 6), HalfFacet));
        await objects.Block(from, from + 5, -0.1, 0.1, -5, 5);

        Assert.Equal(word, await PairWord(objects, 1));
    }

    // The corner of the plate is 99.935 from the axis of a hole of 100. The drawing leaves a small sliver there, and the true hole removes all of it. The
    // drawn gap is 0.1156 and the true one is 27.5. The second corner is at 100.8 and stays.
    [NativeManifoldTheory]
    [InlineData(98.9844, 13.7525, LimitCheck.Undecided)]
    [InlineData(99.85, 13.8725, LimitCheck.Fail)]
    public async Task A_Corner_That_The_True_Hole_Removes_Does_Not_Fail(double x, double y, string word)
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(-120, x, -120, y, -5, 5), await Turned(objects, await objects.Bar(200, 0, 0, -6, 6), 0.08788));
        await objects.Block(x + 0.1156, x + 4, y - 0.4525, y + 0.3475, -5, 5);

        Assert.Equal(word, await PairWord(objects, 5));
    }

    // Two flat cuts at small angles make a point on the round face. The point goes out by more than each of its two edges: the block across it is
    // 0.05 from the true point and 1.19 from the drawn one.
    [NativeManifoldFact]
    public async Task The_Sharp_Point_Of_Two_Cuts_Decides()
    {
        using var objects = new PlantedObjects();
        var (turn, small) = (3 * HalfFacet, 0.15);
        var (across, half) = (100 * Math.Cos(turn), 100 * Math.Sin(turn));
        var slice = await Common(objects, await objects.Bar(200, 0, 0, -20, 20), await objects.Block(across, 110, -100, 100, -20, 20));
        var (cosine, sine) = (Math.Cos((Math.PI / 4) - (small / 2)), Math.Sin((Math.PI / 4) - (small / 2)));
        var below = await objects.Made(new RotateCommand { BodyId = await objects.Block(-300, 300, -300, 300, -300, 0), Qw = cosine, Qx = sine * Math.Sin(turn), Qy = -sine * Math.Cos(turn), Qz = 0 });
        await Common(objects, slice, await objects.Moved(below, across, half, 0));
        var height = (half * Math.Sqrt(0.5)) + 0.05;
        await objects.Made(new RotateCommand { BodyId = await objects.Block(80, 120, -30, 30, height, height + 5), Qw = Math.Cos(Math.PI / 8), Qx = -Math.Sin(Math.PI / 8), Qy = 0, Qz = 0 });

        Assert.Equal(LimitCheck.Undecided, await PairWord(objects, 0.2));
    }

    // The same sharp edge in CheckFits: it is 0.3 from a plate that it must never touch by less than 0.5, and the drawn edge is 1.12 from it.
    [NativeManifoldFact]
    public async Task A_Function_Is_Not_Good_Beside_The_Sharp_Edge_Of_A_Cut_Shaft()
    {
        using var objects = new PlantedObjects();
        var (across, plate) = (100 * Math.Cos(3 * HalfFacet), (100 * Math.Sin(3 * HalfFacet)) + 0.3);
        var slice = await Common(objects, await objects.Bar(200, 0, 0, -5, 5), await objects.Block(across, 110, -100, 100, -5, 5));
        var part = await objects.Joined(await objects.Block(60, 70, -20, plate - 0.502, -5, 5), await objects.Block(60, across, -20, 0, -5, 5), slice);
        var other = await objects.Block(50, 120, plate, plate + 5, -5, 5);
        await CheckFitsTests.Fit(objects, FitRecord.NeverTouch, 0.5, null, await CheckFitsTests.Face(objects, part, 'y', 1, plate - 0.502, 0.001), await CheckFitsTests.Face(objects, other, 'y', -1, plate));

        var line = Assert.Single((await CheckFitsTests.Check(objects)).Lines);

        Assert.Equal(("not-verified", FitReason.RoundFaceNear), (line.Verdict, line.Reason));
    }

    // The tip of a bar with an end on a slope is 0.0439 below a plate. The slope and the other end do not touch, so they make no corner with a facet.
    [NativeManifoldFact]
    public async Task The_Tip_Of_A_Bar_With_A_Slope_Passes()
    {
        using var objects = new PlantedObjects();
        var slope = 0.75;
        var below = await objects.Made(new RotateCommand { BodyId = await objects.Block(-400, 400, -400, 400, -800, 0), Qw = Math.Cos(slope / 2), Qx = 0, Qy = Math.Sin(slope / 2), Qz = 0 });
        await Common(objects, await objects.Bar(20, 0, 0, -20, 20), below);
        var top = 10 * Math.Tan(slope);
        await objects.Block(-20, 20, -20, 20, top + 0.0439, top + 5);

        Assert.Equal(LimitCheck.Pass, await Word(objects, 0.001));
    }

    // The two tips of a hole that is open at a side. The drawing brings them 0.8 nearer: the true gap is 1.073 and the drawn gap 0.252.
    [NativeManifoldFact]
    public async Task The_Tips_Of_An_Open_Hole_Do_Not_Fail_With_The_Gap_Of_Their_Drawing()
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(-110, 100 * Math.Cos(3 * HalfFacet), -110, 110, -5, 5), await objects.Bar(200, 0, 0, -6, 6));
        await objects.Block(98, 105, -13.6, 13.6, -5, 5);

        Assert.Equal(LimitCheck.Undecided, await Word(objects, 0.9));
    }

    // The crossings with a file of triangles have no box. A hole that is far from the two bodies does not change the word.
    [NativeManifoldFact]
    public async Task A_Mesh_In_A_Plate_Fails_Far_From_The_Hole_Of_The_Plate()
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(0, 60, 0, 20, 0, 5), await objects.Bar(10, 10, 10, -1, 6));
        await objects.MeshCube(50, 5, 2, 10);

        Assert.Equal(LimitCheck.Fail, await Word(objects, 0.005));
    }

    [NativeManifoldFact]
    public async Task The_Pair_With_The_Worst_Word_Decides_And_Not_The_Smallest_Drawn_Gap()
    {
        using var objects = new PlantedObjects();
        var shaft = await Turned(objects, await objects.Bar(200, 0, 0, -5, 5), HalfFacet);
        var plate = await objects.Block(100.2, 110, -20, 20, -5, 5);
        await objects.Block(110.3, 120, -20, 20, -5, 5);

        var info = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { GapRequirementId = await objects.Limit(0.3) });

        Assert.Equal(0.3, info.Gap!.Gap, 9);
        var item = Assert.Single(Assert.Single(info.Limits).Items);
        Assert.Equal((shaft, (Guid?)plate, LimitCheck.Undecided), (item.BodyId, item.BodyIdB, item.Outcome));
    }

    // ADR-0239 item 3: the crossings of two meshes that a joint puts together are the rounding of their files, so they are no sure overlap.
    [NativeManifoldTheory]
    [InlineData(false, LimitCheck.Fail)]
    [InlineData(true, LimitCheck.Undecided)]
    public async Task The_Crossings_Of_Two_Meshes_Fail_Without_Their_Joint(bool joint, string word)
    {
        using var objects = new PlantedObjects();
        var (parent, child) = (await objects.MeshCube(0, 0, 0, 10), await objects.MeshCube(4, 6, 5, 10));
        if (joint)
        {
            await objects.Made(new AddJointCommand
            {
                Kind = JointRecord.Fixed, ParentBodyId = parent, ParentMesh = "frame", ChildBodyId = child, AsPlaced = true,
                ParentX1 = 5, ParentY1 = 5, ParentZ1 = 0, ParentX2 = 0, ParentY2 = 0, ParentZ2 = -1, ParentX3 = 6, ParentY3 = 5, ParentZ3 = 0,
            }, "jointId");
        }

        Assert.Equal(word, await Word(objects, 0.2));
    }

    // Finding E283 (registry.md, section 11.7): an excluded body has no check of the gap. The list of the overlaps keeps it, and a query that names
    // the body judges it.
    [NativeManifoldFact]
    public async Task An_Excluded_Body_Has_No_Gap_And_Keeps_Its_Overlap()
    {
        using var objects = new PlantedObjects();
        var (a, b, tool) = (await objects.Block(0, 10, 0, 10, 0, 10), await objects.Block(11, 20, 0, 10, 0, 10), await objects.Block(9, 10.9, 0, 10, 0, 10));
        await objects.Made(new SetBodyRoleCommand { BodyId = tool, Role = BodyRecord.Excluded });
        var rule = await objects.Limit(0.5);

        var info = await objects.Asked<InterferenceInfo>(new CheckInterferenceQuery { GapRequirementId = rule });

        Assert.Equal((LimitCheck.Pass, (a, (Guid?)b)), (info.Gaps!.Outcome, Assert.Single(info.Gaps.Items) is var item ? (item.BodyId, item.BodyIdB) : default));
        Assert.Contains(info.Pairs, pair => pair.Fault && (pair.BodyIdA == tool || pair.BodyIdB == tool));
        var named = await objects.Asked<InterferenceInfo>(new CheckInterferenceQuery { GapRequirementId = rule, BodyIds = $"{a},{tool}" });
        Assert.Equal(LimitCheck.Fail, named.Gaps!.Outcome);
    }
}
