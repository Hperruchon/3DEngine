using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Making;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Preview;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;

namespace Design.Tests.Making;

// ADR-0604 items 5 and 6 (row B2.1, TASK-1205): the material and the filling of a body.
public sealed class MakingTests
{
    private static readonly string Material = RepositoryFiles.Read("Design.Tests", "Data", "Cases", "sheets", "DAT-10.json");

    // Another version of the same material, with another density.
    private static readonly string Newer = Material.Replace("\"version\": 1", "\"version\": 2", StringComparison.Ordinal).Replace("1240", "1300", StringComparison.Ordinal);

    private static DocumentSession Session(IGeometryBackend? backend = null) => new(DesignHosting.CreateDefault(backend ?? new InProcessMeshBackend()));

    private static async Task<Guid> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(command is AddDataSheetCommand ? "sheetId" : "bodyId", out var id) ? id : Guid.Empty;
    }

    private static Task<Guid> Box(DocumentSession session, double size = 10) => Applied(session, new CreateBoxCommand { SizeX = size, SizeY = size, SizeZ = size });

    private static async Task Refused(DocumentSession session, Command command, string code)
    {
        var result = await session.Apply(command);
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
    }

    private static async Task<MakingInfo> Making(DocumentSession session) => (await session.Query<MakingInfo>(new GetMakingQuery())).Result!;

    private static async Task<(Guid? Material, string? Filling)> Of(DocumentSession session, Guid body)
    {
        var line = (await Making(session)).Bodies.Single(item => item.BodyId == body);
        return (line.MaterialId, line.Filling);
    }

    private static Task<int> Records(DocumentSession session) => session.Read((document, _) => document.Records<MakingRecord>().Count);

    // DAT-111: a filling of 15 % and one of 25 % come back as typed. Undo, redo, save and open keep each step.
    [Fact]
    public async Task A_Material_And_A_Filling_Survive_Undo_Redo_Save_And_Open()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{DocumentFile.Extension}");
        try
        {
            var session = Session();
            DocumentFile.Create(session, path);
            var body = await Box(session);
            Assert.Equal([new BodyMaking(body, null, null, null, null, MakingMissing.NoMaterial)], (await Making(session)).Bodies);

            var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Material });
            string[] fillings = ["15", "25", "25.0", "0", "100", "full"];
            foreach (var filling in fillings)
            {
                await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = filling });
                Assert.Equal((sheet, filling), await Of(session, body));
            }

            await Applied(session, new SetBodyMaterialCommand { BodyId = body });
            Assert.Equal((null, null), await Of(session, body));
            await Applied(session, new UndoCommand());
            Assert.Equal((sheet, "full"), await Of(session, body));
            await Applied(session, new RedoCommand());
            Assert.Equal((null, null), await Of(session, body));

            // The value comes again after its removal.
            await Applied(session, new SetBodyMaterialCommand { BodyId = body, Filling = "15" });
            session.Close();

            var opened = Session();
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal((null, "15"), await Of(opened, body));
            for (var undo = 0; undo < 2; undo++)
                await Applied(opened, new UndoCommand());
            Assert.Equal((sheet, "full"), await Of(opened, body));
            for (var i = fillings.Length - 2; i >= 0; i--)
            {
                await Applied(opened, new UndoCommand());
                Assert.Equal((sheet, fillings[i]), await Of(opened, body));
            }

            await Applied(opened, new UndoCommand());
            Assert.Equal(0, await Records(opened));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // The project has its own copy. A newer sheet beside it changes no body, also after an open.
    [Fact]
    public async Task A_Newer_Sheet_Does_Not_Change_A_Body()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{DocumentFile.Extension}");
        try
        {
            var session = Session();
            DocumentFile.Create(session, path);
            var body = await Box(session);
            var old = await Applied(session, new AddDataSheetCommand { Sheet = Material });
            await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = old });
            session.Close();

            var opened = Session();
            Assert.Empty(await DocumentFile.Open(opened, path));
            var newer = await Applied(opened, new AddDataSheetCommand { Sheet = Newer });
            Assert.Equal((old, null), await Of(opened, body));
            var material = Assert.Single((await Making(opened)).Materials);
            Assert.Equal((old, 1, "1240"), (material.SheetId, material.Version, material.Values.Single(value => value.Key == "density").Value));

            // The person chooses the newer one.
            await Applied(opened, new SetBodyMaterialCommand { BodyId = body, MaterialId = newer });
            Assert.Equal("1300", Assert.Single((await Making(opened)).Materials).Values.Single(value => value.Key == "density").Value);
            await Refused(opened, new RemoveDataSheetCommand { SheetId = newer }, DiagnosticCodes.DataInUse);
            await Applied(opened, new RemoveDataSheetCommand { SheetId = old });
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task A_Wrong_Body_Material_Or_Filling_Is_Refused()
    {
        var session = Session();
        var body = await Box(session);
        await Refused(session, new SetBodyMaterialCommand { BodyId = Guid.NewGuid(), Filling = "15" }, DiagnosticCodes.MakingBodyNotFound);
        await Refused(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = body }, DiagnosticCodes.DataNotFound);
        foreach (var filling in new[] { "15 %", "Full", "-1", "100.1", "1,5", "about 20" })
            await Refused(session, new SetBodyMaterialCommand { BodyId = body, Filling = filling }, DiagnosticCodes.DataValueInvalid);
        await Refused(session, new SetBodyMaterialCommand { BodyId = body }, DiagnosticCodes.DataValueInvalid);
        await Applied(session, new SetBodyMaterialCommand { BodyId = body, Filling = "15" });
        await Refused(session, new SetBodyMaterialCommand { BodyId = body, Filling = "15" }, DiagnosticCodes.DataValueInvalid);
    }

    // A fork has the sheets and the making of its source, and its changes do not come back.
    [Fact]
    public async Task A_Fork_Keeps_The_Making_And_Gives_The_Change()
    {
        var session = Session();
        var body = await Box(session);
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Material });
        await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = "15" });
        var source = await session.Read((document, _) => ForkSource.Of(document));
        var fork = await DocumentFork.Run(
            source,
            [
                new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = "25" },
                new SetDataValueCommand { SheetId = sheet, Key = "density", Value = "1250", Unit = "kg/m3", State = "measured", Source = "Weighed." },
            ],
            () => new InProcessMeshBackend(), null, CancellationToken.None, 0, PreviewWork.Most, null);
        Assert.Null(fork.FailedIndex);
        Assert.Equal([(new MakingRecord(body, sheet, "15"), new MakingRecord(body, sheet, "25"))], fork.Records.Of<MakingRecord>().Changed);
        Assert.Equal("1250", Assert.Single(Assert.Single(fork.Records.Of<DataSheetRecord>().Changed).After.Changes).Value);
        Assert.Equal((sheet, "15"), await Of(session, body));
    }

    // Item 6: a hole, a cut, a size and a move keep the record. The body that a cut takes away loses its record, so its sheet is free.
    [NativeManifoldFact]
    public async Task A_Cut_And_A_Move_Keep_The_Making_Of_The_First_Body()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var (first, tool) = (await Box(session), await Box(session, 4));
        var (sheet, other) = (await Applied(session, new AddDataSheetCommand { Sheet = Material }), await Applied(session, new AddDataSheetCommand { Sheet = Newer }));
        await Applied(session, new SetBodyMaterialCommand { BodyId = first, MaterialId = sheet, Filling = "15" });
        await Applied(session, new SetBodyMaterialCommand { BodyId = tool, MaterialId = other });
        var cut = await Applied(session, new SubtractCommand { MinuendBodyId = first, SubtrahendBodyId = tool });
        Assert.Equal((sheet, "15"), await Of(session, cut));
        Assert.Equal(1, await Records(session));
        await Applied(session, new RemoveDataSheetCommand { SheetId = other });

        await Applied(session, new SetBoxSizeCommand { BoxId = first, SizeX = 12, SizeY = 10, SizeZ = 10 });
        var drilled = await Applied(session, new HoleCommand { BodyId = cut, FeatureId = first, Element = "+z", X = 4, Y = 4, Z = 5, Diameter = 1 });
        var moved = await Applied(session, new TranslateCommand { BodyId = drilled, Dx = 1, Dy = 0, Dz = 0 });
        Assert.Equal((sheet, "15"), await Of(session, moved));

        // The key is the origin, so the command on the new body changes the same record.
        await Applied(session, new SetBodyMaterialCommand { BodyId = moved, MaterialId = sheet, Filling = "25" });
        Assert.Equal(1, await Records(session));
        await Applied(session, new RemoveBodyCommand { BodyId = moved });
        Assert.Equal(0, await Records(session));
        await Applied(session, new UndoCommand());
        Assert.Equal((sheet, "25"), await Of(session, moved));
    }

    // Item 6: the result of a union or of a common part has a field only when the two bodies have the same value. M is the sheet, and "-" is none.
    [NativeManifoldTheory]
    [InlineData("M 25", "M 25.0", "M 25")]
    [InlineData("M 25", "M 15", "M -")]
    [InlineData("M 25", "- 25", "- 25")]
    [InlineData("M 25", "- -", "- -")]
    [InlineData("- -", "M 25", "- -")]
    [InlineData("M full", "M 100", "M -")]
    public async Task A_Union_Keeps_Only_What_The_Two_Bodies_Share(string first, string second, string result)
    {
        foreach (var intersect in new[] { false, true })
        {
            using var backend = new ManifoldGeometryBackend();
            var session = Session(backend);
            var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Material });
            var (a, b) = (await Box(session), await Box(session, 12));
            foreach (var (body, text) in new[] { (a, first), (b, second) })
            {
                var parts = text.Split(' ');
                if (text != "- -")
                    await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = parts[0] == "M" ? sheet : null, Filling = parts[1] == "-" ? null : parts[1] });
            }

            var before = (await Making(session)).Bodies;
            var joined = await Applied(session, intersect
                ? new IntersectCommand { FirstBodyId = a, SecondBodyId = b }
                : new UnionCommand { FirstBodyId = a, SecondBodyId = b });
            var (material, filling) = await Of(session, joined);
            Assert.Equal(result, $"{(material == sheet ? "M" : "-")} {filling ?? "-"}");
            Assert.Equal(result == "- -" ? 0 : 1, await Records(session));
            await Applied(session, new UndoCommand());
            Assert.Equal(before, (await Making(session)).Bodies);
            await Applied(session, new RedoCommand());
            Assert.Equal((material, filling), await Of(session, joined));
        }
    }

    // Item 6: an instance uses the record of its source until it has its own. An independent copy takes what the instance used.
    [NativeManifoldFact]
    public async Task An_Instance_Uses_The_Making_Of_Its_Source_Until_It_Has_Its_Own()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var source = await Box(session);
        AddInstanceCommand Copy(double dx) => new() { SourceId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = dx, Dy = 0, Dz = 0 };
        var (one, two) = (await Applied(session, Copy(50)), await Applied(session, Copy(100)));
        await Applied(session, new SetBodyMaterialCommand { BodyId = source, Filling = "15" });
        Assert.Equal(new[] { source, one, two }.Select(body => new BodyMaking(body, null, "15", source, null, MakingMissing.NoMaterial)), (await Making(session)).Bodies);

        await Applied(session, new SetBodyMaterialCommand { BodyId = one, Filling = "full" });
        var moved = await Applied(session, new TranslateCommand { BodyId = source, Dx = 1, Dy = 0, Dz = 0 });
        await Applied(session, new SetBodyMaterialCommand { BodyId = moved, Filling = "25" });
        Assert.Equal(((null, "full"), (null, "25")), (await Of(session, one), await Of(session, two)));

        var free = await Applied(session, new MakeIndependentCommand { BodyId = two });
        var own = await Applied(session, new MakeIndependentCommand { BodyId = one });
        await Applied(session, new SetBodyMaterialCommand { BodyId = moved });
        Assert.Equal(((null, "full"), (null, "25"), (null, null)), (await Of(session, own), await Of(session, free), await Of(session, moved)));

        // A copy of an instance uses the record of the source, and an instance with no value of its own uses it again.
        await Applied(session, new SetBodyMaterialCommand { BodyId = moved, Filling = "40" });
        var third = await Applied(session, Copy(150) with { SourceId = moved });
        await Applied(session, new SetBodyMaterialCommand { BodyId = third, Filling = "full" });
        var fourth = await Applied(session, Copy(200) with { SourceId = third });
        Assert.Equal(((null, "full"), (null, "40")), (await Of(session, third), await Of(session, fourth)));
        await Applied(session, new SetBodyMaterialCommand { BodyId = third });
        Assert.Equal((null, "40"), await Of(session, third));
        await Refused(session, new SetBodyMaterialCommand { BodyId = third }, DiagnosticCodes.DataValueInvalid);

        // The copy of a source that is gone has no known making.
        var last = await Applied(session, new AddInstanceCommand { SourceId = free, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 9, Dy = 0, Dz = 0 });
        Assert.Equal((null, "25"), await Of(session, last));
        await Applied(session, new RemoveBodyCommand { BodyId = free });
        Assert.Equal((null, null), await Of(session, last));
    }

    // The first value gives the event of a change, because a body has one making at most.
    [Fact]
    public async Task The_First_Value_And_A_Change_Give_One_Kind_Of_Event()
    {
        var kit = DesignHosting.CreateDefault(new InProcessMeshBackend());
        var session = new DocumentSession(kit);
        var body = await Box(session);
        await Applied(session, new SetBodyMaterialCommand { BodyId = body, Filling = "15" });
        await Applied(session, new SetBodyMaterialCommand { BodyId = body, Filling = "25" });
        await Applied(session, new SetBodyMaterialCommand { BodyId = body });
        await Applied(session, new UndoCommand());
        await Applied(session, new RemoveBodyCommand { BodyId = body });
        Assert.Equal(["making.changed", "making.changed", "making.removed", "making.changed", "making.removed"],
            kit.Events.Snapshot().Where(record => record.Kind.StartsWith("making.", StringComparison.Ordinal)).Select(record => record.Kind));
    }
}
