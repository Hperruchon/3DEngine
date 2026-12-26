using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Lids;

// ADR-0315 (row B5.12, TASK-0693): the tongue and its groove. A second agent wrote Cases/tongue.json before the code: the volumes, the gaps and the places.
// The volumes come from the owned kernel and from the triangles of the backend.
public sealed class TongueTests
{
    private static readonly JsonNode Cases = JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Lids", "Cases", "tongue.json"))!;

    public static TheoryData<string> Good => Ids("good");

    public static TheoryData<string> Refused => Ids("refused");

    private static TheoryData<string> Ids(string list) => [.. Cases[list]!.AsArray().Select(item => (string)item!["id"]!)];

    private static JsonNode Case(string id) => Cases["good"]!.AsArray().Concat(Cases["refused"]!.AsArray()).Single(item => (string)item!["id"]! == id)!;

    private static double[] Numbers(JsonNode node) => [.. node.AsArray().Select(value => (double)value!)];

    private static async Task<(Guid Box, Guid Body)> Part(PlantedObjects objects, JsonNode part)
    {
        var (size, centre) = (Numbers(part["size"]!), Numbers(part["centre"]!));
        var box = await objects.Made(new CreateBoxCommand { SizeX = size[0], SizeY = size[1], SizeZ = size[2] });
        var body = part["wall"] is { } wall ? await objects.Made(new HollowBodyCommand { BodyId = box, Thickness = (double)wall!, OpenFaces = (string)part["open"]!, Keep = "outside" }) : box;
        return (box, centre.All(value => value == 0) ? body : await objects.Moved(body, centre[0], centre[1], centre[2]));
    }

    private static string Edges(KernelSolid solid, JsonNode item, double rim = 16.2)
    {
        var size = Numbers(item["a"]!["size"]!);
        FaceTag At(int axis, int sign, double value) => solid.Polygons.First(face =>
            Along(face.Plane.Normal, axis) * sign > 0 && face.Vertices.All(point => Math.Abs(Along(point, axis) - value) < 1e-6)).Tag;
        return string.Join('|', item["edges"]!.AsArray().Select(edge =>
        {
            var (side, loop) = ((string)edge!["side"]!, (string)edge["loop"]!);
            var (axis, sign) = ("xyz".IndexOf(side[1]), side[0] == '+' ? 1 : -1);
            var wall = loop == "outside" ? At(axis, sign, sign * size[axis] / 2) : At(axis, -sign, sign * ((size[axis] / 2) - (double)item["a"]!["wall"]!));
            return $"face:{wall},face:{(loop == "floor" ? At(2, 1, -13) : At(2, 1, rim))}";
        }));
    }

    private static double Along(Vector3R point, int axis)
    {
        var (x, y, z) = point.ToDoubles();
        return axis == 0 ? x : axis == 1 ? y : z;
    }

    private static void Same(JsonNode box, KernelSolid? solid)
    {
        var points = solid!.Polygons.SelectMany(face => face.Vertices).ToList();
        for (var axis = 0; axis < 3; axis++)
        {
            Assert.Equal(Numbers(box["min"]!)[axis], points.Min(point => Along(point, axis)), 1e-6);
            Assert.Equal(Numbers(box["max"]!)[axis], points.Max(point => Along(point, axis)), 1e-6);
        }
    }

    // The two bodies of the case, its tongue, and the result of its groove. A case with "after" starts from the bodies of that case, and then makes its change.
    private static async Task<(Guid A, Guid B, Guid Tongue, Guid Groove, CommandResult Last)> Made(PlantedObjects objects, string id)
    {
        var item = Case(id);
        if (item["after"] is { } after)
        {
            var start = await Made(objects, (string)after!);
            if ((string)item["change"]! == "SetTongue")
                return start with { Last = await objects.Session.Apply(new SetTongueCommand { TongueId = start.Tongue, Thickness = (double)item["thickness"]!, Height = (double)item["height"]! }) };
            var steps = await objects.Session.Read((document, _) => document.Log.Select(entry => entry.Command).OfType<CreateBoxCommand>().Select(box => box.CommandId).ToList());
            foreach (var (box, part) in new[] { (steps[1], item["b"]!), (steps[0], item["a"]!) })
            {
                var size = Numbers(part["size"]!);
                await objects.Made(new SetBoxSizeCommand { BoxId = box, SizeX = size[0], SizeY = size[1], SizeZ = size[2] }, "boxId");
            }

            return start;
        }

        var (a, b) = ((await Part(objects, item["a"]!)).Body, (await Part(objects, item["b"]!)).Body);
        var edges = Edges(await objects.Solid(a), item);
        var (id1, id2) = (Guid.NewGuid(), Guid.NewGuid());
        var tongue = await objects.Session.Apply(new AddTongueCommand { CommandId = id1, BodyId = a, Edges = edges, Thickness = (double)item["thickness"]!, Height = (double)item["height"]! });
        if (tongue.Error is not null)
            return (a, b, default, default, tongue);
        var groove = await objects.Session.Apply(new CutTongueGrooveCommand { CommandId = id2, TongueId = id1, BodyId = b, GapFunction = (string)item["function"]! });
        return (a, b, id1, groove.Error is null ? id2 : default, groove);
    }

    [NativeManifoldTheory]
    [MemberData(nameof(Good))]
    public async Task The_Tongue_And_The_Groove_Have_The_Volumes_And_The_Gap_Of_The_Case(string id)
    {
        using var objects = new PlantedObjects();
        var (a, b, tongue, groove, last) = await Made(objects, id);
        Assert.True(last.Error is null, $"{last.Error?.Code} {last.Error?.Message}");

        var (expect, volumes) = (Case(id)["expect"]!, Case(id)["expect"]!["volumes"]!);
        Assert.Equal((double)volumes["aAfter"]!, await LidTests.Volume(objects.Session, tongue), 1e-6);
        Assert.Equal((double)volumes["bAfter"]!, await LidTests.Volume(objects.Session, groove), 1e-6);
        Task<KernelSolid> Solid(Guid body) => objects.Session.Read((document, _) => KernelProjection.Solid(KernelWalk.Of(SectionView.Live(document)), body).Solid!);
        var (before, after) = (await Solid(a), await Solid(tongue));
        var (whole, cut) = (await Solid(b), await Solid(groove));
        Assert.Equal(((double)volumes["aBefore"]!, (double)volumes["bBefore"]!), (Math.Round(before.Volume().ToDouble(), 6), Math.Round(whole.Volume().ToDouble(), 6)));
        Same(expect["tongueBox"]!, PlanarBoolean.Subtract(after, before));
        Same(expect["cutBox"]!, PlanarBoolean.Subtract(whole, cut));
        Assert.Null(PlanarBoolean.Intersect(after, cut));
        Assert.All(await objects.Session.Read((document, _) => document.Bodies.ToList()), body => Assert.Null(body.Fault));
    }

    // Each refusal has its code and its place, and it changes no body.
    [NativeManifoldTheory]
    [MemberData(nameof(Refused))]
    public async Task A_Tongue_With_No_Room_Is_Refused_With_Its_Place(string id)
    {
        using var objects = new PlantedObjects();
        var (_, _, _, groove, last) = await Made(objects, id);
        var expect = Case(id)["expect"]!;
        Assert.True((string)expect["code"]! == last.Error?.Code, $"{last.Error?.Code} {last.Error?.Message}");
        if (expect["place"] is { } place)
        {
            var (x, y, z) = TonguePlace.Of(last.Error!.Message)!.Value;
            Assert.All(new[] { x, y, z }.Select((value, axis) => (value, axis)), at => Assert.InRange(at.value, Numbers(place["min"]!)[at.axis] - 1e-3, Numbers(place["max"]!)[at.axis] + 1e-3));
        }

        if (groove != default)
            Assert.Equal((double)Case("1-one-edge")["expect"]!["volumes"]!["bAfter"]!, await LidTests.Volume(objects.Session, groove), 1e-6);
    }

    // The walls that the review of the row found (box 40 x 30 x 20 with a wall of 3.2, plate 40 x 30). A later cut that leaves enough wall is good, and
    // a thicker tongue judges what is left. A groove needs a full roof, and a closed hole far under the roof does not make the roof thin.
    [NativeManifoldTheory]
    [InlineData("later cut beside", 14, 14.4, 20, 9, 11.5, 2.2, false)]
    [InlineData("later cut beside", 14, 14.4, 20, 9, 11.5, 1.65, true)]
    [InlineData("later cut under", 14, 5, 20, 5, 9.1, 1.6, true)]
    [InlineData("later cut under", 14, 5, 20, 5, 9.7, 1.65, false)]
    [InlineData("hole before", 14, 0, 13.9, 9, 15, 1.6, false)]
    [InlineData("hole before", 16, 12, 13.2, 10.5, 11.5, 1.6, true)]
    public async Task A_Wall_Counts_The_Cuts_Before_The_Groove_And_The_Cuts_Before_A_New_Size(string when, double top, double y0, double y1, double z0, double z1, double thickness, bool good)
    {
        using var objects = new PlantedObjects();
        var a = await objects.Made(new HollowBodyCommand { BodyId = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 20 }), Thickness = 3.2, OpenFaces = "+z", Keep = "outside" });
        var b = await objects.Block(-20, 20, -15, 15, 10, top);
        var item = JsonNode.Parse("""{ "a": { "size": [40, 30, 20], "wall": 3.2 }, "edges": [{ "side": "+y", "loop": "opening" }] }""")!;
        var tongue = await objects.Made(new AddTongueCommand { BodyId = a, Edges = Edges(await objects.Solid(a), item, 10), Thickness = 1.6, Height = 2 });
        Task<Guid> Pocket() => objects.Block(-10, 10, y0, y1, z0, z1);
        var before = when == "hole before";
        var last = await objects.Session.Apply(new CutTongueGrooveCommand { CommandId = Guid.NewGuid(), TongueId = tongue, BodyId = before ? await objects.Cut(b, await Pocket()) : b, GapFunction = "drop-in" });
        if (!before)
        {
            Assert.Null(last.Error);
            await objects.Cut(when == "later cut under" ? tongue : last.Outputs.TryGet<Guid>("bodyId", out var groove) ? groove : default, await Pocket());
            last = await objects.Session.Apply(new SetTongueCommand { TongueId = tongue, Thickness = thickness, Height = 2 });
        }

        Assert.Equal(good ? null : DiagnosticCodes.TongueNoRoom, last.Error?.Code);
    }

    // Finding E308: a new size judges the wall also when the part moves or joins another body before the cut. The first row is the case of the review.
    // The pocket is in the coordinates of the part after those steps. A step that the check cannot follow gives a warning, never silence.
    [NativeManifoldTheory]
    [InlineData("move", -10, 10, 5, 20, 5, 9.7, 1.65, DiagnosticCodes.TongueNoRoom)]
    [InlineData("move", -10, 10, 5, 20, 5, 9.1, 1.6, null)]
    [InlineData("turn", -20, -5, -10, 10, 5, 9.7, 1.65, DiagnosticCodes.TongueNoRoom)]
    [InlineData("move up,turn", -20, -5, -10, 10, 8, 12.7, 1.65, DiagnosticCodes.TongueNoRoom)]
    [InlineData("move up,turn", -20, -5, -10, 10, 8, 12.1, 1.6, null)]
    [InlineData("union", -10, 10, 5, 20, 5, 9.7, 1.65, DiagnosticCodes.TongueNoRoom)]
    [InlineData("union", -10, 10, 5, 20, 5, 9.1, 1.6, null)]
    [InlineData("place,union", -20, -5, -10, 10, 5, 9.7, 1.65, DiagnosticCodes.TongueNoRoom)]
    [InlineData("place,union", -20, -5, -10, 10, 5, 9.1, 1.6, null)]
    [InlineData("groove,move up", -10, 10, 14.4, 20, 12, 14.5, 2.2, DiagnosticCodes.TongueNoRoom)]
    [InlineData("groove,move up", -10, 10, 14.4, 20, 12, 14.5, 1.65, null)]
    [InlineData("tool", -10, 10, 14.4, 20, 9, 11.5, 1.65, DiagnosticCodes.TongueNotJudged)]
    [InlineData("mirror", 30, 50, 5, 20, 5, 9.7, 1.65, DiagnosticCodes.TongueNotJudged)]
    [InlineData("mirror", -10, 10, 5, 20, 5, 9.7, 1.65, DiagnosticCodes.TongueNoRoom)]
    [InlineData("mirror", 0, 0, 0, 0, 0, 0, 1.65, null)]
    [InlineData("groove,move up,fill", -5, 5, 8, 14.5, 12, 16, 1.65, DiagnosticCodes.TongueNoRoom)]
    [InlineData("groove,fill", -5, 5, 8, 14.5, 9.5, 13, 1.65, DiagnosticCodes.TongueNoRoom)]
    [InlineData("groove,skew", 0, 0, 0, 0, 0, 0, 1.65, null)]
    public async Task A_New_Size_Judges_The_Wall_After_A_Move_Or_A_Union(string steps, double x0, double x1, double y0, double y1, double z0, double z1, double thickness, string? code)
    {
        using var objects = new PlantedObjects();
        var box = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 20 });
        var a = await objects.Made(new HollowBodyCommand { BodyId = box, Thickness = 3.2, OpenFaces = "+z", Keep = "outside" });
        var item = JsonNode.Parse("""{ "a": { "size": [40, 30, 20], "wall": 3.2 }, "edges": [{ "side": "+y", "loop": "opening" }] }""")!;
        var tongue = await objects.Made(new AddTongueCommand { BodyId = a, Edges = Edges(await objects.Solid(a), item, 10), Thickness = 1.6, Height = 2 });
        var groove = await objects.Made(new CutTongueGrooveCommand { CommandId = Guid.NewGuid(), TongueId = tongue, BodyId = await objects.Block(-20, 20, -15, 15, 10, 14), GapFunction = "drop-in" });
        var part = steps.StartsWith("groove", StringComparison.Ordinal) ? groove : tongue;
        foreach (var step in steps.Split(','))
        {
            part = step switch
            {
                "move" => await objects.Made(new TranslateCommand { BodyId = part, Dx = 0, Dy = 0.5, Dz = 0 }),
                "move up" => await objects.Made(new TranslateCommand { BodyId = part, Dx = 0, Dy = 0, Dz = 3 }),
                "turn" => await objects.Made(new RotateCommand { BodyId = part, Qw = 1, Qx = 0, Qy = 0, Qz = 1 }),
                "place" => await objects.Made(new PlaceBodyCommand { BodyId = part, Qw = 1, Qx = 0, Qy = 0, Qz = 1, Dx = 0, Dy = 0, Dz = 0 }),
                "union" => await objects.Joined(await objects.Block(20, 30, -15, 15, -10, 0), part),
                "mirror" => await objects.Made(new MirrorBodyCommand { BodyId = part, Mode = "joined", FeatureId = box, Element = "+x" }),
                "skew" => await objects.Made(new RotateCommand { BodyId = part, Qw = 0.9, Qx = 0.1, Qy = 0.2, Qz = 0.3 }),
                "fill" => await objects.Joined(await objects.Block(x0, x1, y0, y1, z0, z1), part),
                "tool" => await objects.Cut(await objects.Block(-50, 50, -50, 50, -50, 50), part),
                _ => part,
            };
        }

        if (x1 > x0 && !steps.EndsWith("fill", StringComparison.Ordinal))
            await objects.Cut(part, await objects.Block(x0, x1, y0, y1, z0, z1));
        var set = new SetTongueCommand { TongueId = tongue, Thickness = thickness, Height = 2 };
        var last = await objects.Session.Apply(set);
        Assert.Equal(code, last.Error?.Code ?? last.Diagnostics.SingleOrDefault()?.Code);
        Assert.Equal(code == DiagnosticCodes.TongueNoRoom, last.Error is not null);
        if (last.Error is not { } error)
            return;
        // The place is on the wall of the pocket, where the part is now.
        var (x, y, _) = TonguePlace.Of(error.Message)!.Value;
        Assert.InRange(x, x0, x1);
        Assert.InRange(y, y0 - 0.5, y1);
        // An old project that holds such a command opens as before.
        SketchResults.ApplyingEntry.Value = true;
        Assert.Null(await objects.Session.Read((document, _) => TongueShape.Resized(SectionView.Live(document), set).Code));
    }

    // The second look of the review: the tongue has two parts, and the other body ends at the second one or before it.
    [NativeManifoldTheory]
    [InlineData(-11.8)]
    [InlineData(-10)]
    [InlineData(0)]
    public async Task A_Part_Of_The_Tongue_That_Is_Not_Under_The_Other_Body_Has_No_Roof_To_Judge(double from)
    {
        using var objects = new PlantedObjects();
        var a = await objects.Made(new HollowBodyCommand { BodyId = await objects.Made(new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 20 }), Thickness = 3.2, OpenFaces = "+z", Keep = "outside" });
        var b = await objects.Block(-20, 20, from, 15, 10, 14);
        var item = JsonNode.Parse("""{ "a": { "size": [40, 30, 20], "wall": 3.2 }, "edges": [{ "side": "+y", "loop": "opening" }, { "side": "-y", "loop": "opening" }] }""")!;
        var tongue = await objects.Made(new AddTongueCommand { BodyId = a, Edges = Edges(await objects.Solid(a), item, 10), Thickness = 1.6, Height = 2 });
        Assert.Null((await objects.Session.Apply(new CutTongueGrooveCommand { CommandId = Guid.NewGuid(), TongueId = tongue, BodyId = b, GapFunction = "drop-in" })).Error);
    }

    // One group is one undo. The commands come back from a file with the same bodies.
    [NativeManifoldFact]
    public async Task One_Undo_Removes_Both_And_A_Thin_Wall_Is_A_Fault_And_A_File_Keeps_Them()
    {
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var objects = new PlantedObjects();
            var session = objects.Session;
            DocumentFile.Create(session, path);
            var (a, (box, b)) = ((await Part(objects, Case("1-one-edge")["a"]!)).Body, await Part(objects, Case("1-one-edge")["b"]!));
            var item = Case("1-one-edge").DeepClone();
            item["edges"]![0]!["side"] = "-y";
            var edges = Edges(await objects.Solid(a), item);
            var (tongue, group) = (Guid.NewGuid(), Guid.NewGuid());
            Task<List<BodyRecord>> Bodies() => session.Read((document, _) => document.Bodies.ToList());
            var before = await Bodies();
            Assert.Null((await session.Apply(new AddTongueCommand { CommandId = tongue, GroupId = group, BodyId = a, Edges = edges, Thickness = 1.6, Height = 2 })).Error);
            Assert.Null((await session.Apply(new CutTongueGrooveCommand { CommandId = Guid.NewGuid(), GroupId = group, TongueId = tongue, BodyId = b, GapFunction = "drop-in" })).Error);

            Assert.Null((await session.Apply(new UndoCommand())).Error);
            Assert.Equal(before, await Bodies());
            Assert.Null((await session.Apply(new RedoCommand())).Error);
            Assert.Null((await session.Apply(new SetTongueCommand { TongueId = tongue, Thickness = 2, Height = 2.5 })).Error);
            var after = await Bodies();

            // As 7c on the other side: a new size of the plate makes the wall beside the groove too thin. The body has the fault with its place, and an undo takes it away.
            await objects.Made(new SetBoxSizeCommand { BoxId = box, SizeX = 106.4, SizeY = 64.918, SizeZ = 4 }, "boxId");
            var place = TonguePlace.Of((await Bodies()).Single(body => body.Fault is not null).Fault!.Message);
            Assert.InRange(-place!.Value.Y, Numbers(Case("7c-side-wall-0.799")["expect"]!["place"]!["min"]!)[1] - 1e-3, Numbers(Case("7c-side-wall-0.799")["expect"]!["place"]!["max"]!)[1] + 1e-3);
            Assert.Null((await session.Apply(new UndoCommand())).Error);
            session.Close();

            using var second = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(second));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(after, await opened.Read((document, _) => document.Bodies.ToList()));
            Assert.Equal((double)Case("6-set-tongue")["expect"]!["volumes"]!["aAfter"]!, await LidTests.Volume(opened, tongue), 1e-6);
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }
}
