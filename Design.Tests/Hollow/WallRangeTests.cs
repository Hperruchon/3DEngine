using System.Text.Json.Nodes;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Hollow;

// ADR-0302 (row B4.3, TASK-0663): the thinnest and the thickest flat wall. The expected answers are Design.Tests/Hollow/Cases/walls.json.
public sealed class WallRangeTests
{
    private static Task<WallRangeInfo> Range(PlantedObjects objects, Guid body) => objects.Asked<WallRangeInfo>(new GetWallRangeQuery { BodyId = body });

    // An open box: the walls on -x and +x, the walls on -y and +y, and the floor. The space is 100 x 60 x 30 with its corner at the origin.
    private static async Task<Guid> OpenBox(PlantedObjects objects, double left, double right, double sides, double floor)
        => await objects.Cut(await objects.Block(-left, 100 + right, -sides, 60 + sides, -floor, 30), await objects.Block(0, 100, 0, 60, 0, 31));

    private static async Task<Guid> Body(PlantedObjects objects, string id) => id switch
    {
        "HOL-W01" => await OpenBox(objects, 2, 2, 2, 2),
        "HOL-W02" => await OpenBox(objects, 2, 2.3, 2, 2),
        "HOL-W03" => await OpenBox(objects, 2.3, 3.2, 3.2, 3.2),
        "HOL-W04" => await objects.Cut(await objects.Block(-2, 102, -2, 62, -2, 30), await objects.Block(0, 100, 0, 60, -3, 31)),
        "HOL-W05" => await objects.Cut(await objects.Bar(40, 0, 0, 0, 40), await objects.Bar(36, 0, 0, 2, 41)),
        _ => await objects.Cut(await objects.Bar(40, 0, 0, 0, 40), await objects.Bar(36, 0, 0, -1, 41)),
    };

    // Each place of a case: the two ends of the wall along one axis.
    private static readonly Dictionary<string, (int Axis, double Low, double High)> Places = new()
    {
        ["HOL-W02 thickest"] = (0, 100, 102.3),
        ["HOL-W03 thinnest"] = (0, -2.3, 0),
        ["HOL-W05 thinnest"] = (2, 0, 2),
        ["HOL-W05 thickest"] = (2, 0, 2),
    };

    [NativeManifoldTheory]
    [InlineData("HOL-W01")]
    [InlineData("HOL-W02")]
    [InlineData("HOL-W03")]
    [InlineData("HOL-W04")]
    [InlineData("HOL-W05")]
    [InlineData("HOL-W12")]
    public async Task Each_Case_Has_Its_Thinnest_And_Thickest_Wall(string id)
    {
        var file = JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Hollow", "Cases", "walls.json"))!;
        var expected = file["flatWalls"]!.AsArray().Single(item => (string)item!["id"]! == id)!;
        using var objects = new PlantedObjects();

        var range = await Range(objects, await Body(objects, id));

        Assert.True(range.Complete);
        foreach (var (name, wall) in new[] { ("thinnest", range.Thinnest), ("thickest", range.Thickest) })
        {
            Assert.Equal((double?)expected[name], wall is null ? null : Math.Round(wall.Thickness, 9));
            if (expected["plantedError"]!["wouldGive"]![name] is { } wrong)
                Assert.True(wall is null || Math.Abs((double)wrong - wall.Thickness) > (double)file["tolerance"]!["wall"]!);
            if (!Places.TryGetValue($"{id} {name}", out var place))
                continue;
            double[] ends = place.Axis == 0 ? [wall!.PointA.X, wall.PointB.X] : [wall!.PointA.Z, wall.PointB.Z];
            Assert.Equal([place.Low, place.High], ends.Order().Select(end => Math.Round(end, 9)));
        }
    }

    private static (double? Thinnest, double? Thickest, bool Complete) Values(WallRangeInfo range)
        => (range.Thinnest is { } thin ? Math.Round(thin.Thickness, 6) : null, range.Thickest is { } thick ? Math.Round(thick.Thickness, 6) : null, range.Complete);

    // A bar of 10 x 10 x 40, turned: the circle of 10 just fits. The ends are 40 apart and only 10 wide.
    [NativeManifoldFact]
    public async Task A_Turned_Bar_Has_The_Wall_Of_Its_Section()
    {
        using var objects = new PlantedObjects();
        var bar = await objects.Made(new RotateCommand { BodyId = await objects.Block(0, 10, 0, 10, 0, 40), Qw = 0.8, Qx = 0.3, Qy = 0.1, Qz = 0.5 });

        Assert.Equal((10, 10, true), Values(await Range(objects, bar)));
    }

    // Two blocks of 5 x 20 x 8 side by side: each face alone is too narrow for the circle of 8, and a person sees one face of 10 x 20.
    [NativeManifoldFact]
    public async Task Two_Faces_Of_One_Plane_Are_One_Flat_Face()
    {
        using var objects = new PlantedObjects();
        var body = await objects.Joined(await objects.Block(0, 5, 0, 20, 0, 8), await objects.Block(5, 10, 0, 20, 0, 8));

        Assert.Equal((8, 8, true), Values(await Range(objects, body)));
    }

    // A block of 40 x 40 x 10 with a closed hollow from z 3 to z 6, 2 from each side. The two outside faces are no wall.
    [NativeManifoldFact]
    public async Task A_Closed_Hollow_Cuts_The_Wall()
    {
        using var objects = new PlantedObjects();
        var body = await objects.Cut(await objects.Block(0, 40, 0, 40, 0, 10), await objects.Block(2, 38, 2, 38, 3, 6));

        Assert.Equal((2, 4, true), Values(await Range(objects, body)));
    }

    // A block 20 thick with a hollow of oblique faces, 20 wide, through its height. With 10 of material beside it no circle of 20 fits; with 25
    // the circle fits there.
    [NativeManifoldTheory]
    [InlineData(10, null)]
    [InlineData(25, 20.0)]
    public async Task The_Circle_Goes_Beside_An_Oblique_Hollow(double beside, double? wall)
    {
        using var objects = new PlantedObjects();
        var hollow = await objects.Moved(await objects.Profile(32, (beside, 10), (beside + 10, 5), (beside + 20, 10), (beside + 10, 15)), 0, 0, -1);
        var body = await objects.Cut(await objects.Block(0, (2 * beside) + 20, 0, 20, 0, 30), hollow);

        Assert.Equal((wall, wall, true), Values(await Range(objects, body)));
    }

    // A tube of radius 50 and 49. One facet is 4.9 wide, so the circle of 1 fits on it. A cut leaves one facet of each side, and it is still round.
    [NativeManifoldTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Facet_Of_A_Round_Face_Is_No_Flat_Face(bool cut)
    {
        using var objects = new PlantedObjects();
        var body = await objects.Cut(await objects.Bar(100, 0, 0, 0, 10), await objects.Bar(98, 0, 0, -1, 11));
        if (cut)
            body = await objects.Made(new IntersectCommand { FirstBodyId = body, SecondBodyId = await objects.Block(40, 60, 1, 4, -1, 11) });

        Assert.Equal((null, null, true), Values(await Range(objects, body)));
    }

    // The same for a body whose design gives no round face: six facets with one name are still one round side.
    [Fact]
    public void Facets_With_One_Name_Are_Round()
    {
        static KernelSolid Hexagon(int size, int height)
            => KernelSolid.Cylinder(Guid.NewGuid(), [(2 * size, 0), (size, 2 * size), (-size, 2 * size), (-2 * size, 0), (-size, -2 * size), (size, -2 * size)], height);

        var tube = PlanarBoolean.Subtract(Hexagon(50, 20), Hexagon(48, 22))!;

        Assert.Equal((null, null, true), Values(FlatWalls.Range(Guid.NewGuid(), tube, new HashSet<FaceTag>(), FlatWalls.WorkLimit, default)));
    }

    // A block of 40 x 40 x 10 with a step of 36 x 36 x 5 on one side. The frame around the step is 2 wide, so only the step makes a wall.
    [NativeManifoldTheory]
    [InlineData(-5, 0)]
    [InlineData(10, 15)]
    public async Task A_Frame_Around_A_Step_Is_No_Wall(double low, double high)
    {
        using var objects = new PlantedObjects();
        var body = await objects.Joined(await objects.Block(0, 40, 0, 40, 0, 10), await objects.Block(2, 38, 2, 38, low, high));

        Assert.Equal((15, 15, true), Values(await Range(objects, body)));
    }

    // Item 4: a search that a limit stops says that it is not complete, and it does not say that there is no wall. The block of 70 x 20 x 30 has a
    // hollow of 20 x 10 in its middle through its height: the walls are 5 beside it and 20 at its ends.
    [Fact]
    public void A_Search_That_Stops_Says_So()
    {
        var id = Guid.NewGuid();
        var solid = PlanarBoolean.Subtract(KernelSolid.Box(id, 70, 20, 30), KernelSolid.Box(Guid.NewGuid(), 20, 10, 32))!;
        (double? Thinnest, double? Thickest, bool Complete) At(long limit) => Values(FlatWalls.Range(id, solid, new HashSet<FaceTag>(), limit, default));

        var answers = Enumerable.Range(0, 60).Select(i => At(i * 20)).ToList();

        Assert.Equal((null, null, false), answers[0]);
        Assert.Contains((5, null, false), answers);
        Assert.Equal((5, 20, true), answers[^1]);
        Assert.All(answers, answer => Assert.Equal(answer.Complete, answer is { Thinnest: not null, Thickest: not null }));
    }

    [NativeManifoldFact]
    public async Task A_Mesh_And_An_Unknown_Body_Are_Refused()
    {
        using var objects = new PlantedObjects();
        async Task<string?> Code(Guid body) => (await objects.Session.Query<WallRangeInfo>(new GetWallRangeQuery { BodyId = body })).Error?.Code;

        Assert.Equal((DiagnosticCodes.MeshUnsupported, DiagnosticCodes.GeomBodyNotFound), (await Code(await objects.MeshCube(0, 0, 0, 10)), await Code(Guid.NewGuid())));
    }
}
