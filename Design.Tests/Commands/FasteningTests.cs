using Design.Contracts;
using Design.Contracts.Fasteners;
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
using Design.Tests.Governance;
using Design.Tests.Persistence;

namespace Design.Tests.Commands;

// ADR-0881 (row B11.6, TASK-1743): a fixing is one thing. ADR-0881 names this file in enforced-by. The scene is a cup of 20 x 20 x 12 about
// the origin and a lid of 20 x 20 x 8 above it, each with its own joint to a third part; an M3 screw of plastic holds the lid.
public sealed class FasteningTests : IDisposable
{
    private const string Screw3 = "M3";
    private readonly ManifoldGeometryBackend _backend = new();

    public void Dispose() => _backend.Dispose();

    private sealed record Scene(DocumentSession Session, Guid Cup, Guid Lid, Guid LidNow, Guid Screws);

    private static async Task<Guid> Applied(DocumentSession session, Command command, string output = "bodyId")
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : default;
    }

    private static async Task Refused(DocumentSession session, string code, string word, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Rejected && result.Error!.Code == code && result.Error.Message.Contains(word, StringComparison.Ordinal), $"{word}: {result.Status} {result.Error?.Code} {result.Error?.Message}");
    }

    private static async Task<GroupOutcome> Group(DocumentSession session, params Command[] commands)
    {
        var group = Guid.NewGuid();
        return await session.ApplyGroup([.. commands.Select(one => one with { GroupId = group, CommandId = one.CommandId == Guid.Empty ? Guid.NewGuid() : one.CommandId })], null, default);
    }

    // The whole design as a text, without the number of the version, which an Undo also makes larger.
    private static async Task<string> Text(DocumentSession session)
    {
        var content = await OldProjectContent.Read(session);
        Assert.True(content.Remove("Version"));
        return OldProjectContent.Text(content);
    }

    private static string Library(string key) => RepositoryFiles.Read("Design.Values", "Library", "fastener", key + ".json");

    private async Task<Scene> Build(string? path = null)
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(_backend));
        if (path is not null)
            DocumentFile.Create(session, path);
        var third = await Applied(session, new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 5 });
        var cup = await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 12 });
        var lid = await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 8 });
        var lidNow = await Applied(session, new TranslateCommand { BodyId = lid, Dx = 0, Dy = 0, Dz = 10 });
        foreach (var child in new[] { cup, lidNow })
            await Applied(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = third, ParentFeatureId = third, ParentElement = "+x", ChildBodyId = child, AsPlaced = true }, "jointId");
        return new Scene(session, cup, lid, lidNow,
            await Applied(session, new AddDataSheetCommand { Sheet = Library("iso-4762") }, "sheetId"));
    }

    // The five commands that place the fixing: the counterbore, the hole of the screw, the hole that takes the thread, the screw, the fixing.
    private static (Command[] Commands, FasteningRecord Fastening) Place(Scene scene, double hold = 2.4, double head = 3.4, double bore = 6.5)
    {
        Guid boreId = Guid.NewGuid(), throughId = Guid.NewGuid(), holdId = Guid.NewGuid(), screwId = Guid.NewGuid();
        var fastening = new FasteningRecord(Guid.NewGuid(), FasteningRecord.Direct, scene.Lid, scene.Cup, [screwId], [boreId, throughId, holdId]);
        return (
        [
            new HoleCommand { CommandId = boreId, BodyId = scene.LidNow, FeatureId = scene.Lid, Element = "+z", X = 0, Y = 0, Z = 14, Diameter = bore, Depth = 3.5 },
            new HoleCommand { CommandId = throughId, BodyId = boreId, FeatureId = boreId, Element = "bottom", X = 0, Y = 0, Z = 10.5, Diameter = head },
            new HoleCommand { CommandId = holdId, BodyId = scene.Cup, FeatureId = scene.Cup, Element = "+z", X = 0, Y = 0, Z = 6, Diameter = hold, Depth = 10 },
            new AddHardwareCommand { CommandId = screwId, Hardware = new HardwareRecord(screwId, HardwareRecord.Screw, scene.Screws, Screw3, 10, throughId, new DatumReference(throughId, "wall", null), new DatumReference(boreId, "bottom", null)) },
            Add(fastening) with { CommandId = fastening.Id },
        ], fastening);
    }

    private static AddFasteningCommand Add(FasteningRecord one) => new()
    {
        Hold = one.Hold, HeadBodyId = one.HeadBodyId, HoldBodyId = one.HoldBodyId, HardwareIds = string.Join(",", one.HardwareIds), CutIds = string.Join(", ", one.CutIds),
    };

    private static async Task<FasteningRecord> Placed(Scene scene)
    {
        var (commands, fastening) = Place(scene);
        var outcome = await Group(scene.Session, commands);
        Assert.True(outcome.FailedIndex is null, outcome.Results.Select(one => one.Error?.Message).LastOrDefault(text => text is not null));
        return fastening;
    }

    private static async Task<string?> Fault(DocumentSession session)
        => Assert.Single((await session.Query<FasteningsInfo>(new GetFasteningsQuery())).Result!.Fastenings).Fault;

    // Case C34: one Undo and one Redo of the whole fixing give back the parts, the joints, the holes and the screw.
    [NativeManifoldFact]
    public async Task OneUndoTakesTheWholeFixingAndOneRedoGivesItBack()
    {
        var scene = await Build();
        var before = await Text(scene.Session);
        await Placed(scene);
        var after = await Text(scene.Session);
        Assert.Null(await Fault(scene.Session));
        var joints = await scene.Session.Read((document, _) => document.Records<JointRecord>().Select(one => GroupResults.Identity(document.Bodies.Single(body => body.Handle.Id == one.ChildBodyId))).ToList());
        Assert.Equal(new[] { scene.Cup, scene.Lid }.Order(), joints.Order());

        await Applied(scene.Session, new UndoCommand());
        Assert.Equal(before, await Text(scene.Session));
        await Applied(scene.Session, new RedoCommand());
        Assert.Equal(after, await Text(scene.Session));
    }

    // Items 3 and 4: the screw stays on the bottom of its counterbore, a larger screw needs its larger holes in the same group, and nothing else.
    [NativeManifoldFact]
    public async Task ALargerScrewComesWithItsHolesOrNotAtAll()
    {
        var scene = await Build();
        var fixing = await Placed(scene);
        async Task<HardwareEntry> Screw() => Assert.Single((await scene.Session.Query<HardwareInfo>(new GetHardwareQuery())).Result!.Hardware);
        Assert.Equal(10.5, (await Screw()).Frame!.Origin.Z, 6);

        await Refused(scene.Session, "E-FASTENING-INVALID", "hole of 3.4 mm", new SetFasteningCommand { FasteningId = fixing.Id, Size = "M4" });
        var before = await Text(scene.Session);
        Command[] larger =
        [
            new SetHoleCommand { HoleId = fixing.CutIds[0], Diameter = 8, Depth = 4.5 },
            new SetHoleCommand { HoleId = fixing.CutIds[1], Diameter = 4.5 },
            new SetHoleCommand { HoleId = fixing.CutIds[2], Diameter = 3.2, Depth = 10 },
            new SetFasteningCommand { FasteningId = fixing.Id, Size = "M4", Length = 12 },
        ];
        var short3 = await Group(scene.Session, larger[0], larger[1], larger[3]);
        Assert.Equal((2, "E-FASTENING-INVALID"), (short3.FailedIndex, short3.Results[^1].Error?.Code));
        Assert.Equal(before, await Text(scene.Session));

        var all = await Group(scene.Session, [.. larger.Select(one => one with { CommandId = Guid.NewGuid() })]);
        Assert.True(all.FailedIndex is null, string.Join(" ", all.Results.Select(one => one.Error?.Message)));
        var screw = await Screw();
        Assert.Equal(("M4", 12.0, 9.5), (screw.Size, screw.Length, Math.Round(screw.Frame!.Origin.Z, 6)));
        Assert.Null(await Fault(scene.Session));
        await Applied(scene.Session, new SetHoleCommand { HoleId = fixing.CutIds[2], Diameter = 4, Depth = 10 });
        Assert.Contains("hole of 4 mm", await Fault(scene.Session), StringComparison.Ordinal);
        await Applied(scene.Session, new UndoCommand());
        await Applied(scene.Session, new UndoCommand());
        Assert.Equal(before, await Text(scene.Session));
    }

    // Item 3: a fixing that does not hold is refused as a whole, with the number that is wrong.
    [NativeManifoldTheory]
    [InlineData(2.0, 3.4, 6.5, "hole of 2 mm")]
    [InlineData(2.6, 3.4, 6.5, "hole of 2.6 mm")]
    [InlineData(2.4, 3.0, 6.5, "hole of 3 mm")]
    [InlineData(2.4, 6.0, 6.5, "goes through its hole of 6 mm")]
    [InlineData(2.4, 3.4, 5.5, "hole of 5.5 mm around the screw")]
    public async Task AWrongHoleLeavesNothing(double hold, double head, double bore, string word)
    {
        var scene = await Build();
        var before = await Text(scene.Session);
        var outcome = await Group(scene.Session, Place(scene, hold, head, bore).Commands);
        Assert.Equal((4, "E-FASTENING-INVALID"), (outcome.FailedIndex, outcome.Results[^1].Error?.Code));
        Assert.Contains(word, outcome.Results[^1].Error!.Message, StringComparison.Ordinal);
        Assert.Equal(before, await Text(scene.Session));
    }

    // Item 3 with other sheets: a side of a width is on one line only, and the head and the nut are on the outer sides of the parts.
    [NativeManifoldTheory]
    [InlineData("iso-4762", Screw3, 8.0, "bottom", "iso-7089", "bottom", null)]
    [InlineData("thread-forming-tx", "size 3", 6.5, "bottom", null, null, null)]
    [InlineData("iso-4762", Screw3, 6.5, "bottom", "iso-4032", "-z", null)]
    [InlineData("iso-4762", Screw3, 6.5, "bottom", "iso-4032", "+z", "nut")]
    [InlineData("iso-4762", Screw3, 6.5, "-z", null, null, "wrong side")]
    [InlineData("iso-4762", Screw3, 6.5, "-z", null, null, "turned over", true)]
    [InlineData("iso-4762", Screw3, 6.5, "-z", null, null, "wrong side", false, 12.5)]
    [InlineData("iso-4762", Screw3, 6.5, "bottom", "iso-4032", "+z", "wrong side", false, 9.0)]
    [InlineData("iso-4762", Screw3, 6.5, "bottom", null, null, "closed on the side", false, 0.0, true)]
    [InlineData("iso-4762", Screw3, 5.68, "bottom", null, null, "hole of 5.68 mm around the screw")]
    [InlineData("iso-4017", Screw3, 6.5, "bottom", null, null, "gives no smallest width of the screw")]
    public async Task ThePiecesAreOnTheOuterSidesWithTheWidthsOfTheirSheets(string sheet, string size, double bore, string seat, string? second, string? secondSeat, string? word, bool flip = false, double offset = 0, bool closed = false)
    {
        var scene = await Build();
        var (commands, fixing) = Place(scene, bore: bore);
        var screws = sheet == "iso-4762" ? scene.Screws : await Applied(scene.Session, new AddDataSheetCommand { Sheet = Library(sheet) }, "sheetId");
        var screw = ((AddHardwareCommand)commands[3]).Hardware with { SheetId = screws, Size = size, Flip = flip, Offset = second is null ? offset : 0 };
        if (seat == "-z")
            screw = screw with { Seat = new DatumReference(scene.Lid, seat, null) };
        commands[3] = new AddHardwareCommand { CommandId = screw.Id, Hardware = screw };
        if (closed)
            commands[2] = ((HoleCommand)commands[2]) with { Element = "-z", Z = -6, Depth = 5 };
        if (second is not null)
        {
            var nut = second == "iso-4032";
            var piece = new HardwareRecord(Guid.NewGuid(), nut ? "nut" : "washer",
                await Applied(scene.Session, new AddDataSheetCommand { Sheet = Library(second) }, "sheetId"), Screw3, null, nut ? fixing.CutIds[2] : fixing.CutIds[1],
                new DatumReference(nut ? fixing.CutIds[2] : fixing.CutIds[1], "wall", null), nut ? new DatumReference(scene.Cup, secondSeat!, null) : screw.Seat, nut ? offset : 0);
            if (nut)
                commands[2] = ((HoleCommand)commands[2]) with { Diameter = 3.4, Depth = null };
            fixing = fixing with { Hold = nut ? FasteningRecord.Through : FasteningRecord.Direct, HardwareIds = [.. fixing.HardwareIds, piece.Id] };
            commands = [.. commands[..4], new AddHardwareCommand { CommandId = piece.Id, Hardware = piece }, Add(fixing) with { CommandId = fixing.Id }];
        }

        var outcome = await Group(scene.Session, commands);
        var message = outcome.Results[^1].Error?.Message;
        Assert.Equal((word is null ? null : commands.Length - 1, word is null), (outcome.FailedIndex, message is null));
        Assert.Contains(word ?? "", message ?? "", StringComparison.Ordinal);
    }

    // Item 6: a hole or a body that changes alone gives a warning that names the fixing.
    [NativeManifoldFact]
    public async Task AChangeOfAPartOfTheFixingAloneIsSaid()
    {
        var scene = await Build();
        var fixing = await Placed(scene);
        foreach (var command in new Command[] { new SetHoleCommand { HoleId = fixing.CutIds[0], Diameter = 5, Depth = 3.5 }, new RemoveBodyCommand { BodyId = fixing.CutIds[2] } })
        {
            var result = await scene.Session.Apply(command with { CommandId = Guid.NewGuid() });
            Assert.Null(result.Error);
            var warning = Assert.Single(result.Diagnostics, one => one.Code == "W-FASTENING-NOT-JUDGED");
            Assert.Contains(fixing.Id.ToString(), warning.Message, StringComparison.Ordinal);
            Assert.NotNull(await Fault(scene.Session));
        }
    }

    // Items 3 and 5: nothing takes a piece out of a fixing without a word, and one group removes all of it.
    [NativeManifoldFact]
    public async Task APieceDoesNotLeaveTheFixingAlone()
    {
        var scene = await Build();
        var fixing = await Placed(scene);
        var screw = await scene.Session.Read((document, _) => document.Records<HardwareRecord>().Single());
        var refusals = new (string Code, string Word, Command Command)[]
        {
            ("E-FASTENING-INVALID", "hole of 3.4 mm", new SetHardwareCommand { Hardware = screw with { Size = "M4", BodyId = fixing.CutIds[1] } }),
            ("E-FASTENING-INVALID", fixing.Id.ToString(), new RemoveHardwareCommand { HardwareId = screw.Id }),
            ("E-FEATURE-NOT-REMOVABLE", fixing.Id.ToString(), new RemoveFeatureCommand { FeatureId = fixing.CutIds[2] }),
            ("E-FEATURE-NOT-FOUND", "", new SetHoleCommand { HoleId = scene.Cup, Diameter = 3 }),
            ("E-FASTENING-INVALID", "already has", Add(fixing)),
            ("E-FASTENING-NOT-FOUND", "", new SetFasteningCommand { FasteningId = scene.Cup, Size = Screw3 }),
            ("E-FASTENING-NOT-FOUND", "", new RemoveFasteningCommand { FasteningId = scene.Cup }),
        };
        foreach (var (code, word, command) in refusals)
            await Refused(scene.Session, code, word, command);

        await Applied(scene.Session, new RemoveFasteningCommand { FasteningId = fixing.Id });
        foreach (var (word, wrong) in new[]
        {
            ("one screw, 1 nut", fixing with { Hold = FasteningRecord.Through }), ("not one of these", fixing with { Hold = "glue" }),
            ("are one body", fixing with { HoldBodyId = scene.Lid }), ("two times", fixing with { CutIds = [.. fixing.CutIds, fixing.CutIds[0]] }),
            ("needs one hole", fixing with { CutIds = [fixing.CutIds[2]] }), ("is not a Hole", fixing with { CutIds = [scene.Cup] }),
            ("no hardware", fixing with { HardwareIds = [scene.Cup] }), ("under the head", fixing with { HeadBodyId = scene.Cup, HoldBodyId = scene.Lid, CutIds = fixing.CutIds }),
        })
            await Refused(scene.Session, "E-FASTENING-INVALID", word, Add(wrong));
        await Applied(scene.Session, new UndoCommand());

        var removal = await Group(scene.Session, [new RemoveFasteningCommand { FasteningId = fixing.Id }, new RemoveHardwareCommand { HardwareId = screw.Id },
            .. fixing.CutIds.Reverse().Select(id => new RemoveFeatureCommand { FeatureId = id })]);
        Assert.Null(removal.FailedIndex);
        Assert.Equal((0, 0, 2), await scene.Session.Read((document, _) => (document.Records<FasteningRecord>().Count(), document.Records<HardwareRecord>().Count(), document.Records<JointRecord>().Count())));
        var features = (await scene.Session.Query<FeaturesInfo>(new GetFeaturesQuery())).Result!.Features;
        Assert.All(fixing.CutIds, id => Assert.Equal("removed", features.Single(one => one.FeatureId == id).State));
    }
}
