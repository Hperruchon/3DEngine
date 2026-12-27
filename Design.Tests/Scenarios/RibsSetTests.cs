using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;
using Xunit.Abstractions;

namespace Design.Tests.Scenarios;

// Row B6.8 (TASK-1717): the end of the ribs, the repeats and the mirrors. A fresh agent calculated each answer by hand, and it committed them before the first
// run. An answer has a word, a code, its numbers in mm or mm3, and the box that holds its place.
public sealed class RibsSetTests(ITestOutputHelper output)
{
    private const string Good = "good", Refused = "refused", NotVerified = "not-verified";

    private sealed record Said(string Word, string Code, params double[] Numbers);

    private sealed record Part(string Word, string Code, double[] Numbers, double[]? Place, Func<PlantedObjects, Task<Said>> Ask);

    private static readonly Dictionary<string, Part> Faults = new()
    {
        // U = 90 - 12 = 78. Twenty ribs give a step of 74 / 19 = 3.89, less than the width 4. 74 / 18 = 4.11 has room: 19 ribs.
        ["twenty ribs that touch"] = new(Refused, "E-REPEAT-NO-ROOM", [19], null, async objects =>
            await Refusal(objects, await Row(objects, await objects.Block(0, 90, 0, 40, 0, 5), [45, 20, 5, 0, 0, 1], Rib(4, 3, 6) with { Mode = "count", Count = 20 }))),

        // Nine ribs take 8 x 7.5 + 3 = 63, and 70 - 8 = 62 is there.
        ["a fixed row that is 1 mm too long"] = new(Refused, "E-REPEAT-NO-ROOM", [63, 62], null, async objects =>
            await Refusal(objects, await Row(objects, await objects.Block(0, 70, 0, 30, 0, 4), [35, 15, 4, 0, 0, 1], Rib(3, 3, 4) with { Mode = "fixed", Count = 9, Pitch = 7.5 }))),

        // The wall is 2.6 thick and the groove is 2.6 deep, from z = 5 to z = 19. The step is 15, from x = 8 to x = 72.
        ["a groove as deep as the wall"] = new(Refused, "E-REPEAT-NOT-WHOLE", [], [8, 72, 0, 2.6, 5, 19], async objects =>
        {
            var box = await objects.Cut(await objects.Block(0, 80, 0, 50, 0, 24), await objects.Block(2.6, 77.4, 2.6, 47.4, 2.6, 30));
            return await Refusal(objects, await Row(objects, box, [40, 0, 12, 0, -1, 0], Rib(4, 2.6, 8) with { Shape = "groove", Pitch = 16, MarginLow = 5, MarginHigh = 5 }));
        }),

        // A shelf hangs from z = 10 to z = 14 above the floor. The ribs go from z = 4 to z = 12 and from y = 2 to y = 34. The place is in a rib.
        ["ribs that go into a shelf"] = new(Refused, "E-REPEAT-NOT-WHOLE", [], [6, 54, 2, 34, 4, 12], async objects =>
        {
            var body = await objects.Joined(await objects.Block(0, 60, 0, 40, 0, 4), await objects.Block(0, 60, 36, 40, 3, 14), await objects.Block(0, 60, 20, 40, 10, 14));
            return await Refusal(objects, await Row(objects, body, [30, 10, 4, 0, 0, 1], Rib(3, 8, 6) with { Pitch = 12, MarginLow = 2, MarginHigh = 2 }));
        }),

        // The body reaches the plane x = 0 with its edge at y = 10 only.
        ["two halves that touch on an edge"] = new(Refused, "E-MIRROR-APART", [], null, async objects =>
            await Refusal(objects, new MirrorBodyCommand { BodyId = await objects.Profile(12, (0, 10), (-22, 20), (-18, 2)), Mode = "joined", Plane = "yz" })),

        // The wall is 2.4 thick and the groove 1.5 deep: 0.9 stays, from y = 1.5 to y = 2.4.
        ["grooves that leave a thin wall"] = new(Refused, "wall", [0.9], [5, 65, 1.5, 2.4, 4, 16], async objects =>
        {
            var box = await objects.Cut(await objects.Block(0, 70, 0, 40, 0, 20), await objects.Block(2.4, 67.6, 2.4, 37.6, 2.4, 25));
            return await Wall(objects, await Rowed(objects, box, [35, 0, 10, 0, -1, 0], Rib(3, 1.5, 5) with { Shape = "groove", Pitch = 12, MarginLow = 4, MarginHigh = 4 }));
        }),

        ["ribs that are too narrow"] = new(Refused, "wall", [0.8], [4, 46, 0, 30, 6, 11], async objects =>
            await Wall(objects, await Rowed(objects, await objects.Block(0, 50, 0, 30, 0, 6), [25, 15, 6, 0, 0, 1], Rib(0.8, 5, 4) with { Pitch = 10 }))),

        // The second rib starts at x = 86, and the front of the carriage is at x = 60.
        ["a rib in the way of a carriage"] = new(Refused, "travel", [26], null, objects => Travel(objects, 50)),

        // Four ribs reach z = 9, and the lid starts at z = 8.5: 4 x 3 x 40 x 0.5 = 240 mm3.
        ["ribs that go into the lid"] = new(Refused, "overlap", [240, 5, 55, 0, 40, 8.5, 9], null, async objects =>
        {
            var part = await Rowed(objects, await objects.Block(0, 60, 0, 40, 0, 5), [30, 20, 5, 0, 0, 1], Rib(3, 4, 5) with { Pitch = 14 });
            return await Pair(objects, part, await objects.Block(0, 60, 0, 40, 8.5, 12));
        }),

        // At a length of 38 the step of eight ribs is 28 / 7 = 4, the width of a rib: they touch. The body keeps its last good length, 90.
        ["a plate that becomes too short"] = new(NotVerified, "W-FEATURE-SIZE-REBUILD-FAILED", [0, 90], null, async objects =>
        {
            var plate = await objects.Block(0, 90, 0, 30, 0, 4);
            var size = new SetBoxSizeCommand { BoxId = await FaceFeature(objects, plate, [45, 15, 4, 0, 0, 1]), SizeX = 38, SizeY = 30, SizeZ = 4 };
            var part = await Rowed(objects, plate, [45, 15, 4, 0, 0, 1], Rib(4, 2, 3) with { Mode = "count", Count = 8 });
            var result = await objects.Session.Apply(size with { CommandId = Guid.NewGuid() });
            Assert.Equal(CommandStatus.Applied, result.Status);
            var fault = (await objects.Asked<FeaturesInfo>(new GetFeaturesQuery())).Features.Select(feature => feature.Fault).FirstOrDefault(found => found is not null);
            var wall = await objects.Session.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = part.ToString(), WallRequirementId = await objects.Limit(1.2) });
            return new(wall.Error?.Code == "E-GEOM-BODY-FAULTED" ? NotVerified : Good, fault?.Code ?? "", await Box(objects, part));
        }),
    };

    private static readonly Dictionary<string, Part> Goods = new()
    {
        // Long sides: k = floor(130 / 6.5 + 1/2) = 20, so 21 ribs. Short sides: k = floor(90 / 6.5 + 1/2) = 14, so 15 ribs. 72 ribs of 2 x 1.2 x 45.
        // The box is 630000 - 135.2 x 95.2 x 42.6 = 81693.696 mm3, and the ribs are 7776 mm3.
        ["a box with 72 ribs"] = new(Good, "wall", [89469.696, -1.2, 141.2, -1.2, 101.2, 0, 45, 2], null, async objects =>
        {
            var box = await objects.Cut(await objects.Block(0, 140, 0, 100, 0, 45), await objects.Block(2.4, 137.6, 2.4, 97.6, 2.4, 50));
            foreach (var at in new double[][] { [70, 0, 20, 0, -1, 0], [70, 100, 20, 0, 1, 0], [0, 50, 20, -1, 0, 0], [140, 50, 20, 1, 0, 0] })
                box = await Rowed(objects, box, at, Rib(2, 1.2, 4) with { Pitch = 6.5, DirectionX = Math.Abs(at[4]), DirectionY = Math.Abs(at[3]) });
            return await Whole(objects, box);
        }),

        // Three grooves in each half: 2 x (40 x 30 x 6 - 3 x 3 x 2 x 30) = 13320 mm3. The floor under a groove is 4 mm.
        ["two joined halves with grooves"] = new(Good, "wall", [13320, -40, 40, 0, 30, 0, 6, 4], null, async objects =>
        {
            var half = await Rowed(objects, await objects.Block(-40, 0, 0, 30, 0, 6), [-20, 15, 6, 0, 0, 1], Rib(3, 2, 5) with { Shape = "groove", Pitch = 12 });
            return await Whole(objects, await objects.Made(new MirrorBodyCommand { BodyId = half, Mode = "joined", Plane = "yz" }));
        }),

        // Four ribs of 2 x 3 x 5 on a side of 30 x 20 x 5: 3120 mm3. The mirrored part goes from x = -37 to x = -4, at 8 mm of its source.
        ["a mirrored part with ribs"] = new(Good, "wall", [3120, -37, -4, 0, 20, 0, 5, 2, 8], null, async objects =>
        {
            var part = await Rowed(objects, await objects.Block(4, 34, 0, 20, 0, 5), [34, 10, 2.5, 1, 0, 0], Rib(2, 3, 2) with { Pitch = 5, DirectionX = 0, DirectionY = 1 });
            var copy = await objects.Made(new MirrorBodyCommand { BodyId = part, Mode = "new", Plane = "yz" });
            var (said, pair) = (await Whole(objects, copy), await Pair(objects, part, copy));
            return said with { Word = pair.Word == Good ? said.Word : pair.Word, Numbers = [.. said.Numbers, .. pair.Numbers] };
        }),

        // Six ribs start at x = 8 + 16 i. The window is from x = 40 to x = 60, and the clearance is 4, so the ribs 2 and 3 are cut. Each piece is 10 mm long.
        // 100 x 40 x 5 - 20 x 12 x 5 + 4 x (4 x 3 x 40) + 4 x (4 x 3 x 10) = 21200 mm3.
        ["ribs around a window"] = new(Good, "wall", [21200, 0, 100, 0, 40, 0, 8, 4], null, async objects =>
        {
            var plate = await objects.Cut(await objects.Block(0, 100, 0, 40, 0, 5), await objects.Block(40, 60, 14, 26, -1, 6));
            var row = await Row(objects, plate, [5, 20, 5, 0, 0, 1], Rib(4, 3, 8) with { Mode = "count", Count = 6 });
            var result = await objects.Session.Apply(row with { CommandId = Guid.NewGuid() });
            var cut = Assert.Single(result.Diagnostics, found => found.Code == "W-REPEAT-CUT");
            Assert.Equal([2, 3], Assert.IsType<List<int>>(cut.Data!["cutCopies"]));
            Assert.Empty(Assert.IsType<List<int>>(cut.Data["leftOutCopies"]));
            return await Whole(objects, result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : default);
        }),

        ["a carriage that stops before the rib"] = new(Good, "travel", [], null, objects => Travel(objects, 20)),
    };

    public static TheoryData<string> Names => [.. Faults.Keys, .. Goods.Keys];

    [NativeManifoldTheory]
    [MemberData(nameof(Names))]
    public async Task Each_Part_Has_The_Answer_That_Was_Calculated_By_Hand(string name)
    {
        var good = Goods.TryGetValue(name, out var part);
        part ??= Faults[name];
        using var objects = new PlantedObjects();
        var path = Path.Combine(Path.GetTempPath(), $"b6-8-{Guid.NewGuid():N}{DocumentFile.Extension}");
        DocumentFile.Create(objects.Session, path);
        try
        {
            var clock = Stopwatch.StartNew();
            var said = await part.Ask(objects);
            output.WriteLine($"{name}: {said.Word} {said.Code} {string.Join(" ", said.Numbers.Select(number => number.ToString("0.###", CultureInfo.InvariantCulture)))} in {clock.ElapsedMilliseconds} ms");
            Assert.Equal((part.Word, part.Code), (said.Word, said.Code));
            Assert.All(part.Numbers, number => Assert.Contains(said.Numbers, found => Math.Abs(found - number) <= 0.01));
            if (part.Place is { } box)
                Assert.Contains(Enumerable.Range(0, Math.Max(0, said.Numbers.Length - 2)), at => Enumerable.Range(0, 3).All(axis =>
                    said.Numbers[at + axis] >= box[2 * axis] - 0.01 && said.Numbers[at + axis] <= box[(2 * axis) + 1] + 0.01));
            if (good)
                await Kept(objects, path);
        }
        finally
        {
            objects.Session.Close();
            File.Delete(path);
        }
    }

    // REP-15: undo and redo, and a save and an open, give the same bodies.
    private static async Task Kept(PlantedObjects objects, string path)
    {
        var before = await Bodies(objects.Session);
        foreach (var step in new Command[] { new UndoCommand(), new RedoCommand() })
            Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(step with { CommandId = Guid.NewGuid() })).Status);
        Assert.Equal(before, await Bodies(objects.Session));
        objects.Session.Close();
        using var backend = new ManifoldGeometryBackend();
        var opened = new DocumentSession(DesignHosting.CreateDefault(backend));
        try
        {
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(before, await Bodies(opened));
        }
        finally
        {
            opened.Close();
        }
    }

    private static Task<List<(Guid, string)>> Bodies(DocumentSession session) => session.Read((document, _) => document.Bodies
        .Select(body => (body.Handle.Id, MeasureTarget.SolidOf(SectionView.Live(document), body.Handle.Id).Solid!.Volume().ToString()!)).OrderBy(body => body.Id).ToList());

    private static RepeatShapeCommand Rib(double width, double height, double margin) => new()
    {
        BodyId = default, FeatureId = default, Element = "", Shape = "rib", Width = width, Height = height, Margin = margin, DirectionX = 1, DirectionY = 0, DirectionZ = 0,
    };

    private static async Task<RepeatShapeCommand> Row(PlantedObjects objects, Guid body, double[] at, RepeatShapeCommand row)
    {
        var face = (await objects.Asked<FaceInfo>(new GetFaceAtQuery { BodyId = body, X = at[0], Y = at[1], Z = at[2], Nx = at[3], Ny = at[4], Nz = at[5] })).Reference;
        return row with { BodyId = body, FeatureId = face.FeatureId, Element = face.Element, ItemId = face.ItemId };
    }

    private static async Task<Guid> Rowed(PlantedObjects objects, Guid body, double[] at, RepeatShapeCommand row) => await objects.Made(await Row(objects, body, at, row));

    private static async Task<Guid> FaceFeature(PlantedObjects objects, Guid body, double[] at) => (await Row(objects, body, at, Rib(1, 1, 1))).FeatureId;

    private static async Task<double> Volume(PlantedObjects objects, Guid body) => (await objects.Solid(body)).Volume().ToDouble();

    // A command that must be refused. The document must not change, and the numbers come from the message.
    private static async Task<Said> Refusal(PlantedObjects objects, Command command)
    {
        var version = await objects.Session.Read((document, _) => document.Version);
        var result = await objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
        if (result.Status == CommandStatus.Applied)
            return new(Good, "");
        Assert.Equal(version, await objects.Session.Read((document, _) => document.Version));
        return new(Refused, result.Error!.Code, [.. Regex.Matches(result.Error.Message, @"-?\d+(\.\d+)?").Select(match => double.Parse(match.Value, CultureInfo.InvariantCulture))]);
    }

    private static string Word(string outcome) => outcome switch { "pass" => Good, "fail" => Refused, _ => NotVerified };

    // The thinnest wall against 1.2 mm, and its two points.
    private static async Task<Said> Wall(PlantedObjects objects, Guid body)
    {
        var info = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = body.ToString(), WallRequirementId = await objects.Limit(1.2) });
        var wall = Assert.Single(info.Walls);
        return new(Word(info.Limits[0].Outcome), "wall", [.. new[] { wall.Thickness ?? double.NaN }, .. new[] { wall.PointA, wall.PointB }.OfType<DatumPoint>().SelectMany(point => new[] { point.X, point.Y, point.Z })]);
    }

    private static async Task<Said> Whole(PlantedObjects objects, Guid body)
    {
        var (box, wall) = (await Box(objects, body), await Wall(objects, body));
        return wall with { Numbers = [await Volume(objects, body), .. box, .. wall.Numbers] };
    }

    private static async Task<double[]> Box(PlantedObjects objects, Guid body)
        => (await objects.Session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result is Aabb box ? [box.MinX, box.MaxX, box.MinY, box.MaxY, box.MinZ, box.MaxZ] : [];

    private static async Task<Said> Pair(PlantedObjects objects, Guid one, Guid other)
    {
        var pair = Assert.Single((await objects.Asked<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = $"{one},{other}" })).Pairs);
        return pair is { Class: PairClass.Overlapping, Box: { } box }
            ? new(Refused, "overlap", pair.Volume, box.MinX, box.MaxX, box.MinY, box.MaxY, box.MinZ, box.MaxZ)
            : new(pair.Fault ? Refused : Good, "gap", pair.Gap);
    }

    // A rail with two ribs of 3 mm at x = 30 and x = 86. The carriage, from x = 40 to x = 60, goes along x at 1 mm above the rail.
    private static async Task<Said> Travel(PlantedObjects objects, double upper)
    {
        var rail = await Rowed(objects, await objects.Block(0, 120, 0, 40, 0, 6), [60, 20, 6, 0, 0, 1], Rib(4, 3, 30) with { Mode = "count", Count = 2 });
        var carriage = await objects.Block(40, 60, 5, 35, 7, 15);
        var end = await Row(objects, rail, [120, 20, 3, 1, 0, 0], Rib(1, 1, 1));
        var joint = await objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Slider, AsPlaced = true, ParentBodyId = rail, ParentFeatureId = end.FeatureId, ParentElement = end.Element, ParentItemId = end.ItemId,
            ChildBodyId = carriage, LowerDistance = 0, UpperDistance = upper,
        }, "jointId");
        var travel = await objects.Asked<TravelInfo>(new CheckTravelQuery { JointId = joint });
        return new(travel.Free == true ? Good : travel.Contact is null ? NotVerified : Refused, "travel", travel.Contact is { } contact ? [contact.Distance] : []);
    }
}
