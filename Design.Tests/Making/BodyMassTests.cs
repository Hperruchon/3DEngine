using System.Buffers.Binary;
using System.Globalization;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Making;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Mechanics;

namespace Design.Tests.Making;

// ADR-0805 (row S3.1, TASK-1622): the typed mass of a body and the query GetInertia.
public sealed class BodyMassTests
{
    private const string Written = "Written for the test. Not a real product.";

    // A material with one density. "1200 1240 1300" is low, value and high, and "-" is an absent one.
    private static string Material(string density, string condition = "full", int version = 1)
    {
        var parts = density.Split(' ');
        string Side(string name, string text) => text == "-" ? "" : $"\"{name}\":\"{text}\",";
        return RepositoryFiles.Read("Design.Tests", "Data", "Cases", "sheets", "DAT-10.json")
            .Replace("\"version\": 1", $"\"version\": {version}", StringComparison.Ordinal)
            .Replace("\"value\":\"1240\",\"unit\":\"kg/m3\",\"condition\":\"full\",",
                Side("low", parts[0]) + Side("value", parts[1]) + Side("high", parts[2]) + "\"unit\":\"kg/m3\"," + (condition.Length == 0 ? "" : $"\"condition\":\"{condition}\","), StringComparison.Ordinal);
    }

    private static DocumentSession Session(IGeometryBackend? backend = null, AssetBytes? assets = null)
        => new(DesignHosting.CreateDefault(backend ?? new InProcessMeshBackend(), assets: assets));

    private static async Task<Guid> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(command is AddDataSheetCommand ? "sheetId" : "bodyId", out var id) ? id : Guid.Empty;
    }

    private static Task<Guid> Box(DocumentSession session, double x = 100, double y = 60, double z = 40)
        => Applied(session, new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z });

    private static SetBodyMassCommand Weighed(Guid body, string mass = "50") => new() { BodyId = body, Mass = mass, MassLow = mass, MassHigh = mass, State = "measured", Source = "Kitchen scale." };

    private static TranslateCommand Move(Guid body) => new() { BodyId = body, Dx = 1, Dy = 2, Dz = 3 };

    private static AddInstanceCommand Copy(Guid source, double dx) => new() { SourceId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = dx, Dy = 0, Dz = 0 };

    private static async Task<InertiaInfo> Inertia(DocumentSession session, Guid body)
    {
        var answer = await session.Query<InertiaInfo>(new GetInertiaQuery { BodyId = body });
        Assert.Null(answer.Error);
        return answer.Result!;
    }

    // The word, then the typical mass in g. A last "?" says that the body changed after its mass was typed, so the state is "supposed".
    private static async Task<string> Mass(DocumentSession session, Guid body)
    {
        var answer = await Inertia(session, body);
        var changed = answer.Reasons.Contains(InertiaWords.Changed);
        Assert.Equal(changed, answer.State == "supposed");
        return $"{answer.MassFrom} {answer.Mass?.ToString("R", CultureInfo.InvariantCulture) ?? "-"}{(changed ? " ?" : "")}";
    }

    private static async Task Refused(DocumentSession session, Command command, string code, string reason)
    {
        var result = await session.Apply(command);
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Contains(reason, result.Error!.Message, StringComparison.Ordinal);
    }

    private static Task<IReadOnlyList<MakingRecord>> Records(DocumentSession session)
        => session.Read((document, _) => (IReadOnlyList<MakingRecord>)[.. document.Records<MakingRecord>()]);

    // MOT-15 with the test material: 1240 kg/m3 and 100 x 60 x 40 mm are 297.6 g. The turn of 45 degrees and the move are the place of the body.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_Box_Of_MOT_15_Has_Its_Inertia_From_A_Material_Or_From_A_Typed_Mass(bool typed)
    {
        var session = Session();
        var body = await Box(session);
        if (typed)
            await Applied(session, Weighed(body, "297.6"));
        else
            await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = await Applied(session, new AddDataSheetCommand { Sheet = Material("1240 1240 1240") }), Filling = "full" });
        var box = await Inertia(session, body);
        await Applied(session, new PlaceBodyCommand { BodyId = body, Qw = 0.92387953251128674, Qx = 0, Qy = 0, Qz = 0.38268343236508977, Dx = 10, Dy = 20, Dz = 30 });
        var turned = await Inertia(session, body);

        MotionCase.Judge("MOT-15.json", new()
        {
            ["about the 100 mm axis"] = box.Inertia!.Xx * 1e6,
            ["about the 60 mm axis"] = box.Inertia.Yy * 1e6,
            ["about the 40 mm axis"] = box.Inertia.Zz * 1e6,
            ["turned 45 degrees: xx"] = turned.Inertia!.Xx * 1e6,
            ["turned 45 degrees: yy"] = turned.Inertia.Yy * 1e6,
            ["turned 45 degrees: zz"] = turned.Inertia.Zz * 1e6,
            ["turned 45 degrees: side term xy"] = turned.Inertia.Xy * 1e6,
        });
        Assert.All(new[] { box, turned }, answer =>
        {
            Assert.Equal(297.6, answer.Mass!.Value, 1e-9);
            Assert.InRange(297.6, answer.MassLow!.Value, answer.MassHigh!.Value);
            Assert.InRange(answer.MassHigh.Value - answer.MassLow.Value, 0, 1e-9);
            Assert.Equal(typed ? (InertiaWords.Typed, "measured", "Kitchen scale.") : (InertiaWords.Calculated, "sheet", Written), (answer.MassFrom, answer.State, answer.Source));
            Assert.Equal(typed ? [InertiaWords.FillingUnknown] : [], answer.Reasons);
            Assert.Null(answer.ShapeError);
        });

        // The box starts at the origin or is about it: the box query says where its centre is.
        var bounds = (Aabb)(await session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result!;
        Assert.Equal((bounds.MinX + bounds.MaxX) / 2, turned.Centre!.X, 1e-9);
        Assert.Equal((bounds.MinY + bounds.MaxY) / 2, turned.Centre.Y, 1e-9);
        Assert.Equal((bounds.MinZ + bounds.MaxZ) / 2, turned.Centre.Z, 1e-9);
        Assert.NotEqual(box.Centre, turned.Centre);
    }

    // Undo, redo, save and open. An open replays each command. The texts of the numbers come back as typed.
    [Fact]
    public async Task A_Typed_Mass_Survives_Undo_Redo_Save_And_Open()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{DocumentFile.Extension}");
        try
        {
            var session = Session();
            DocumentFile.Create(session, path);
            var body = await Box(session);
            Assert.Equal("not-verified -", await Mass(session, body));
            await Applied(session, Weighed(body, "50.0"));
            await Applied(session, new SetBodyMassCommand { BodyId = body, Mass = "60", State = "chosen", Source = "S" });
            Assert.Equal("typed 60", await Mass(session, body));
            await Applied(session, new UndoCommand());
            Assert.Equal("typed 50", await Mass(session, body));
            await Applied(session, new RedoCommand());
            Assert.Equal("typed 60", await Mass(session, body));
            await Applied(session, new SetBodyMassCommand { BodyId = body });
            Assert.Empty(await Records(session));
            await Applied(session, new UndoCommand());
            await Applied(session, new UndoCommand());
            var before = Assert.Single(await Records(session));
            Assert.Equal(("50.0", "g", "measured", "Kitchen scale."), (before.Mass!.Value, before.Mass.Unit, before.Mass.State, before.Mass.Source));
            session.Close();

            var opened = Session();
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal([before], await Records(opened));
            Assert.Equal("typed 50", await Mass(opened, body));
            await Applied(opened, new UndoCommand());
            Assert.Empty(await Records(opened));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Item 1. The unit is g, and the rules of a value are those of a data sheet.
    [Fact]
    public async Task A_Wrong_Mass_Is_Refused()
    {
        var session = Session();
        var body = await Box(session);
        await Refused(session, Weighed(Guid.NewGuid()), DiagnosticCodes.MakingBodyNotFound, "No live body");
        await Refused(session, new SetBodyMassCommand { BodyId = body }, DiagnosticCodes.MakingMassInvalid, "changes nothing");
        foreach (var (command, reason) in new[]
        {
            (Weighed(body, "0"), "above 0"), (Weighed(body, "-1"), "above 0"), (Weighed(body, "a"), "number"),
            (Weighed(body) with { MassLow = "51" }, "order"), (Weighed(body) with { MassHigh = "49" }, "order"),
            (Weighed(body) with { State = null }, "state"), (Weighed(body) with { State = "good" }, "state"),
            (Weighed(body) with { State = "unknown" }, "not known"), (new SetBodyMassCommand { BodyId = body, State = "unknown", Source = "S" }, "not known"),
            (Weighed(body) with { Source = null }, "source"), (Weighed(body) with { Source = " " }, "source"),
            (new SetBodyMassCommand { BodyId = body, State = "measured", Source = "S" }, "number"),
        })
            await Refused(session, command, DiagnosticCodes.MakingMassInvalid, reason);
        Assert.Empty(await Records(session));
        await Applied(session, Weighed(body));
        await Refused(session, Weighed(body), DiagnosticCodes.MakingMassInvalid, "changes nothing");
    }

    // Item 2: the mass is the one of a shape. A hole changes it, and a move does not. An Undo gives the shape and its mass again.
    [NativeManifoldFact]
    public async Task A_Mass_Stays_With_A_Move_And_Not_With_Another_Shape()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var box = await Box(session);
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Material("1240 1240 1240") });
        await Applied(session, new SetBodyMaterialCommand { BodyId = box, MaterialId = sheet, Filling = "full" });
        await Applied(session, Weighed(box));
        var moved = await Applied(session, Move(box));
        Assert.Equal("typed 50", await Mass(session, moved));
        await Applied(session, new PlaceBodyCommand { BodyId = moved, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 5, Dy = 0, Dz = 0 });
        Assert.Equal("typed 50", await Mass(session, moved));
        await Applied(session, new UndoCommand());

        var drilled = await Applied(session, new HoleCommand { BodyId = moved, FeatureId = box, Element = "+z", X = 4, Y = 4, Z = 23, Diameter = 3 });
        var answer = await Inertia(session, drilled);
        Assert.Equal((InertiaWords.Typed, 50.0, "supposed", "Kitchen scale."), (answer.MassFrom, answer.Mass, answer.State, answer.Source));
        Assert.Contains(InertiaWords.Changed, answer.Reasons);

        // The value of the person stays as typed in the record, and a move after the change does not make it right.
        var after = await Applied(session, Move(drilled));
        Assert.Equal("typed 50 ?", await Mass(session, after));
        var kept = (await session.Query<MakingInfo>(new GetMakingQuery())).Result!.Bodies.Single().Mass!;
        Assert.Equal(("50", "measured"), (kept.Value, kept.State));
        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        Assert.Equal("typed 50", await Mass(session, moved));
        await Applied(session, new RedoCommand());
        Assert.Equal("typed 50 ?", await Mass(session, drilled));
    }

    // Item 2: the same mass typed again is the mass of the new shape. With no typed mass, the material gives one.
    [NativeManifoldFact]
    public async Task A_Mass_Typed_Again_Is_The_Mass_Of_The_New_Shape()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var box = await Box(session);
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Material("1240 1240 1240") });
        await Applied(session, new SetBodyMaterialCommand { BodyId = box, MaterialId = sheet, Filling = "full" });
        await Applied(session, Weighed(box));
        var drilled = await Applied(session, new HoleCommand { BodyId = box, FeatureId = box, Element = "+z", X = 4, Y = 4, Z = 20, Diameter = 3 });
        Assert.Equal("typed 50 ?", await Mass(session, drilled));

        await Applied(session, Weighed(drilled));
        Assert.Equal("typed 50", await Mass(session, drilled));
        await Applied(session, new SetBodyMassCommand { BodyId = drilled });
        Assert.StartsWith("calculated 29", await Mass(session, drilled), StringComparison.Ordinal);
        await Applied(session, Weighed(drilled));
        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 101, SizeY = 60, SizeZ = 40 });
        Assert.Equal("typed 50 ?", await Mass(session, drilled));
        await Applied(session, new UndoCommand());
        Assert.Equal("typed 50", await Mass(session, drilled));
    }

    // Item 2: another material or another filling than the known one asks for the mass again. The first one does not.
    [Fact]
    public async Task A_Change_Of_A_Known_Material_Or_Filling_Asks_For_The_Mass_Again()
    {
        var session = Session();
        var body = await Box(session);
        var (one, two) = (await Applied(session, new AddDataSheetCommand { Sheet = Material("1240 1240 1240") }), await Applied(session, new AddDataSheetCommand { Sheet = Material("1300 1300 1300", version: 2) }));
        SetBodyMaterialCommand Of(Guid? sheet, string? filling) => new() { BodyId = body, MaterialId = sheet, Filling = filling };
        await Applied(session, Weighed(body));
        foreach (var command in new[] { Of(one, null), Of(one, "25"), Of(one, "25.0") })
        {
            await Applied(session, command);
            Assert.Equal("typed 50", await Mass(session, body));
        }

        foreach (var command in new[] { Of(two, "25"), Of(one, "30"), Of(null, "25"), Of(one, null), Of(null, null) })
        {
            await Applied(session, command);
            Assert.Equal("typed 50 ?", await Mass(session, body));
            await Applied(session, new UndoCommand());
            Assert.Equal("typed 50", await Mass(session, body));
        }

        // A weaker state than "supposed" stays.
        await Applied(session, Weighed(body) with { State = "unconfirmed" });
        await Applied(session, Of(two, "25"));
        Assert.Equal("unconfirmed", (await Inertia(session, body)).State);
        await Applied(session, new UndoCommand());

        // A removed mass leaves the material and the filling.
        await Applied(session, new SetBodyMassCommand { BodyId = body });
        Assert.Equal([new MakingRecord(body, one, "25.0")], await Records(session));
    }

    // Items 1 and 2: an instance uses the mass of its source until it has its own. A move of the source changes none of the two.
    [NativeManifoldFact]
    public async Task An_Instance_And_A_Free_Copy_Keep_The_Mass()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var source = await Box(session);
        var (one, two) = (await Applied(session, Copy(source, 200)), await Applied(session, Copy(source, 400)));
        await Applied(session, new SetBodyMaterialCommand { BodyId = source, Filling = "25" });
        await Applied(session, Weighed(source));
        await Applied(session, Weighed(two, "70"));
        Assert.Equal(("typed 50", "typed 50", "typed 70"), (await Mass(session, source), await Mass(session, one), await Mass(session, two)));
        Assert.Equal("25", (await Records(session)).Single(record => record.BodyId == two).Filling);
        Assert.Equal((await Inertia(session, source)).Centre!.X + 200, (await Inertia(session, one)).Centre!.X, 1e-9);

        var moved = await Applied(session, Move(source));
        Assert.Equal(("typed 50", "typed 50", "typed 70"), (await Mass(session, moved), await Mass(session, one), await Mass(session, two)));
        var free = await Applied(session, new MakeIndependentCommand { BodyId = one });
        Assert.Equal("typed 50", await Mass(session, free));
        await Applied(session, new HoleCommand { BodyId = moved, FeatureId = source, Element = "+z", X = 4, Y = 4, Z = 23, Diameter = 3 });
        Assert.Equal(("typed 50", "typed 70 ?"), (await Mass(session, free), await Mass(session, two)));
    }

    // Item 2: the two bodies of a union can share matter, so the sum of the two masses can be wrong.
    [NativeManifoldFact]
    public async Task A_Union_Has_No_Typed_Mass()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var (a, b) = (await Box(session), await Box(session, 20, 20, 90));
        foreach (var body in new[] { a, b })
        {
            await Applied(session, new SetBodyMaterialCommand { BodyId = body, Filling = "25" });
            await Applied(session, Weighed(body));
        }

        var joined = await Applied(session, new UnionCommand { FirstBodyId = a, SecondBodyId = b });
        var record = Assert.Single(await Records(session));
        Assert.Equal(("25", null, null), (record.Filling, record.Mass, record.MassGeometry));
        Assert.Contains(InertiaWords.NoMaterial, (await Inertia(session, joined)).Reasons);
        await Applied(session, new UndoCommand());
        Assert.Equal(("typed 50", "typed 50"), (await Mass(session, a), await Mass(session, b)));
    }

    // Item 4, with a box of 1000 mm3, so 1000 kg/m3 is 1 g. "?" is no number. The masses are low, typical and high.
    [Theory]
    [InlineData("1200 1240 1300", "full", "full", "calculated 1.2 1.24 1.3", "")]
    [InlineData("1200 1240 1300", "", "full", "calculated 1.2 1.24 1.3", "")]
    [InlineData("1200 1240 1300", "part", "full", "not-verified ? ? ?", InertiaWords.NoDensity)]
    [InlineData("- 1240 -", "full", "full", "calculated 0 1.24 ?", InertiaWords.NoLow + "|" + InertiaWords.NoHigh)]
    [InlineData("- 1240 1240", "full", "full", "calculated 0 1.24 1.24", InertiaWords.NoLow)]
    [InlineData("1200 1240 1300", "full", "25", "calculated 0.3 ? 1.3", InertiaWords.FillingPart)]
    [InlineData("1200 1240 1300", "full", "100", "calculated 1.2 ? 1.3", InertiaWords.FillingPart)]
    [InlineData("1200 1240 1300", "full", "0", "calculated 0 ? 1.3", InertiaWords.FillingPart)]
    [InlineData("- 1240 1300", "full", "25", "calculated 0 ? 1.3", InertiaWords.NoLow + "|" + InertiaWords.FillingPart)]
    [InlineData("1200 1240 -", "full", "25", "calculated 0.3 ? ?", InertiaWords.NoHigh + "|" + InertiaWords.FillingPart)]
    [InlineData("1200 1240 1300", "full", "-", "calculated 0 ? 1.3", InertiaWords.FillingUnknown)]
    [InlineData("-", "full", "full", "not-verified ? ? ?", InertiaWords.NoMaterial)]
    [InlineData("-", "full", "-", "not-verified ? ? ?", InertiaWords.NoMaterial + "|" + InertiaWords.FillingUnknown)]
    public async Task A_Filling_And_A_Density_Give_The_Two_Sides(string density, string condition, string filling, string expected, string reasons)
    {
        var session = Session();
        var body = await Box(session, 10, 10, 10);
        var sheet = density == "-" ? (Guid?)null : await Applied(session, new AddDataSheetCommand { Sheet = Material(density, condition) });
        if (sheet is not null || filling != "-")
            await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = filling == "-" ? null : filling });
        var answer = await Inertia(session, body);
        string Text(double? number) => number is { } known ? known.ToString("G12", CultureInfo.InvariantCulture) : "?";
        Assert.Equal(expected, $"{answer.MassFrom} {Text(answer.MassLow)} {Text(answer.Mass)} {Text(answer.MassHigh)}");
        Assert.Equal(reasons, string.Join('|', answer.Reasons));

        // A cube of 10 mm: each axis has the mass x (100 + 100) / 12.
        foreach (var (mass, matrix) in new[] { (answer.MassLow, answer.InertiaLow), (answer.Mass, answer.Inertia), (answer.MassHigh, answer.InertiaHigh) })
        {
            Assert.Equal(mass is null, matrix is null);
            if (matrix is not null)
                Assert.All(new[] { matrix.Xx, matrix.Yy, matrix.Zz }, axis => Assert.Equal(mass!.Value * 200 / 12 * 1e-9, axis, 1e-20));
        }
    }

    // The second way: exact decimal numbers and all the choices. The two sides of the answer hold each mass that the choices permit, and only a full
    // body with its two sides gives no reason.
    [Fact]
    public async Task The_Sides_Hold_Each_Mass_That_The_Data_Permits()
    {
        var random = new Random(1622);
        var session = Session();
        for (var round = 0; round < 40; round++)
        {
            int[] size = [random.Next(1, 90), random.Next(1, 90), random.Next(1, 90)];
            var low = random.Next(1, 90000) / 10m;
            var value = low + random.Next(0, 900) / 10m;
            var high = value + random.Next(0, 900) / 10m;
            var (hasLow, hasHigh) = (random.Next(3) > 0, random.Next(3) > 0);
            var percent = random.Next(0, 1001) / 10m;
            var kind = random.Next(3);
            string D(decimal number) => number.ToString(CultureInfo.InvariantCulture);
            var body = await Box(session, size[0], size[1], size[2]);
            var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Material($"{(hasLow ? D(low) : "-")} {D(value)} {(hasHigh ? D(high) : "-")}", version: round + 1) });
            await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = kind == 0 ? "full" : kind == 1 ? D(percent) : null });
            var answer = await Inertia(session, body);

            var grams = size[0] * size[1] * size[2] / 1000000m;
            var least = (hasLow ? low : 0) * grams * (kind == 0 ? 1 : kind == 1 ? percent / 100 : 0);
            Assert.True((decimal)answer.MassLow!.Value <= least + 1e-20m && Math.Abs(answer.MassLow.Value - (double)least) <= 1e-12 * (double)(high * grams), $"{round}: {answer} {least}");
            Assert.Equal(hasHigh, answer.MassHigh is not null);
            if (hasHigh)
                Assert.InRange(answer.MassHigh!.Value / (double)(high * grams), 1 - 1e-15, 1 + 1e-12);
            Assert.Equal(kind == 0, answer.Mass is not null);
            if (kind == 0)
                Assert.Equal((double)(value * grams), answer.Mass!.Value, 1e-12 * (double)(high * grams));
            Assert.Equal(kind == 0 && hasLow && hasHigh, answer.Reasons.Count == 0);
        }
    }

    // A round solid has the volume of its closed form, and its centre and inertia come from flat facets, so the answer says so. A mesh with a hole
    // has no inertia and no volume, and a typed mass stays its mass.
    [NativeManifoldFact]
    public async Task A_Round_Face_And_An_Open_Mesh_Say_What_Is_Not_Sure()
    {
        var assets = new AssetBytes();
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend, assets);
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Material("1000 1000 1000") });
        var round = await Applied(session, new CreateCylinderCommand { Radius = 5, Height = 10 });
        await Applied(session, new SetBodyMaterialCommand { BodyId = round, MaterialId = sheet, Filling = "full" });
        var cylinder = await Inertia(session, round);
        Assert.Equal([InertiaWords.Facets], cylinder.Reasons);
        Assert.Equal(Math.PI * 0.25, cylinder.Mass!.Value, 1e-9);

        var open = await Applied(session, new ImportStlCommand { Asset = assets.Add(OneTriangle()) });
        await Applied(session, new SetBodyMaterialCommand { BodyId = open, MaterialId = sheet, Filling = "full" });
        var none = await Inertia(session, open);
        Assert.Equal((InertiaWords.NotVerified, null, DiagnosticCodes.MeshUnsupported), (none.MassFrom, none.MassHigh, none.ShapeError?.Code));
        Assert.Equal([InertiaWords.NoShape], none.Reasons);
        await Applied(session, Weighed(open));
        none = await Inertia(session, open);
        Assert.Equal((InertiaWords.Typed, 50.0, null, null), (none.MassFrom, none.Mass, none.Inertia, none.Centre));
        Assert.Equal([InertiaWords.NoShape], none.Reasons);

        static byte[] OneTriangle()
        {
            var bytes = new byte[134];
            bytes[80] = 1;
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(108), 9);
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(124), 9);
            return bytes;
        }
    }

    // A step that cannot follow a new size keeps the last good shape and its key. The weighed part is not sure, and no number comes from the shape.
    [NativeManifoldFact]
    public async Task A_Body_With_A_Fault_Has_Only_A_Supposed_Mass()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = Session(backend);
        var box = await Box(session, 104, 64, 32);
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Material("1240 1240 1240") });
        var body = await Applied(session, new HollowBodyCommand { BodyId = box, Thickness = 2, OpenFaces = "+z", Keep = "outside" });
        await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = "full" });
        await Applied(session, Weighed(body));
        await Applied(session, new SetBoxSizeCommand { BoxId = box, SizeX = 104, SizeY = 64, SizeZ = 2 });
        Assert.Equal("typed 50 ?", await Mass(session, body));
        body = await Applied(session, Move(body));
        Assert.Equal("typed 50 ?", await Mass(session, body));

        await Applied(session, new SetBodyMassCommand { BodyId = body });
        var answer = await Inertia(session, body);
        Assert.Equal((InertiaWords.NotVerified, null, null), (answer.MassFrom, answer.MassHigh, answer.InertiaHigh));
        Assert.Contains(InertiaWords.NoShape, answer.Reasons);
        Assert.NotNull(answer.ShapeError);
    }

    // A supposed value with its two sides is not sure, typed or from a sheet.
    [Fact]
    public async Task A_Supposed_Value_Gives_A_Reason()
    {
        var session = Session();
        var body = await Box(session, 10, 10, 10);
        var text = Material("1200 1240 1300").Replace("\"condition\":\"full\",\"state\":\"sheet\"", "\"condition\":\"full\",\"state\":\"unconfirmed\"", StringComparison.Ordinal);
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = text });
        await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = "full" });
        var calculated = await Inertia(session, body);
        Assert.Equal(("unconfirmed", InertiaWords.OnlySupposed), (calculated.State, calculated.Reasons.Single()));
        await Applied(session, Weighed(body) with { State = "supposed" });
        Assert.Equal(InertiaWords.OnlySupposed, (await Inertia(session, body)).Reasons.Single());
        await Applied(session, Weighed(body) with { State = "chosen" });
        Assert.Empty((await Inertia(session, body)).Reasons);
    }

    // The material of an instance does not remove the weighed mass that it takes from its source.
    [Fact]
    public async Task The_Material_Of_An_Instance_Keeps_The_Mass_Of_Its_Source()
    {
        var session = Session();
        var body = await Box(session);
        var sheet = await Applied(session, new AddDataSheetCommand { Sheet = Material("1240 1240 1240") });
        SetBodyMaterialCommand Made(Guid id, string filling = "25") => new() { BodyId = id, MaterialId = sheet, Filling = filling };
        await Applied(session, Made(body));
        await Applied(session, Weighed(body));
        var copy = await Applied(session, Copy(body, 200));
        await Applied(session, Made(copy));
        Assert.Equal("typed 50", await Mass(session, copy));
        await Applied(session, new UndoCommand());
        await Applied(session, Made(copy, "50"));
        Assert.Equal("typed 50 ?", await Mass(session, copy));
        await Applied(session, new SetBodyMaterialCommand { BodyId = copy });
        Assert.Equal("typed 50", await Mass(session, body));
    }

    [Theory]
    [InlineData(1e90)]
    [InlineData(1e-110)]
    public async Task A_Number_That_Is_Not_Finite_Is_Absent(double side)
    {
        var session = Session();
        var body = await Box(session, side, side, side);
        await Applied(session, Weighed(body));
        var answer = await Inertia(session, body);
        Assert.Equal((50.0, null, null), (answer.Mass, answer.Inertia, answer.Centre));
        Assert.Contains(InertiaWords.NoShape, answer.Reasons);
    }

    // The density with the condition "full" is the one of the full material. One with no condition is used when no such density exists.
    [Fact]
    public async Task The_Density_Of_The_Full_Material_Comes_First()
    {
        var session = Session();
        var body = await Box(session, 10, 10, 10);
        static string Entry(string sheet) => sheet.Split('\n').Single(line => line.Contains("\"density\"", StringComparison.Ordinal));
        var (any, full) = (Material("1100 1100 1100", ""), Material("1240 1240 1240"));
        foreach (var (order, version) in new[] { (Entry(any) + Entry(full), 1), (Entry(full) + Entry(any), 2) })
        {
            var text = Material("1240 1240 1240", version: version).Replace(Entry(full), order, StringComparison.Ordinal);
            var sheet = await Applied(session, new AddDataSheetCommand { Sheet = text });
            await Applied(session, new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = "full" });
            Assert.Equal("calculated 1.24", await Mass(session, body));
        }
    }

    [Fact]
    public async Task A_Body_That_Is_Gone_Is_An_Error()
        => Assert.Equal(DiagnosticCodes.GeomBodyNotFound, (await Session().Query<InertiaInfo>(new GetInertiaQuery { BodyId = Guid.NewGuid() })).Error?.Code);
}
