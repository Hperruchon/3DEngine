using System.Globalization;
using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Repeat;

// ADR-0606 items 11 and 12 (row B6.3, TASK-1219): the change, the removal, the rebuild and the undo of a row of ribs, against the answers that were
// written before the code (REP-2, REP-3 and REP-21 of Design.Tests/Repeat/Cases/repeat.json).
public sealed class SetRepeatTests
{
    private const double Near = 1e-6;

    private static readonly JsonNode Cases = JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Repeat", "Cases", "repeat.json"))!["cases"]!;

    private static JsonNode Answer(string id) => Cases.AsArray().Single(item => (string)item!["id"]! == id)!["answer"]!;

    private static double Number(JsonNode? node)
        => node!.ToString().Split('/').Select(part => double.Parse(part, CultureInfo.InvariantCulture)).Aggregate((a, b) => a / b);

    // The row of the cases, along X: 1.2 wide, 0.8 high, a wish of 4.8 and 3.2 at the two ends.
    private static RepeatShapeCommand Row(Guid body, Guid feature, string element = "+z") => new()
    {
        BodyId = body, FeatureId = feature, Element = element, Shape = "rib", Width = 1.2, Height = 0.8,
        DirectionX = 1, DirectionY = 0, DirectionZ = 0, Pitch = 4.8, Margin = 3.2,
    };

    private static SetRepeatCommand Change(Guid row) => new()
    {
        RepeatId = row, Shape = "rib", Width = 1.2, Height = 0.8, DirectionX = 1, DirectionY = 0, DirectionZ = 0, Pitch = 4.8, Margin = 3.2,
    };

    private static Task<Guid> Plate(PlantedObjects objects, double x = 106.4, double y = 37.32, double z = 5)
        => objects.Made(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z });

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = command.CommandId == Guid.Empty ? Guid.NewGuid() : command.CommandId });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task<ErrorDetail> Refused(PlantedObjects objects, Command command, string code, Guid? commandId = null)
    {
        var before = await objects.Session.Read((document, _) => (Bodies: document.Bodies.ToList(), document.Log.Count));
        var result = await objects.Session.Apply(command with { CommandId = commandId ?? Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Rejected && result.Error?.Code == code, $"{command}: {result.Status} {result.Error?.Code} {result.Error?.Message}");
        var after = await objects.Session.Read((document, _) => (Bodies: document.Bodies.ToList(), document.Log.Count));
        Assert.Equal(before.Bodies, after.Bodies);
        Assert.Equal(before.Count, after.Count);
        return result.Error!;
    }

    private static Task<KernelSolid> Solid(DocumentSession session, Guid body)
        => session.Read((document, _) => KernelProjection.Local(SectionView.Live(document), body).Solid!);

    // The exact volume of the kernel, which the triangles of the backend must also give.
    private static async Task<double> Volume(DocumentSession session, Guid body)
    {
        var exact = (await Solid(session, body)).Volume().ToDouble();
        var mesh = await session.Query<Tessellation>(new GetTessellationQuery { BodyId = body });
        Assert.Equal(exact, ManifoldTessellationTests.SignedVolume(mesh.Result!), Near);
        return exact;
    }

    // The pieces of the ribs of a row: the place of each top, with its name.
    private static async Task<List<(string Name, double Low, double High)>> Tops(DocumentSession session, Guid body, Guid row, Func<Vector3R, Rational> along)
        => [.. (await Solid(session, body)).Polygons.Where(piece => piece.Tag.Feature == row && piece.Tag.Element.EndsWith("/top", StringComparison.Ordinal))
            .GroupBy(piece => piece.Tag.Element)
            .Select(face => (face.Key, face.SelectMany(piece => piece.Vertices).Min(point => along(point).ToDouble()), face.SelectMany(piece => piece.Vertices).Max(point => along(point).ToDouble())))
            .OrderBy(face => face.Item2)];

    private static async Task<FeatureInfo> Listed(PlantedObjects objects, Guid feature)
        => (await objects.Asked<FeaturesInfo>(new GetFeaturesQuery())).Features.Single(row => row.FeatureId == feature);

    private static int[] Cut(CommandResult result)
        => result.Diagnostics.SingleOrDefault(item => item.Code == DiagnosticCodes.RepeatCut)?.Data!["cutCopies"] is List<int> copies ? [.. copies] : [];

    // REP-2 and REP-3: the row has the wish of the person, so a longer face takes more ribs and the two ends stay. Then a change goes on from there.
    [NativeManifoldFact]
    public async Task A_New_Size_And_A_New_Row_Keep_The_Two_Ends()
    {
        using var objects = new PlantedObjects();
        var box = await Plate(objects);
        var row = await objects.Made(Row(box, box));
        Assert.Equal(Number(Answer("REP-3")[0]!["addedVolume"]), await Volume(objects.Session, row) - (106.4 * 37.32 * 5), Near);

        await Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 146.4, SizeY = 37.32, SizeZ = 5 });

        await Meets(row, 146.4, Answer("REP-2"));
        Assert.Equal(Number(Answer("REP-3")[1]!["addedVolume"]), await Volume(objects.Session, row) - (146.4 * 37.32 * 5), Near);
        await Applied(objects.Session, new UndoCommand());
        Assert.Equal(22, (await Tops(objects.Session, row, row, point => point.X)).Count);
        await Applied(objects.Session, new RedoCommand());

        // Five ribs on the longer face, then again the row of the case.
        var five = await Applied(objects.Session, Change(row) with { Mode = "count", Pitch = null, Count = 5 });
        Assert.Equal([row, 5L, 34.7, 33.5], new[] { "repeatId", "copies", "pitch", "space" }.Select(name => five.Outputs.Values[name]));
        Assert.Equal(-73.2 + 3.2 + 34.7, (await Tops(objects.Session, row, row, point => point.X))[1].Low, Near);
        var back = await Applied(objects.Session, Change(row));
        Assert.Equal((30L, Number(Answer("REP-2")["pitch"]), Number(Answer("REP-2")["space"])), ((long)back.Outputs.Values["copies"]!, (double)back.Outputs.Values["pitch"]!, (double)back.Outputs.Values["space"]!));
        await Meets(row, 146.4, Answer("REP-2"));

        async Task Meets(Guid body, double face, JsonNode answer)
        {
            var tops = await Tops(objects.Session, body, body, point => point.X);
            Assert.Equal((int)answer["copies"]!, tops.Count);
            Assert.Equal((Number(answer["first"]), Number(answer["lastEnd"])), (Math.Round(tops[0].Low + (face / 2), 6), Math.Round(tops[^1].High + (face / 2), 6)));
            Assert.Equal(Number(answer["pitch"]), tops[1].Low - tops[0].Low, Near);
        }
    }

    // REP-21: the second row stops at the ribs of the first one, and it follows each change of the first one.
    [NativeManifoldFact]
    public async Task A_Removed_Row_Gives_Its_Place_Back()
    {
        using var objects = new PlantedObjects();
        var answer = Answer("REP-21");
        var after = answer["afterRemoveFeature"]!;
        var box = await Plate(objects);
        var plate = await Volume(objects.Session, box);
        var first = await objects.Made(Row(box, box) with { Mode = "count", Pitch = null, Count = 5 });
        Assert.Equal(Number(answer["first"]!["addedVolume"]), await Volume(objects.Session, first) - plate, Near);
        var made = await Applied(objects.Session, Row(first, box) with { CommandId = Guid.NewGuid(), DirectionX = 0, DirectionY = 1 });
        var second = (Guid)made.Outputs.Values["bodyId"]!;
        Assert.Equal((7L, Number(answer["second"]!["pitch"])), ((long)made.Outputs.Values["copies"]!, (double)made.Outputs.Values["pitch"]!));
        Assert.Equal(Enumerable.Range(0, 7), Cut(made));
        await Crossed();

        // The second row only, then the two rows.
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = second });
        Assert.Equal(Number(after[0]!["addedVolume"]), await Volume(objects.Session, second) - plate, Near);
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = first });
        Assert.Equal(plate, await Volume(objects.Session, second));
        await Applied(objects.Session, new UndoCommand());
        await Applied(objects.Session, new UndoCommand());
        await Crossed();

        // The first row only: the second one runs again on the empty face.
        var alone = await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = first });
        Assert.Empty(Cut(alone));
        Assert.Equal((int)after[2]!["pieces"]!, (await Tops(objects.Session, second, second, point => point.X)).Count);
        Assert.Equal(Number(after[2]!["addedVolume"]), await Volume(objects.Session, second) - plate, Near);
        await Refused(objects, Change(first), DiagnosticCodes.RepeatNotFound);
        await Applied(objects.Session, new UndoCommand());
        await Crossed();

        // Three ribs in the first row: four pieces of the second one between the ends and the ribs become two, and each one is longer.
        var three = await Applied(objects.Session, Change(first) with { Mode = "count", Pitch = null, Count = 3 });
        Assert.Equal(Enumerable.Range(0, 7), Cut(three));
        Assert.Equal(7 * 2, (await Tops(objects.Session, second, second, point => point.X)).Count);
        var piece = ((106.4 - 6.4 - (3 * 1.2)) / 2) - 2.4;
        Assert.Equal((3 * 37.32 * 0.96) + (14 * piece * 0.96), await Volume(objects.Session, second) - plate, Near);

        async Task Crossed()
        {
            var pieces = await Tops(objects.Session, second, second, point => point.X);
            Assert.Equal((int)answer["second"]!["pieces"]!, pieces.Count);
            Assert.All(pieces, rib => Assert.Equal(Number(answer["second"]!["pieceLength"]), rib.High - rib.Low, Near));
            Assert.Equal(Number(answer["first"]!["addedVolume"]) + Number(answer["second"]!["addedVolume"]), await Volume(objects.Session, second) - plate, Near);
        }
    }

    // Item 11: after changes, removals and undos in a random order, the body is the body of a project that has only the last row from its first
    // command, and the volume is the one of a count by hand. The volume by hand reads no code of the row.
    [NativeManifoldFact]
    public async Task Random_Changes_Give_The_Body_Of_The_Last_Row()
    {
        var random = new Random(1219);
        var seen = new HashSet<string>();
        using var other = new PlantedObjects();
        for (var run = 0; run < 6; run++)
        {
            using var objects = new PlantedObjects();
            var box = await Plate(objects, 60, 30, 8);
            var row = await objects.Made(Row(box, box));
            var last = await objects.Made(new TranslateCommand { BodyId = row, Dx = 1, Dy = 2, Dz = 3 });
            var states = new Stack<SetRepeatCommand?>([Change(row)]);
            for (var edit = 0; edit < 5; edit++)
            {
                var step = states.Count > 1 && random.Next(4) == 0 ? "undo" : states.Peek() is not null && random.Next(5) == 0 ? "remove" : "change";
                if (step == "undo")
                {
                    await Applied(objects.Session, new UndoCommand());
                    states.Pop();
                }
                else if (step == "remove")
                {
                    await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = row });
                    states.Push(null);
                }
                else if (states.Peek() is not null)
                {
                    states.Push(Any(row));
                    var result = await Applied(objects.Session, states.Peek()!);
                    Assert.Equal((long)Count(states.Peek()!), result.Outputs.Values["copies"]);
                }

                seen.Add($"{step} {states.Peek()?.Mode ?? (states.Peek() is null ? "removed" : "absent")}");
            }

            var plain = await Plate(other, 60, 30, 8);
            var now = states.Peek();
            var fresh = now is null ? plain : await other.Made(Row(plain, plain) with
            {
                Section = now.Section, Width = now.Width, Height = now.Height, DirectionX = now.DirectionX, DirectionY = now.DirectionY, Mode = now.Mode, Pitch = now.Pitch,
                Count = now.Count, Margin = now.Margin, MarginLow = now.MarginLow, MarginHigh = now.MarginHigh, Clearance = now.Clearance,
            });
            var moved = await other.Made(new TranslateCommand { BodyId = fresh, Dx = 1, Dy = 2, Dz = 3 });
            Assert.Equal(await Form(other.Session, moved, plain, fresh), await Form(objects.Session, last, box, row));
            var across = now is { DirectionX: 0 } ? 60 : 30;
            Assert.Equal(14400 + (now is null ? 0 : Count(now) * now.Width * now.Height * (across - (now.MarginLow ?? 0) - (now.MarginHigh ?? 0))), await Volume(objects.Session, last), Near);
        }

        Assert.True(seen.Count >= 7, string.Join(", ", seen));

        // Each number is a multiple of 1/8, so it has no rounding.
        double Eighths(int low, int high) => random.Next(low, high) / 8.0;
        SetRepeatCommand Any(Guid row)
        {
            var mode = new[] { null, "spacing", "count", "fixed" }[random.Next(4)];
            var along = random.Next(2);
            return Change(row) with
            {
                Section = random.Next(2) == 0 ? null : "rectangle", Width = Eighths(4, 13), Height = Eighths(4, 13), DirectionX = along, DirectionY = 1 - along, Mode = mode,
                Pitch = mode == "count" ? null : Eighths(21, 40) + (1.0 / 64), Count = mode is "count" or "fixed" ? random.Next(2, 6) : null, Margin = Eighths(0, 20),
                MarginLow = random.Next(2) == 0 ? null : Eighths(0, 30), MarginHigh = random.Next(2) == 0 ? null : Eighths(0, 30), Clearance = random.Next(2) == 0 ? null : 2,
            };
        }

        // The spacing by hand: the nearest whole number of steps in the room between the first and the last rib.
        static int Count(SetRepeatCommand set)
            => set.Count is { } count ? (int)count : 1 + (int)Math.Round(((set.DirectionX == 0 ? 30 : 60) - (2 * set.Margin) - set.Width) / set.Pitch!.Value);

        static async Task<List<string>> Form(DocumentSession session, Guid body, Guid box, Guid row)
            => [.. (await Solid(session, body)).Polygons.Select(piece
                => $"{(piece.Tag.Feature == box ? "box" : piece.Tag.Feature == row ? "row" : "no")} {piece.Tag.Element} {string.Join(' ', piece.Vertices.Select(point => $"{point.X},{point.Y},{point.Z}"))}").Order(StringComparer.Ordinal)];
    }

    // Item 11: the laws of the first apply hold, and each refusal keeps the document.
    [NativeManifoldFact]
    public async Task A_Row_That_Cannot_Be_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var box = await Plate(objects, 40, 20, 2);
        var row = await objects.Made(Row(box, box));
        var set = Change(row);

        foreach (var (bad, text) in new (SetRepeatCommand, string)[]
        {
            (set with { Shape = "groove" }, "'groove' is not known"), (set with { Section = "round" }, "'round' is not known"), (set with { Mode = "many" }, "'many' is not known"),
            (set with { Width = 0 }, "width"), (set with { Height = double.NaN }, "height"), (set with { Margin = -1 }, "margins"), (set with { MarginLow = -1 }, "margins"),
            (set with { MarginHigh = double.PositiveInfinity }, "margins"), (set with { Clearance = -0.5 }, "clearance"), (set with { DirectionZ = double.NaN }, "direction"),
            (set with { Mode = "count" }, "takes no pitch"), (set with { Mode = "count", Pitch = null, Count = 0 }, "at least 1"), (set with { Count = 4 }, "takes no count"),
        })
            Assert.Contains(text, (await Refused(objects, bad, DiagnosticCodes.RepeatValueInvalid)).Message, StringComparison.Ordinal);
        await Refused(objects, set with { DirectionX = 0, DirectionZ = 1 }, DiagnosticCodes.RepeatValueInvalid);
        await Refused(objects, set with { Margin = 25 }, DiagnosticCodes.RepeatNoRoom);
        await Refused(objects, set with { Mode = "fixed", Pitch = 20, Count = 4 }, DiagnosticCodes.RepeatNoRoom);
        await Refused(objects, set with { Width = 0.01, Pitch = 0.02 }, DiagnosticCodes.RepeatTooMany);

        // An identifier with no row, a step of another kind, a new body, and a command sent again.
        await Refused(objects, set with { RepeatId = Guid.NewGuid() }, DiagnosticCodes.RepeatNotFound);
        await Refused(objects, set with { RepeatId = box }, DiagnosticCodes.RepeatNotFound);
        // The bus answers a command sent again from its cache of 1024 results, so the cache forgets it first.
        for (var i = 0; i < 1024; i++)
            await objects.Session.Apply(new RedoCommand());
        await Refused(objects, set, DiagnosticCodes.RepeatIdInUse, row);
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = row });
        await Refused(objects, set, DiagnosticCodes.RepeatNotFound);
        await Applied(objects.Session, new UndoCommand());
        await Applied(objects.Session, new UndoCommand());
        await Refused(objects, set, DiagnosticCodes.RepeatNotFound);
    }

    // Item 8 in a change: a higher rib that goes into another part of the body.
    [NativeManifoldFact]
    public async Task A_Rib_That_Goes_Into_Another_Part_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var roof = await objects.Joined(await objects.Block(0, 40, 0, 20, 0, 4), await objects.Block(-4, 0, 0, 20, 0, 12), await objects.Block(-4, 40, 0, 20, 10, 12));
        var floor = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = roof })).Faces.Single(face => face.Normal is { Z: > 0.9 } && Math.Abs(face.Point.Z - 4) < Near).Reference;
        var row = await objects.Made(Row(roof, floor.FeatureId, floor.Element) with { ItemId = floor.ItemId, Height = 5 });
        await Applied(objects.Session, Change(row) with { Height = 5.5 });
        await Refused(objects, Change(row) with { Height = 7 }, DiagnosticCodes.RepeatNotWhole);
    }

    // The proof of the row: a size with no room keeps the last solid and gives a fault, no check of it says "good", and a change repairs it.
    [NativeManifoldFact]
    public async Task A_Row_With_No_Room_After_A_New_Size_Is_Repaired_By_A_Change()
    {
        using var objects = new PlantedObjects();
        var box = await Plate(objects, 40, 20, 5);
        var row = await objects.Made(Row(box, box));
        var volume = await Volume(objects.Session, row);

        var small = await Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 7, SizeY = 20, SizeZ = 5 });

        Assert.Contains(small.Diagnostics, item => item.Code == DiagnosticCodes.FeatureSizeRebuildFailed);
        var listed = await Listed(objects, row);
        Assert.Equal("failed", listed.State);
        Assert.Contains("needs 1.2 mm, and the face has 0.6 mm", listed.Fault!.Message, StringComparison.Ordinal);
        Assert.Equal(volume, ManifoldTessellationTests.SignedVolume(await objects.Asked<Tessellation>(new GetTessellationQuery { BodyId = row })), Near);
        var check = await objects.Session.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { WallRequirementId = await objects.Limit(1.2), GapRequirementId = await objects.Limit(0.07) });
        Assert.Equal(DiagnosticCodes.GeomBodyFaulted, check.Error?.Code);

        // The same row has no room for a change also. A row with less margin has.
        await Refused(objects, Change(row), DiagnosticCodes.RepeatNoRoom);
        await Applied(objects.Session, Change(row) with { Margin = 1 });
        Assert.Equal("correct", (await Listed(objects, row)).State);
        Assert.Equal(700 + (2 * 1.2 * 0.8 * 20), await Volume(objects.Session, row), Near);
        await Applied(objects.Session, new UndoCommand());
        Assert.Equal("failed", (await Listed(objects, row)).State);
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = row });
        Assert.Equal(700, await Volume(objects.Session, row), Near);
    }

    // The new row has no body to stand on when the step before it has a fault, so nobody can calculate its laws.
    [NativeManifoldFact]
    public async Task A_Row_After_A_Broken_Step_Does_Not_Change()
    {
        using var objects = new PlantedObjects();
        var box = await Plate(objects, 40, 20, 5);
        var row = await objects.Made(Row(box, box));
        var under = await objects.Made(Row(row, box, "-z") with { Margin = 0 });
        await Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 7, SizeY = 20, SizeZ = 5 });

        var message = (await Refused(objects, Change(under) with { Margin = 0 }, DiagnosticCodes.GeomFacesFailed)).Message;

        Assert.StartsWith($"The owned kernel cannot build the body before the RepeatShape '{under}'", message, StringComparison.Ordinal);
        await Applied(objects.Session, Change(row) with { Margin = 1 });
        await Applied(objects.Session, Change(under) with { Margin = 0 });
        Assert.Equal("correct", (await Listed(objects, under)).State);
    }

    // A face of the row that is gone: the row on the top of a rib gets its fault when that rib leaves, and an undo repairs it.
    [NativeManifoldFact]
    public async Task A_Row_On_A_Lost_Face_Gets_A_Fault()
    {
        using var objects = new PlantedObjects();
        var box = await Plate(objects, 40, 20, 5);
        var wide = Row(box, box) with { Mode = "count", Pitch = null, Count = 3, Width = 6 };
        var low = await objects.Made(wide);
        var high = await objects.Made(Row(low, low, "r2/0/top") with { Margin = 0.5, Width = 0.5, Pitch = 1.5, Height = 0.5 });
        var volume = await Volume(objects.Session, high);
        Assert.Equal(4000 + (3 * 6 * 0.8 * 20) + (4 * 0.5 * 0.5 * 20), volume, Near);

        var two = await Applied(objects.Session, Change(low) with { Mode = "count", Pitch = null, Count = 2, Width = 6 });

        Assert.Contains(two.Diagnostics, item => item.Code == DiagnosticCodes.FeatureRebuildFailed);
        var listed = await Listed(objects, high);
        Assert.Equal(("failed", DiagnosticCodes.FeatureRebuildFailed), (listed.State, listed.Fault!.Code));
        Assert.Contains("r2/0/top", listed.Fault.Message, StringComparison.Ordinal);
        Assert.Equal(DiagnosticCodes.RepeatFaceNotFound, (await objects.Session.Apply(Change(high) with { CommandId = Guid.NewGuid() })).Error?.Code);
        await Applied(objects.Session, new UndoCommand());
        Assert.Equal(("correct", volume), ((await Listed(objects, high)).State, await Volume(objects.Session, high)));

        // The rib of the second row that keeps its face follows the new height.
        await Applied(objects.Session, Change(low) with { Mode = "count", Pitch = null, Count = 4, Width = 6, Height = 2 });
        Assert.Equal(4000 + (4 * 6 * 2 * 20) + (4 * 0.5 * 0.5 * 20), await Volume(objects.Session, high), Near);
    }

    // Item 11: a joint, a screw, a fit or a requirement that names a face which the new row takes out stops the change. A face that stays does not.
    [NativeManifoldFact]
    public async Task A_Rib_Whose_Face_Has_A_Reader_Does_Not_Leave()
    {
        using var objects = new PlantedObjects();
        var box = await Plate(objects, 40, 20, 5);
        var row = await objects.Made(Row(box, box) with { Mode = "count", Pitch = null, Count = 5 });
        SetRepeatCommand Copies(long count) => Change(row) with { Mode = "count", Pitch = null, Count = count };
        var joint = await objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = row, ParentFeatureId = row, ParentElement = "r3/0/top", ChildBodyId = await objects.Moved(await Plate(objects, 10, 10, 10), 0, 0, 200), AsPlaced = true,
        }, "jointId");
        var message = (await Refused(objects, Copies(3), DiagnosticCodes.FeatureNotRemovable)).Message;
        Assert.StartsWith($"The joint '{joint}' names a face that the new row of the RepeatShape '{row}' takes out", message, StringComparison.Ordinal);
        await Applied(objects.Session, Copies(4));

        // The row has a fault, so each face of the row and of the body can be the face of the reader.
        await Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 7, SizeY = 20, SizeZ = 5 });
        Assert.StartsWith($"The joint '{joint}'", (await Refused(objects, Change(row) with { Mode = "count", Pitch = null, Count = 1, Margin = 1 }, DiagnosticCodes.FeatureNotRemovable)).Message, StringComparison.Ordinal);
    }

    // R-0115 (P0.512): the row runs again after an edit of an earlier step, and it can lose a rib. The one check of Regeneration names what reads the rib.
    [NativeManifoldFact]
    public async Task An_Earlier_Step_Does_Not_Take_Out_A_Face_Of_A_Later_Step()
    {
        using var objects = new PlantedObjects();
        var block = await objects.Profile(40, (0, 0), (20, 0), (20, 10), (0, 10));
        var side = (await Solid(objects.Session, block)).Polygons.First(polygon => polygon.Plane.Normal.ToDoubles().X > 0).Tag!;
        var row = await objects.Made(Row(block, side.Feature, side.Element) with { ItemId = side.Item, DirectionX = 0, DirectionZ = 1, Pitch = 10, Margin = 1 });
        var second = await objects.Made(Row(row, block, "end") with { Mode = "count", Pitch = null, Count = 2 });
        var last = (await Solid(objects.Session, second)).Polygons.Where(polygon => polygon.Tag?.Feature == row && polygon.Tag.Element.EndsWith("/top", StringComparison.Ordinal))
            .MaxBy(polygon => polygon.Vertices[0].ToDoubles().Z)!.Tag!.Element;
        var joint = await objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = second, ParentFeatureId = row, ParentElement = last, ChildBodyId = await objects.Moved(await Plate(objects, 10, 10, 10), 0, 0, 200), AsPlaced = true,
        }, "jointId");

        var shorter = new SetExtrudeDistanceCommand { ExtrudeId = block, Distance = 22 };
        Assert.Equal($"The joint '{joint}' names a face that this change takes out. Change it or remove it first.", (await Refused(objects, shorter, DiagnosticCodes.FeatureNotRemovable)).Message);
        await Applied(objects.Session, shorter with { Distance = 41 });
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = second });
        await Applied(objects.Session, new UndoCommand());

        // A file of an earlier version can hold the change. Its open applies the entry.
        Assert.Equal(CommandStatus.Applied, (await objects.Session.ApplyEntry(shorter with { CommandId = Guid.NewGuid() })).Status);
    }

    // The same for the size of a box. A joint on a copy reads the rib of the source.
    [NativeManifoldFact]
    public async Task A_Smaller_Box_Does_Not_Take_Out_A_Face_That_A_Copy_Shows()
    {
        using var objects = new PlantedObjects();
        var box = await Plate(objects, 40, 20, 5);
        var row = await objects.Made(Row(box, box) with { Pitch = 10, Margin = 1 });
        var copy = await objects.Made(new AddInstanceCommand { SourceId = row, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 50 });
        var shorter = new SetBoxSizeCommand { BoxId = box, SizeX = 22, SizeY = 20, SizeZ = 5 };
        await Applied(objects.Session, shorter);
        await Applied(objects.Session, new UndoCommand());
        var joint = await objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = copy, ParentFeatureId = row, ParentElement = "r3/0/top", ChildBodyId = await objects.Moved(await Plate(objects, 10, 10, 10), 0, 0, 200), AsPlaced = true,
        }, "jointId");
        Assert.StartsWith($"The joint '{joint}'", (await Refused(objects, shorter, DiagnosticCodes.FeatureNotRemovable)).Message, StringComparison.Ordinal);
        await Applied(objects.Session, shorter with { SizeX = 41 });
        await Applied(objects.Session, new RemoveJointCommand { JointId = joint });
        await Applied(objects.Session, shorter);
    }

    // Item 11: a roof comes down on the ribs. The owned kernel can still join them, and the tops are then hidden. The row has a fault, so no hidden top is "gone already".
    [NativeManifoldFact]
    public async Task A_Reader_Of_A_Rib_Under_A_Roof_Still_Stops_The_Change()
    {
        using var objects = new PlantedObjects();
        var plate = await Plate(objects, 40, 20, 4);
        var roof = await Plate(objects, 44, 20, 2);
        var body = await objects.Joined(plate, await objects.Moved(await Plate(objects, 4, 20, 16), -22, 0, 6), await objects.Moved(roof, -2, 0, 11));
        var row = await objects.Made(Row(body, plate) with { Height = 5, Mode = "count", Pitch = null, Count = 5 });
        var joint = await objects.Made(new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = row, ParentFeatureId = row, ParentElement = "r4/0/top", ChildBodyId = await objects.Moved(await Plate(objects, 10, 10, 10), 0, 0, 200), AsPlaced = true,
        }, "jointId");
        var set = Change(row) with { Mode = "count", Pitch = null, Count = 3, Height = 1 };
        Assert.StartsWith($"The joint '{joint}'", (await Refused(objects, set, DiagnosticCodes.FeatureNotRemovable)).Message, StringComparison.Ordinal);

        await Applied(objects.Session, new SetBoxSizeCommand { BoxId = roof, SizeX = 44, SizeY = 20, SizeZ = 12 });
        Assert.StartsWith($"The joint '{joint}'", (await Refused(objects, set with { CommandId = Guid.NewGuid() }, DiagnosticCodes.FeatureNotRemovable)).Message, StringComparison.Ordinal);
    }

    // The face of the body: ribs that have no space between them cover it.
    [NativeManifoldFact]
    public async Task A_Covered_Face_With_A_Reader_Stops_The_Change()
    {
        foreach (var broken in new[] { false, true })
        {
            using var objects = new PlantedObjects();
            var box = await Plate(objects, 12, 30, 5);
            var row = await objects.Made(Row(box, box) with { Margin = 0 });
            var none = await objects.Made(new AddRequirementCommand { Text = "R", References = $"face:{row}:r90/0/top", Status = "to-verify" }, "requirementId");
            var cover = Change(row) with { Mode = "count", Pitch = null, Count = 1, Width = 12, Margin = 0 };
            await Applied(objects.Session, cover);
            await Applied(objects.Session, new UndoCommand());
            var requirement = await objects.Made(new AddRequirementCommand { Text = "R", References = $"face:{box}:+z", Status = "to-verify" }, "requirementId");
            if (broken)
            {
                await Applied(objects.Session, new RemoveRequirementCommand { RequirementId = none });
                await Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 1, SizeY = 30, SizeZ = 5 });
                Assert.Equal("failed", (await Listed(objects, row)).State);
                cover = cover with { Width = 1 };
            }

            Assert.StartsWith($"The requirement '{requirement}'", (await Refused(objects, cover, DiagnosticCodes.FeatureNotRemovable)).Message, StringComparison.Ordinal);
        }
    }

    // ADR-0805 item 2: a mass that a person typed before the change is not the mass of the new shape.
    [NativeManifoldFact]
    public async Task A_Typed_Mass_Is_Only_Supposed_After_A_Change()
    {
        using var objects = new PlantedObjects();
        var box = await Plate(objects, 40, 20, 5);
        var row = await objects.Made(Row(box, box));
        await Applied(objects.Session, new SetBodyMassCommand { BodyId = row, Mass = "200", MassLow = "200", MassHigh = "200", State = "measured", Source = "scale" });
        Assert.Equal("measured", (await objects.Asked<InertiaInfo>(new GetInertiaQuery { BodyId = row })).State);
        await Applied(objects.Session, Change(row) with { Height = 1 });
        Assert.Equal("supposed", (await objects.Asked<InertiaInfo>(new GetInertiaQuery { BodyId = row })).State);
    }

    // A copy follows the change, and an independent body keeps the row that it had.
    [NativeManifoldFact]
    public async Task A_Copy_Follows_The_Change_And_An_Independent_Body_Does_Not()
    {
        using var objects = new PlantedObjects();
        var box = await Plate(objects, 40, 20, 5);
        var row = await objects.Made(Row(box, box) with { Mode = "count", Pitch = null, Count = 5 });
        AddInstanceCommand Copy(double x) => new() { SourceId = row, Dx = x, Dy = 0, Dz = 0, Qw = 1, Qx = 0, Qy = 0, Qz = 0 };
        var copy = await objects.Made(Copy(200));
        var alone = await objects.Made(new MakeIndependentCommand { BodyId = await objects.Made(Copy(400)) });
        await Applied(objects.Session, new PlaceBodyCommand { BodyId = row, Qw = 1, Qx = 2, Qy = 0, Qz = 1, Dx = 5, Dy = 6, Dz = 7 });

        await Applied(objects.Session, Change(row) with { Mode = "count", Pitch = null, Count = 2 });

        Assert.Equal([4000 + (2 * 19.2), 4000 + (2 * 19.2), 4000 + (5 * 19.2)], new[] { row, copy, alone }.Select(body => Math.Round(Volume(objects.Session, body).Result, 6)));
    }

    // Item 12: the list of the steps gives each value that SetRepeat takes, in effect, and it leaves out a value that the row does not give.
    [NativeManifoldFact]
    public async Task The_List_Of_The_Steps_Gives_The_Row_In_Effect()
    {
        using var objects = new PlantedObjects();
        var box = await Plate(objects, 40, 20, 5);
        var row = await objects.Made(Row(box, box));
        var listed = await Listed(objects, row);
        Assert.Equal(new Dictionary<string, double> { ["width"] = 1.2, ["height"] = 0.8, ["directionX"] = 1, ["directionY"] = 0, ["directionZ"] = 0, ["pitch"] = 4.8, ["margin"] = 3.2 }, listed.Values);
        Assert.Equal(new Dictionary<string, string> { ["shape"] = "rib" }, listed.Choices);

        var full = Change(row) with { Section = "rectangle", Mode = "fixed", Pitch = 5, Count = 3, Margin = 2, MarginLow = 0.5, MarginHigh = 0.25, Clearance = 2, DirectionX = 0, DirectionY = -1, DirectionZ = 0 };
        await Applied(objects.Session, full);
        await Applied(objects.Session, new SetBoxSizeCommand { BoxId = box, SizeX = 44, SizeY = 20, SizeZ = 5 });
        listed = await Listed(objects, row);
        var given = new SetRepeatCommandHandler().Encode(full);
        Assert.Equal(given.Where(item => item.Value is double or long).ToDictionary(item => item.Key, item => Convert.ToDouble(item.Value, CultureInfo.InvariantCulture)), listed.Values);
        Assert.Equal(given.Where(item => item.Value is string).ToDictionary(item => item.Key, item => (string)item.Value!), listed.Choices);
        Assert.Null((await Listed(objects, box)).Choices);
        await Applied(objects.Session, new RemoveFeatureCommand { FeatureId = row });
        Assert.Equal(("removed", null, null), ((await Listed(objects, row)).State, (await Listed(objects, row)).Values, (await Listed(objects, row)).Choices));
    }

    // Save and open: the project has the rows after the changes, and an undo goes back in the opened project.
    [NativeManifoldFact]
    public async Task A_Saved_Project_Opens_With_The_Changes()
    {
        var path = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N") + DocumentFile.Extension);
        try
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, path);
            var (box, first, second) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
            await Applied(session, new CreateBoxCommand { CommandId = box, SizeX = 106.4, SizeY = 37.32, SizeZ = 5 });
            await Applied(session, Row(box, box) with { CommandId = first, Mode = "count", Pitch = null, Count = 3 });
            await Applied(session, Row(first, box) with { CommandId = second, DirectionX = 0, DirectionY = 1 });
            await Applied(session, Change(first) with { CommandId = Guid.NewGuid(), Mode = "count", Pitch = null, Count = 5 });
            await Applied(session, new RemoveFeatureCommand { CommandId = Guid.NewGuid(), FeatureId = first });
            var bodies = await session.Read((document, _) => document.Bodies.ToList());
            var plate = 106.4 * 37.32 * 5;
            Assert.Equal(plate + 715.008, await Volume(session, second), Near);
            session.Close();

            using var other = new ManifoldGeometryBackend();
            var opened = new DocumentSession(DesignHosting.CreateDefault(other));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(bodies, await opened.Read((document, _) => document.Bodies.ToList()));
            await Applied(opened, new UndoCommand());
            Assert.Equal(plate + 179.136 + 567.168, await Volume(opened, second), Near);
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }
}
