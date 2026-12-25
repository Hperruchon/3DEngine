using System.Text.Json.Nodes;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Fits;

// ADR-0299 item 2 (row B1.2, TASK-0660): what is a wall. The expected answers are Design.Tests/Fits/Cases/walls.json and
// docs/design/objects.md, section 3.2.
public sealed class WallCaseTests
{
    private static JsonNode Case(string id)
        => JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Fits", "Cases", "walls.json"))!["cases"]!.AsArray().Single(item => (string)item!["id"]! == id)!;

    // The prism of a case, from z = -5 to z = 25.
    private static async Task<Guid> Prism(PlantedObjects objects, params (double X, double Y)[] corners)
        => await objects.Moved(await objects.Profile(30, corners), 0, 0, -5);

    private static readonly (double X, double Y)[] V = [(0, 0.3), (2.191646, 5), (-2.191646, 5)];

    private static Task<Guid> VBlock(PlantedObjects objects) => objects.Block(-20, 20, 0, 5, 0, 20);

    private static async Task<WallMeasure> Wall(PlantedObjects objects) => Assert.Single((await objects.Measures()).Info.Walls);

    // FIT-51 to FIT-53. The planted errors give 5, 3 and 11.04.
    [NativeManifoldTheory]
    [InlineData("FIT-51")]
    [InlineData("FIT-52")]
    [InlineData("FIT-53")]
    public async Task A_Sharp_Hollow_Near_A_Face_Is_A_Wall(string id)
    {
        using var objects = new PlantedObjects();
        if (id == "FIT-53")
            await objects.Cut(await objects.Block(-20, 20, 0, 20, 0, 20), await Prism(objects, (0, 0.3), (5, 8.960254038), (-5, 8.960254038)));
        else
            await objects.Cut(await VBlock(objects), id == "FIT-51" ? [await Prism(objects, V)] : [await Prism(objects, V), await objects.Block(-25, 25, 3, 6, 8, 12)]);

        var (limit, _, info) = await objects.Measures();

        var expected = Case(id)["expected"]!;
        var wall = Assert.Single(info.Walls);
        Assert.Equal((double)expected["thickness"]!, wall.Thickness!.Value, 0.000001);
        Assert.True(wall.Complete);
        Assert.Equal((0, 0), (wall.PointA!.X, wall.PointB!.X));
        Assert.Equal((LimitCheck.Fail, "refused"), (limit.Outcome, (string)expected["withLimit"]!["verdict"]!));
    }

    // The same hollow in a turned body, whose corners have the rounding of a double, and a hollow that leans by 0.02: it is thinnest at the
    // end of the body, where the end face holds the two ends of the wall. The place of the row alone gives 5 for the two.
    [NativeManifoldTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_Turned_Or_Leaning_Hollow_Is_Still_A_Wall(bool body)
    {
        using var objects = new PlantedObjects();
        var prism = await Prism(objects, V);
        if (!body)
            prism = await objects.Made(new RotateCommand { BodyId = prism, Qw = 0.99995, Qx = -0.01, Qy = 0, Qz = 0 });
        var hollow = await objects.Cut(await VBlock(objects), prism);
        if (body)
            await objects.Made(new RotateCommand { BodyId = hollow, Qw = 0.8, Qx = 0.3, Qy = 0.1, Qz = 0.5 });

        var wall = await Wall(objects);

        Assert.Equal((0.3, true), (Math.Round(wall.Thickness!.Value, 3), wall.Complete));
    }

    // Box 1 with its two bumps: 1.6. The crest of a bump, 0.4 long between two flanks at 90 degrees, is no wall.
    [NativeManifoldFact]
    public async Task The_Good_Box_Has_Its_Wall_And_A_Complete_Answer()
    {
        using var objects = new PlantedObjects();
        await objects.Bumps(await objects.Box1());

        await Good(objects, 1.6);
    }

    // The lid with its arms and its finger notch: 1.6. The corner where the round end cuts the slit is no wall. A pin of 3 has the width of
    // its facets. The pin takes about one second, so the two are in eng/quick-check/slow-tests.txt.
    [NativeManifoldTheory]
    [InlineData(true, 1.6)]
    [InlineData(false, 2.57)]
    public async Task The_Good_Lid_And_A_Pin_Have_Their_Wall_And_A_Complete_Answer(bool lid, double thickness)
    {
        using var objects = new PlantedObjects();
        _ = lid ? await objects.Catches(await objects.Lid1(62.87)) : await objects.Bar(3, 0, 0, 0, 30);

        await Good(objects, thickness);
    }

    private static async Task Good(PlantedObjects objects, double thickness)
    {
        var (limit, _, info) = await objects.Measures();

        var wall = Assert.Single(info.Walls);
        Assert.Equal((thickness, true, LimitCheck.Pass), (Math.Round(wall.Thickness!.Value, 2), wall.Complete, limit.Outcome));
    }

    // A hollow that leans by 0.02, in a block of 40 x 5 x 20 whose ends are cut 30 degrees from square. The oblique end is nearer to the bottom of
    // the hollow than the outside face is, and the wall of 0.30 behind it is still found.
    [NativeManifoldFact]
    public async Task A_Leaning_Hollow_Is_Found_Behind_An_Oblique_End()
    {
        using var objects = new PlantedObjects();
        RotateCommand Turn(Guid body, double half) => new() { BodyId = body, Qw = Math.Sqrt(1 - (half * half)), Qx = half, Qy = 0, Qz = 0 };
        var half = Math.Sin(Math.PI / 12);
        var low = await objects.Made(Turn(await objects.Block(-30, 30, -10, 20, -20, 0), half));
        var high = await objects.Moved(await objects.Made(Turn(await objects.Block(-30, 30, -10, 20, 0, 20), -half)), 0, 0, 20);
        var block = await objects.Cut(await objects.Block(-20, 20, 0, 5, 0, 20), low, high);
        var hollow = await objects.Moved(await objects.Profile(30, (0, 0.3), (2.191646, 5), (-2.191646, 5)), 0, 0, -5);
        await objects.Cut(block, await objects.Made(Turn(hollow, -0.01)));

        Assert.Equal(0.3036, Math.Round((await Wall(objects)).Thickness!.Value, 4));
    }

    // The hollow leaves 0.3 at z 0 and leans by 0.01. The low end is upright and is cut at an angle in plan, so it holds both ends of the wall,
    // and above 54 degrees each side of the hollow opens from it by more than 60 degrees. The wall there is 0.55.
    [NativeManifoldTheory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(-60)]
    public async Task A_Leaning_Hollow_Is_Found_Behind_An_Upright_End_At_An_Angle(double degrees)
    {
        using var objects = new PlantedObjects();
        var (turn, lean) = (degrees * Math.PI / 360, 0.005);
        var end = await objects.Made(new RotateCommand { BodyId = await objects.Block(-150, 150, -10, 20, -150, 0), Qw = Math.Cos(turn), Qx = 0, Qy = Math.Sin(turn), Qz = 0 });
        var block = await objects.Cut(await objects.Block(-20, 20, 0, 5, 0, 120), await objects.Moved(end, 0, 0, 25));
        var hollow = await objects.Moved(await objects.Profile(140, (0, 0), (2.191646, 4.7), (-2.191646, 4.7)), 0, 0, -10);
        hollow = await objects.Made(new RotateCommand { BodyId = hollow, Qw = Math.Sqrt(1 - (lean * lean)), Qx = -lean, Qy = 0, Qz = 0 });
        await objects.Cut(block, await objects.Moved(hollow, 0, 0.3, 0));

        Assert.Equal(0.55, Math.Round((await Wall(objects)).Thickness!.Value, 2));
    }

    // The thin walls of objects.md stay: a groove that leaves 0.4, and the inner corner behind a round edge, r - (r - w) root 2, which is
    // 1.586 for r 3 and w 2, and 1.269 for r 2.4 and w 1.6. The facets take at most 0.0012 r.
    [NativeManifoldTheory]
    [InlineData(0, 0.4, 0.4)]
    [InlineData(3, 2, 1.585786)]
    [InlineData(2.4, 1.6, 1.268629)]
    public async Task A_Thin_Wall_Is_Still_Found(double radius, double wall, double thickness)
    {
        using var objects = new PlantedObjects();
        var body = await objects.Block(0, 20, 0, 20, 0, 5);
        if (radius > 0)
            body = await objects.Joined(await objects.Cut(body, await objects.Block(-1, radius, -1, radius, -1, 6)), await objects.Bar(2 * radius, radius, radius, 0, 5));
        await objects.Cut(body, await objects.Block(wall, 15, wall, 15, -1, 6));

        Assert.InRange((await Wall(objects)).Thickness!.Value, thickness - (0.0013 * radius) - 1e-9, thickness + 1e-9);
    }
}
