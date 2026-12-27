using System.Text.Json;
using System.Text.Json.Nodes;
using Design.Contracts.Fits;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Fits;

// ADR-0299 items 3 to 7 (row B1.2, TASK-0660): the gap and the word of each function between flat faces. RoundFitsTests has the
// round faces. The expected answers are the files of
// Design.Tests/Fits/Cases, written before the code. ADR-0299 names this file in enforced-by.
public sealed class CheckFitsTests
{
    internal static JsonNode Case(string file, string id)
        => JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Fits", "Cases", file))!["cases"]!.AsArray().Single(item => (string)item!["id"]! == id)!;

    // The name of the face of a body that is on a plane across one axis, with its normal toward the low side (-1) or the high side (1).
    internal static async Task<string> Face(PlantedObjects objects, Guid body, char axis, int side, double at, double within = 0.06)
    {
        double On(double x, double y, double z) => axis == 'x' ? x : axis == 'y' ? y : z;
        var faces = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces;
        var face = Assert.Single(faces, face => face.Normal is { } n && On(n.X, n.Y, n.Z) * side > 0.99 && Math.Abs(On(face.Point.X, face.Point.Y, face.Point.Z) - at) < within);
        return Name(face.Reference);
    }

    internal static string Name(DatumReference face) => $"face:{face.FeatureId}:{face.Element}{(face.ItemId is { } item ? $":{item}" : "")}";

    internal static Task<Guid> Fit(PlantedObjects objects, string function, params string[] faces) => Fit(objects, function, null, null, faces);

    internal static Task<Guid> Fit(PlantedObjects objects, string function, double? low, double? high, params string[] faces)
        => objects.Made(new AddFitCommand { Function = function, Faces = string.Join(',', faces), Minimum = low, Maximum = high }, "fitId");

    internal static Task<FitsCheckInfo> Check(PlantedObjects objects) => objects.Asked<FitsCheckInfo>(new CheckFitsQuery());

    // The function "slide-wide" between the sides of a lid of a width and the sides of the groove of box 1.
    private static async Task Sides(PlantedObjects objects, Guid box, Guid lid, double width, double dy = 0)
        => await Fit(objects, FitRecord.SlideWide, await Face(objects, lid, 'y', -1, 33.2 - (width / 2) + dy), await Face(objects, box, 'y', 1, 1.6),
            await Face(objects, lid, 'y', 1, 33.2 + (width / 2) + dy), await Face(objects, box, 'y', -1, 64.8));

    // True when a line has each value of the expected answer. A field that the cases have and a line does not is left out by name.
    internal static bool Holds(FitLine line, JsonObject expected)
    {
        var given = JsonSerializer.SerializeToNode(line, new JsonSerializerOptions(JsonSerializerDefaults.Web))!.AsObject();
        given["range"] = new JsonArray(line.Minimum, line.Maximum);
        given["gap"] = line.TotalGap;
        given["axisDistanceAtTheEnds"] = line.AxisDistance;
        return expected.Where(field => field.Key is not ("lostFace" or "afterUndo" or "beforeRowB13")).All(field => Same(given[field.Key], field.Value));
    }

    private static bool Same(JsonNode? given, JsonNode? expected) => (given, expected) switch
    {
        (JsonArray a, JsonArray b) => a.Count == b.Count && a.Zip(b).All(pair => Same(pair.First, pair.Second)),
        (JsonValue a, JsonValue b) when b.GetValueKind() == JsonValueKind.Number => a.GetValueKind() == JsonValueKind.Number && Math.Abs((double)a - (double)b) < 0.0000006,
        _ => JsonNode.DeepEquals(given, expected),
    };

    // The line has the expected answer, and it does not have the answer of the planted error.
    internal static void Agrees(JsonNode test, FitLine line, string? part = null)
    {
        var expected = (part is null ? test["expected"]! : test["expected"]![part]!).AsObject();
        Assert.True(Holds(line, expected), $"{test["id"]}: {JsonSerializer.Serialize(line)}");
        var wrong = expected.DeepClone().AsObject();
        foreach (var (name, value) in test["plantedError"]!["wouldGive"]!.AsObject())
            wrong[name] = value?.DeepClone();
        Assert.False(Holds(line, wrong), $"{test["id"]}: the planted error is not seen.");
    }

    // The lids of lids.json: the ten lids of annex.md, section 4, and four more.
    [NativeManifoldTheory]
    [InlineData("FIT-1")]
    [InlineData("FIT-2")]
    [InlineData("FIT-3")]
    [InlineData("FIT-4")]
    [InlineData("FIT-5")]
    [InlineData("FIT-6")]
    [InlineData("FIT-7")]
    [InlineData("FIT-8")]
    [InlineData("FIT-9")]
    [InlineData("FIT-10")]
    [InlineData("FIT-61")]
    [InlineData("FIT-62")]
    [InlineData("FIT-63")]
    [InlineData("FIT-64")]
    public async Task Each_Lid_Has_The_Answer_Of_Its_Case(string id)
    {
        var test = Case("lids.json", id);
        var (width, moved) = ((double)test["given"]!["lid"]!, test["given"]!["moved"]!.AsArray().Select(value => (double)value!).ToArray());
        using var objects = new PlantedObjects();
        var box = await objects.Box1();
        var lid = await objects.Moved(await objects.Lid1(width), moved[0], moved[1], moved[2]);
        var rests = test["given"]!["functions"] is not null;
        if (rests || test["given"]!["function"] is not null)
            await Sides(objects, box, lid, width, moved[1]);
        if (rests)
            await Rest(objects, box, lid);

        var info = await Check(objects);

        Agrees(test, info.Lines[0], rests ? "sides" : null);
        if (rests)
            Agrees(test, info.Lines[1], "rest");
        Assert.Equal((rests ? 2 : 1, info.Lines[0].Verdict), (info.Lines.Count, info.Verdict));
    }

    private static async Task Rest(PlantedObjects objects, Guid box, Guid lid)
        => await Fit(objects, FitRecord.Rest, await Face(objects, lid, 'z', -1, 32.4), await Face(objects, box, 'z', 1, 32.4));

    // FIT-64, "agrees": the line "rest" is the same for the lid of 63.25, which is in the walls, because the line of the sides says it.
    [NativeManifoldFact]
    public async Task An_Overlap_Is_The_Fault_Of_The_Function_Whose_Faces_Show_It()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = (await objects.Box1(), await objects.Lid1(63.25));
        await Sides(objects, box, lid, 63.25);
        await Rest(objects, box, lid);

        var info = await Check(objects);

        // The back end of the lid also touches the end of the groove, and no function names it.
        Assert.Equal([("refused", "overlap"), ("good", null), ("not-verified", FitReason.Contact)], info.Lines.Select(line => (line.Verdict, line.Reason)));
        Assert.Equal("refused", info.Verdict);
    }

    // FIT-31 and FIT-33: one side of the lid is oblique. FIT-32: the good lid is turned.
    [NativeManifoldTheory]
    [InlineData("FIT-31", 64.535)]
    [InlineData("FIT-32", 64.635)]
    [InlineData("FIT-33", 64.630)]
    public async Task Faces_That_Are_Not_Parallel_Are_Not_Verified(string id, double front)
    {
        using var objects = new PlantedObjects();
        var box = await objects.Box1();
        Guid lid;
        if (id == "FIT-32")
        {
            lid = await objects.Moved(await objects.Block(-52.4, 52.4, -31.435, 31.435, 32.46, 34.86), 0, 0, 0);
            lid = await objects.Moved(await objects.Made(new RotateCommand { BodyId = lid, Qw = 1, Qx = 0, Qy = 0, Qz = 0.0005 }), 55, 33.2, 0);
        }
        else
        {
            lid = await objects.Moved(await objects.Profile(2.4, (2.6, 1.765), (107.4, 1.765), (107.4, front), (2.6, 64.635)), 0, 0, 32.46);
        }

        await Sides(objects, box, lid, 62.87);

        var line = Assert.Single((await Check(objects)).Lines);

        Agrees(Case("not-verified.json", id), line);
        Assert.Null(line.TotalGap);
    }

    // FIT-21: the lid as an STL file has no named face, so it has no function, and the pair is not verified.
    [NativeManifoldFact]
    public async Task A_Lid_Of_An_Stl_File_Is_Not_Verified()
    {
        using var objects = new PlantedObjects();
        await objects.Box1();
        var (low, high) = (new[] { 2.6f, 1.765f, 32.46f }, new[] { 107.4f, 64.635f, 34.86f });
        await objects.Mesh([.. PlantedObjects.BoxTriangles.Select(triangle => triangle.SelectMany(c => Enumerable.Range(0, 3).Select(i => ((c >> i) & 1) == 0 ? low[i] : high[i])).ToArray())]);

        Agrees(Case("not-verified.json", "FIT-21"), Assert.Single((await Check(objects)).Lines));
    }

    // FIT-41: a cut removes the high side of the lid. The line names the face, and Undo brings the good answer back.
    [NativeManifoldFact]
    public async Task A_Lost_Face_Is_Named_And_No_Other_Face_Takes_Its_Place()
    {
        var test = Case("not-verified.json", "FIT-41");
        using var objects = new PlantedObjects();
        var box = await objects.Box1();
        var lid = await objects.Moved(await objects.Lid1(62.87), 1, 0, 0.06);
        await Sides(objects, box, lid, 62.87);
        var high = await Face(objects, lid, 'y', 1, 64.635);
        await objects.Cut(lid, await objects.Block(0, 110, 64.5, 66, 32, 35));

        var line = (await Check(objects)).Lines[0];

        Agrees(test, line);
        Assert.Equal(high, Name(line.LostFace!));
        await objects.Session.Apply(new UndoCommand());
        Assert.True(Holds((await Check(objects)).Lines[0], test["expected"]!["afterUndo"]!.AsObject()));
    }

    // A slot of 10 in a block, x 0 to 20, y 0 to 20, with a bar of a width in its middle, and the faces of the two in the order of a function.
    private static async Task<(Guid Block, Guid Bar, string[] Faces)> Slot(PlantedObjects objects, double width, double dy = 0, double x = 1)
    {
        var block = await objects.Cut(await objects.Block(0, 20, 0, 20, 0, 10), await objects.Block(-1, 21, 5, 15, 5, 11));
        var (low, high) = (10 + dy - (width / 2), 10 + dy + (width / 2));
        var bar = await objects.Block(x, x + 18, low, high, 6, 9);
        return (block, bar, [await Face(objects, bar, 'y', -1, low), await Face(objects, block, 'y', 1, 5), await Face(objects, bar, 'y', 1, high), await Face(objects, block, 'y', -1, 15)]);
    }

    // The other functions on a slot of 10: H7/p6 is -0.024 to 0, H7/h6 is 0 to 0.024. The faces of the slot can come first.
    [NativeManifoldTheory]
    [InlineData("press", 10.01, 0, "not-verified", "hold not calculated")]
    [InlineData("press", 9.99, 0, "refused", "too wide")]
    [InlineData("press", 10.03, 0, "refused", "too tight")]
    [InlineData("center", 9.99, 0, "good", null)]
    [InlineData("center", 9.99, 0.002, "not-verified", "axes not in line")]
    [InlineData("drop-in", 9.8, 0, "good", null)]
    [InlineData("lock-turn", 9.8, 0, "not-verified", "turn not calculated")]
    [InlineData("never-touch", 9.8, 0, "good", null)]
    [InlineData("never-touch", 9.8, 0.05, "refused", "too tight")]
    public async Task Each_Function_Has_Its_Own_Test(string function, double width, double dy, string verdict, string? reason)
    {
        foreach (var slotFirst in new[] { false, true })
        {
            using var objects = new PlantedObjects();
            var (_, _, f) = await Slot(objects, width, dy);
            double? low = function is "never-touch" or "lock-turn" ? 0.08 : null;
            await Fit(objects, function, low, function == "lock-turn" ? 0.5 : null, slotFirst ? [f[1], f[0], f[3], f[2]] : f);

            var line = Assert.Single((await Check(objects)).Lines);

            Assert.Equal((verdict, reason), (line.Verdict, line.Reason));
        }
    }

    // Two taps: the app names the only opposite face of each body, with the two widths, and gives no word.
    [NativeManifoldFact]
    public async Task Two_Faces_Of_A_Slide_Give_Their_Opposite_Faces()
    {
        using var objects = new PlantedObjects();
        var (_, _, f) = await Slot(objects, 9.8);
        await Fit(objects, FitRecord.SlideWide, f[0], f[1]);

        var line = Assert.Single((await Check(objects)).Lines);

        Assert.Equal(("not-verified", FitReason.NoOppositeFace), (line.Verdict, line.Reason));
        Assert.Equal((f[2], f[3], 9.8, 10), (Name(line.Opposite!.FaceA), Name(line.Opposite.FaceB), Math.Round(line.Opposite.WidthA, 9), line.Opposite.WidthB));
    }

    // The faces of the function are good each time, and something else is not: a word "good" here is the worst fault.
    [NativeManifoldTheory]
    [InlineData("out", "faces not in front of each other")]
    [InlineData("bump", "another place is nearer")]
    [InlineData("rib", "overlap")]
    [InlineData("declared", "declared overlap")]
    [InlineData("pin", "round face near the other body")]
    [InlineData("copy", "face on two bodies")]
    public async Task A_Good_Gap_Is_Not_Good_When_Something_Else_Decides(string what, string reason)
    {
        using var objects = new PlantedObjects();
        var (block, bar, f) = await Slot(objects, 9.8, 0, what == "out" ? 30 : 1);
        await Fit(objects, FitRecord.SlideWide, f);
        if (what == "bump")
            await objects.Joined(block, await objects.Block(8, 10, 4, 5.05, 5, 10));
        else if (what is "rib" or "declared")
            block = await objects.Joined(block, await objects.Block(8, 10, 9, 11, 4, 6.001));
        else if (what == "pin")
        {
            // Above the bar, a facet of the pin is at 0.1005 from the wall, and its true surface at 0.097.
            var half = Math.PI / 128;
            var pin = await objects.Made(new CreateCylinderCommand { Radius = 3, Height = 2.9 });
            pin = await objects.Made(new RotateCommand { BodyId = pin, Qw = Math.Cos(half), Qx = 0, Qy = 0, Qz = Math.Sin(half) });
            await objects.Joined(bar, await objects.Moved(pin, 10, 5.1005 + (3 * Math.Cos(Math.PI / 64)), 7));
        }
        else if (what == "copy")
            await objects.Made(new AddInstanceCommand { SourceId = bar, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 50 });
        if (what == "declared")
            await objects.Made(new AddIntendedContactCommand { BodyIdA = block, BodyIdB = bar }, "contactId");

        var info = await Check(objects);

        Assert.Equal((what == "rib" ? "refused" : "not-verified", reason), (info.Lines[0].Verdict, info.Lines[0].Reason));
        Assert.NotEqual("good", info.Verdict);
    }

    // A pin of 4 has 0.1 at its two ends. Its round side does not go past its ends, so it does not change this gap (TASK-1650). Beside a wall at 0.001,
    // the true surface can be in the wall.
    [NativeManifoldTheory]
    // A round post of 14.4 in the block counts only when its own true surface can come to the pin (P0.536, ADR-0859 item 7).
    [InlineData(0.05, 0.1, null, "good", null)]
    [InlineData(0.05, 0.05, null, "good", null)]
    [InlineData(0.05, 0.155, null, "good", null)]
    [InlineData(0.001, 0.1, null, "not-verified", FitReason.RoundFaceNear)]
    [InlineData(0.05, 0.1, 2.0, "good", null)]
    [InlineData(0.05, 0.1, 0.001, "not-verified", FitReason.RoundFaceNear)]
    public async Task The_Round_Side_Of_A_Pin_Does_Not_Stop_The_Gap_Of_Its_Ends(double beside, double under, double? post, string verdict, string? reason)
    {
        using var objects = new PlantedObjects();
        var block = await objects.Cut(await objects.Block(0, 20, 0, 20, 0, 20), await objects.Block(10 - beside, 21, -1, 21, 5, 15));
        if (post is { } far)
            block = await objects.Joined(block, await objects.Bar(14.4, 12 + 2 + 7.2 + far, 10, 0, 20));
        var pin = await objects.Bar(4, 12, 10, 5 + under, 14.8 + under);
        await Fit(objects, FitRecord.SlideWide, await Face(objects, pin, 'z', -1, 5 + under), await Face(objects, block, 'z', 1, 5), await Face(objects, pin, 'z', 1, 14.8 + under), await Face(objects, block, 'z', -1, 15));

        var line = (await Check(objects)).Lines[0];

        Assert.Equal((verdict, reason), (line.Verdict, line.Reason));
    }

    // One flat face can have two polygons on an edge of a round face. The true surface stops there only when they cover the edge, and a polygon on another plane does not (TASK-1663).
    [Theory]
    [InlineData(10, false)]
    [InlineData(15, true)]
    public void A_Face_On_Another_Plane_Does_Not_Cover_The_Edge_Of_A_Round_Side(int height, bool meets)
    {
        FaceTag end = new(Guid.NewGuid(), "+z");
        FlatGap.Face End(int x, int z) => FlatGap.Face.Of([new([new(x, 0, z), new(x + 1, 0, z), new(x + 1, 1, z), new(x, 1, z)], new PlaneR(new Vector3R(0, 0, 1), z), end)]);
        KernelPolygon side = new([new(-1, 0, 0), new(1, 0, 0), new(1, 0, 10), new(-1, 0, 10)], new PlaneR(new Vector3R(0, -1, 0), 0), end with { Element = "side" });
        var above = Rational.FromDouble(10.05);

        var space = new TrueRoundSpace(side, 0.1, [End(-1, 10), End(0, height)]);

        Assert.Equal(meets, space.Meets([new(-1, -1, above), new(1, -1, above), new(1, 1, above), new(-1, 1, above)], new(new(0, 0, 1), 0, 0)));
    }

    // Two round sides of 50 face each other with their flat parts. The drawing has 0.07 between them, but the true sides overlap by 0.05 (TASK-1650).
    [NativeManifoldFact]
    public async Task Two_Round_Sides_That_Overlap_Beside_The_Gap_Are_Not_Good()
    {
        using var objects = new PlantedObjects();
        var (x, y) = (99.95 * Math.Cos(Math.PI / 64), 99.95 * Math.Sin(Math.PI / 64));
        var block = await objects.Joined(await objects.Block(-60, 160, -60, 60, -5, 0), await objects.Bar(100, x, y, -1, 11));
        block = await objects.Joined(block, await objects.Block(-60, 160, -60, 60, 10, 15));
        var wheel = await objects.Bar(100, 0, 0, 0.1, 9.9);
        await Fit(objects, FitRecord.SlideWide, await Face(objects, wheel, 'z', -1, 0.1), await Face(objects, block, 'z', 1, 0), await Face(objects, wheel, 'z', 1, 9.9), await Face(objects, block, 'z', -1, 10));

        var line = (await Check(objects)).Lines[0];

        Assert.Equal(("not-verified", FitReason.RoundFaceNear), (line.Verdict, line.Reason));
    }

    // Two bumps of the block touch the bar, and each touch has its function "rest". The bar cannot slide by 0.2.
    [NativeManifoldFact]
    public async Task A_Nearer_Place_With_Its_Own_Function_Still_Counts()
    {
        using var objects = new PlantedObjects();
        var (block, bar, f) = await Slot(objects, 9.8);
        block = await objects.Joined(block, await objects.Block(8, 10, 4, 5.1, 4, 10), await objects.Block(8, 10, 14.9, 16, 4, 10));
        await Fit(objects, FitRecord.SlideWide, f);
        await Fit(objects, FitRecord.Rest, f[0], await Face(objects, block, 'y', 1, 5.1, 0.001));

        var info = await Check(objects);

        Assert.Equal(("not-verified", FitReason.NearerPlace), (info.Lines[0].Verdict, info.Lines[0].Reason));
    }

    // The bar of 10.01 is pressed in the slot of 10 and rests on its floor. With a rib of 2 mm in the bar, "rest" is not good.
    [NativeManifoldTheory]
    [InlineData(false, "good", null)]
    [InlineData(true, "refused", "overlap")]
    public async Task An_Overlap_That_Is_Expected_Does_Not_Hide_Another_One(bool rib, string verdict, string? reason)
    {
        using var objects = new PlantedObjects();
        var block = await objects.Cut(await objects.Block(0, 20, 0, 20, 0, 10), await objects.Block(-1, 21, 5, 15, 5, 11));
        if (rib)
            block = await objects.Joined(block, await objects.Block(8, 10, 9, 11, 4, 7));
        var bar = await objects.Block(1, 19, 4.995, 15.005, 5, 9);
        await Fit(objects, FitRecord.Press, await Face(objects, bar, 'y', -1, 4.995), await Face(objects, block, 'y', 1, 5), await Face(objects, bar, 'y', 1, 15.005), await Face(objects, block, 'y', -1, 15));
        await Fit(objects, FitRecord.Rest, await Face(objects, bar, 'z', -1, 5), await Face(objects, block, 'z', 1, 5));

        var line = (await Check(objects)).Lines[1];

        Assert.Equal((verdict, reason), (line.Verdict, line.Reason));
    }

    // The bar is pressed between two walls that it enters by 0.005. A third wall, beside the first one, enters it by 0.002 at the same height. No
    // function names this wall, so "rest" is not good.
    [NativeManifoldFact]
    public async Task An_Overlap_Beside_The_Faces_Of_A_Function_Is_Another_One()
    {
        using var objects = new PlantedObjects();
        var block = await objects.Joined(await objects.Block(0, 60, 0, 20, 0, 5), await objects.Block(0, 30, 0, 5, 4, 10), await objects.Block(0, 60, 15, 20, 4, 10), await objects.Block(40, 60, 0, 4.997, 4, 10));
        var bar = await objects.Block(1, 59, 4.995, 15.005, 5, 9);
        await Fit(objects, FitRecord.Press, await Face(objects, bar, 'y', -1, 4.995), await Face(objects, block, 'y', 1, 5, 0.001), await Face(objects, bar, 'y', 1, 15.005), await Face(objects, block, 'y', -1, 15));
        await Fit(objects, FitRecord.Rest, await Face(objects, bar, 'z', -1, 5), await Face(objects, block, 'z', 1, 5));

        var line = (await Check(objects)).Lines[1];

        Assert.Equal(("refused", "overlap"), (line.Verdict, line.Reason));
    }

    // A round pin whose facet is at 0.505 has its true surface nearer than the minimum of 0.5. A cut can leave one facet, which looks flat.
    [NativeManifoldTheory]
    [InlineData(10, false)]
    [InlineData(100, true)]
    public async Task The_True_Surface_Of_A_Round_Face_Decides(double radius, bool oneFacet)
    {
        using var objects = new PlantedObjects();
        var half = Math.PI / 128;
        var pin = await objects.Made(new CreateCylinderCommand { Radius = radius, Height = 20 });
        pin = await objects.Made(new RotateCommand { BodyId = pin, Qw = Math.Cos(half), Qx = 0, Qy = 0, Qz = Math.Sin(half) });
        pin = await objects.Moved(pin, 40, 19.495 - (radius * Math.Cos(Math.PI / 64)), 10);
        if (oneFacet)
            pin = await objects.Cut(pin, await objects.Block(-200, 38, -300, 40, -5, 25), await objects.Block(42, 200, -300, 40, -5, 25), await objects.Block(30, 50, -300, 0, -5, 25));
        var part = await objects.Joined(await objects.Block(0, 20, 0, 19.498, 0, 20), await objects.Block(0, 40, 0, 5, 0, 20), pin);
        var other = await objects.Block(-5, 60, 20, 30, 0, 20);
        await Fit(objects, FitRecord.NeverTouch, 0.5, null, await Face(objects, part, 'y', 1, 19.498, 0.001), await Face(objects, other, 'y', -1, 20));

        var line = Assert.Single((await Check(objects)).Lines);

        Assert.Equal(("not-verified", FitReason.RoundFaceNear), (line.Verdict, line.Reason));
    }

    // FIT-105: a slot of 300 has no range for H7/h6, and the word is not "good" for a gap of 0.02.
    [NativeManifoldFact]
    public async Task A_Size_With_No_Range_Is_Not_Verified()
    {
        using var objects = new PlantedObjects();
        var block = await objects.Cut(await objects.Block(0, 20, 0, 320, 0, 10), await objects.Block(-1, 21, 10, 310, 5, 11));
        var bar = await objects.Block(1, 19, 10.01, 309.99, 6, 9);
        await Fit(objects, FitRecord.Center, await Face(objects, bar, 'y', -1, 10.01), await Face(objects, block, 'y', 1, 10), await Face(objects, bar, 'y', 1, 309.99), await Face(objects, block, 'y', -1, 310));

        var line = Assert.Single((await Check(objects)).Lines);

        Assert.Equal(("not-verified", FitReason.NoRange, 300), (line.Verdict, line.Reason, line.Size));
    }

    // A Document with no function and no pair has nothing that was verified.
    [NativeManifoldFact]
    public async Task An_Empty_List_Is_Not_Good()
    {
        using var objects = new PlantedObjects();
        await objects.Block(0, 1, 0, 1, 0, 1);

        var info = await Check(objects);

        Assert.Equal(("not-verified", 0), (info.Verdict, info.Lines.Count));
    }
}
