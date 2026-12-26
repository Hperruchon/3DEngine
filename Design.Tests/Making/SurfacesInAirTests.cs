using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Making;

// Row B7.10 (TASK-1228): the areas of M7-16, as information of CheckMaking.
public sealed class SurfacesInAirTests
{
    private const string Print = "{ \"key\": \"minWall\", \"value\": \"1.2\", \"unit\": \"mm\", \"state\": \"typed\", \"source\": \"Test.\" }";

    private static Task<Guid> Process(PlantedObjects objects, string value) => objects.Made(new AddDataSheetCommand
    {
        Sheet = $"{{ \"format\": 1, \"family\": \"process\", \"key\": \"test-{Guid.NewGuid()}\", \"version\": 1, \"name\": \"Test\", \"values\": [{value}], \"errors\": [] }}",
    }, "sheetId");

    private static async Task<PartCheck> Asked(PlantedObjects objects, Guid body, Guid? process, (double X, double Y, double Z)? down)
    {
        Assert.Null((await objects.Session.Apply(new SetBodyProcessCommand { BodyId = body, ProcessId = process, DownX = down?.X, DownY = down?.Y, DownZ = down?.Z })).Error);
        return Assert.Single((await objects.Asked<MakingCheckInfo>(new CheckMakingQuery { BodyIds = $"{body}" })).Parts);
    }

    [NativeManifoldFact]
    public async Task The_Areas_Of_M7_16()
    {
        using var objects = new PlantedObjects();
        var printer = await Process(objects, Print);
        var test = MakingCase.Read("M7-16");
        async Task<AirSurfaces> Air(Guid body) => (await Asked(objects, body, printer, (0, 0, -1))).InAir!;

        var ledges = await Air(await objects.Joined(await objects.Block(0, 20, 0, 20, 0, 10), await objects.Block(-5, 25, 0, 20, 10, 15)));
        test.Is("block 20 x 20 with a ledge of 5 on two opposite sides", ledges.Area);
        Assert.Equal(200, ledges.Faces.Sum(face => face.Area), 9);

        var box = await objects.Box1();
        test.Is("box 1 on its floor, without the bumps", (await Air(box)).Area);
        test.Is("box 1 on its floor, with the two bumps", (await Air(await objects.Bumps(box))).Area);
        test.Whole([.. test.Names.Where(name => name.StartsWith("normal (", StringComparison.Ordinal))]);
    }

    // A slope at 45 degrees does not hang, also when the rounding of a turn moves it. A bar that lies has the facets that look down.
    [NativeManifoldFact]
    public async Task A_Surface_At_45_Degrees_Never_Hangs()
    {
        using var objects = new PlantedObjects();
                // A layer height only, so no wall is measured.
        var printer = await Process(objects, Print.Replace("minWall", "layer", StringComparison.Ordinal));
        async Task<Guid> Slope(double z) => await objects.Moved(await objects.Profile(20, (0, 0), (20, 0), (20, 10), (10, 20), (0, 20)), 0, 0, z);
        // The side from (20, 10) to (10, 20) is at 45 degrees. The plate is above it, then the part turns.
        Assert.Empty((await Asked(objects, await Slope(0), printer, (0, 1, 0))).InAir!.Faces);
        foreach (var half in new[] { 0.3, 0.7, 1.1 })
        {
            var turned = await objects.Made(new RotateCommand { BodyId = await Slope(100 * half), Qw = Math.Cos(half), Qx = 0, Qy = 0, Qz = Math.Sin(half) });
            Assert.Equal(0, (await Asked(objects, turned, printer, (-Math.Sin(2 * half), Math.Cos(2 * half), 0))).InAir!.Area);
        }

        var bar = (await Asked(objects, await objects.Bar(20, 200, 0, 0, 30), printer, (1, 0, 0))).InAir!;
        Assert.InRange(bar.Area, 0.9 * 10 * Math.PI / 2 * 30, 10 * Math.PI / 2 * 30);
        Assert.Equal(bar.Area, Assert.Single(bar.Faces).Area);
    }

    // The areas are information. The two parts have the same sizes and the same walls, and only one has a surface in the air.
    [NativeManifoldFact]
    public async Task The_Areas_Change_No_Word()
    {
        using var objects = new PlantedObjects();
        var values = new[] { ("plateX", 256.0), ("plateY", 256), ("plateZ", 250), ("cornerX", 0), ("cornerY", 0) }.Select(item => Print.Replace("minWall", item.Item1, StringComparison.Ordinal).Replace("1.2", $"{item.Item2}", StringComparison.Ordinal));
        var printer = await Process(objects, string.Join(", ", [Print, .. values]));
        var part = await objects.Joined(await objects.Block(0, 20, 0, 20, 0, 10), await objects.Block(-5, 25, 0, 20, 10, 15));

        // The ledge of 5 hangs on its feet, and nothing hangs when the part stands on its head.
        var (hangs, stands) = (await Asked(objects, part, printer, (0, 0, -1)), await Asked(objects, part, printer, (0, 0, 1)));

        Assert.Equal((200.0, 0.0), (Math.Round(hangs.InAir!.Area, 9), stands.InAir!.Area));
        Assert.Equal(("good", "good"), (hangs.Plate.Verdict, hangs.Wall.Verdict));
        Assert.Equal((stands.Plate.Verdict, stands.Wall), (hangs.Plate.Verdict, hangs.Wall with { Missing = stands.Wall.Missing }));
        Assert.Equal("good", (await objects.Asked<MakingCheckInfo>(new CheckMakingQuery())).Verdict);
        var held = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = part })).Faces.Select(face => face.Reference).ToHashSet();
        Assert.All(hangs.InAir.Faces, face => Assert.Contains(face.Face, held));

        // No face for the plate or no process: nobody knows a surface in the air, and an empty list would say that none exists.
        var file = await objects.Mesh([[0, 0, 0, 0, 20, 0, 20, 0, 0], [0, 0, 0, 20, 0, 0, 0, 0, 20], [0, 0, 0, 0, 0, 20, 0, 20, 0], [20, 0, 0, 0, 20, 0, 0, 0, 20]]);
        Assert.Null((await Asked(objects, file, printer, null)).InAir);
        Assert.Null((await Asked(objects, part, null, (0, 0, -1))).InAir);
    }
}
