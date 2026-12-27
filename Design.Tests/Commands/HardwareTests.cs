using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;

namespace Design.Tests.Commands;

// ADR-0876 (row B11.4, TASK-1737): the hardware as data. ADR-0876 names this file in enforced-by. The scene is a plate of 40 x 40 x 10 about
// the origin with a hole of diameter 6 through it on the z axis.
public sealed class HardwareTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-hardware-" + Guid.NewGuid().ToString("N"));
    private readonly ManifoldGeometryBackend _backend = new();

    public HardwareTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        _backend.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private static async Task<Guid> Applied(DocumentSession session, Command command, string output = "hardwareId")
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

    private static string Library(string key) => RepositoryFiles.Read("Design.Values", "Library", "fastener", key + ".json");

    private static Task<Guid> Sheet(DocumentSession session, string text) => Applied(session, new AddDataSheetCommand { Sheet = text }, "sheetId");

    private static async Task<IReadOnlyList<HardwareEntry>> Hardware(DocumentSession session)
        => (await session.Query<HardwareInfo>(new GetHardwareQuery())).Result!.Hardware;

    private async Task<(DocumentSession Session, Guid Body, HardwareRecord Nut)> Scene(string? path = null)
    {
        var session = new DocumentSession(DesignHosting.CreateDefault(_backend));
        if (path is not null)
            DocumentFile.Create(session, path);
        var plate = await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 }, "bodyId");
        var body = await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 6 }, "bodyId");
        return (session, body, new HardwareRecord(Guid.Empty, "nut", await Sheet(session, Library("iso-4032")), "M5", null, body, new DatumReference(body, "wall", null), new DatumReference(plate, "+z", null)));
    }

    private static void At(HardwareEntry entry, DatumPoint origin, DatumAxis normal, DatumAxis? corner = null)
    {
        Assert.Null(entry.Fault);
        var frame = entry.Frame!;
        Assert.Equal((origin.X, origin.Y, origin.Z), (Near(frame.Origin.X), Near(frame.Origin.Y), Near(frame.Origin.Z)));
        Assert.Equal((normal.X, normal.Y, normal.Z), (Near(frame.Normal.X), Near(frame.Normal.Y), Near(frame.Normal.Z)));
        if (corner is not null)
            Assert.Equal((corner.X, corner.Y, corner.Z), (Near(frame.U.X), Near(frame.U.Y), Near(frame.U.Z)));
    }

    // Plus 0 makes the negative zero a zero.
    private static double Near(double value) => Math.Round(value, 6) + 0;

    // Items 1, 2 and 4: the place by hand, with the offset, the turned piece and the corner; it follows a move and a quarter turn of the body.
    // A file that is opened again gives the same answer, a newer sheet changes nothing, and the sheet of a piece stays.
    [NativeManifoldFact]
    public async Task A_Nut_Keeps_Its_Place_Its_Sheet_And_Its_Answer()
    {
        var path = Path.Combine(_folder, "nut" + DocumentFile.Extension);
        var (session, body, nut) = await Scene(path);
        var id = await Applied(session, new AddHardwareCommand { Hardware = nut });
        At(Assert.Single(await Hardware(session)), new(0, 0, 5), new(0, 0, -1));

        await Applied(session, new SetHardwareCommand { Hardware = nut with { Id = id, Offset = 2, Turn = new(0, 3, 1), Flip = true } });
        At(Assert.Single(await Hardware(session)), new(0, 0, 7), new(0, 0, 1), new(0, 1, 0));
        await Applied(session, new PlaceBodyCommand { BodyId = body, Qw = Math.Sqrt(0.5), Qx = 0, Qy = 0, Qz = Math.Sqrt(0.5), Dx = 10, Dy = 0, Dz = 0 }, "bodyId");
        At(Assert.Single(await Hardware(session)), new(10, 0, 7), new(0, 0, 1), new(-1, 0, 0));
        var screw = await Applied(session, new AddHardwareCommand { Hardware = nut with { Kind = "screw", SheetId = await Sheet(session, Library("iso-4762")), Length = 16 } });

        await Sheet(session, Library("iso-4032").Replace("\"version\": 1", "\"version\": 2", StringComparison.Ordinal).Replace("\"value\":\"8\"", "\"value\":\"9\"", StringComparison.Ordinal));
        var answer = JsonSerializer.Serialize(await Hardware(session));
        await Refused(session, "E-DATA-IN-USE", id.ToString(), new RemoveDataSheetCommand { SheetId = nut.SheetId });
        session.Close();
        using var second = new ManifoldGeometryBackend();
        var opened = new DocumentSession(DesignHosting.CreateDefault(second));
        await DocumentFile.Open(opened, path);
        Assert.Equal(answer, JsonSerializer.Serialize(await Hardware(opened)));

        await Applied(opened, new RemoveHardwareCommand { HardwareId = screw });
        Assert.Equal(id, Assert.Single(await Hardware(opened)).Id);
        await Applied(opened, new UndoCommand());
        Assert.Equal(answer, JsonSerializer.Serialize(await Hardware(opened)));
        opened.Close();
    }

    // Item 4: Rotate and Translate put the placement into the shape, and the corner stays on the same side of the body. One undo gives it back.
    [NativeManifoldFact]
    public async Task The_Corner_Follows_Each_Command_That_Moves_The_Body()
    {
        var (session, body, nut) = await Scene();
        var half = Math.Sqrt(0.5);
        await Applied(session, new AddHardwareCommand { Hardware = nut with { Turn = new(0, 3, 0) } });
        var turned = await Applied(session, new RotateCommand { BodyId = body, Qw = half, Qx = 0, Qy = 0, Qz = half }, "bodyId");
        At(Assert.Single(await Hardware(session)), new(0, 0, 5), new(0, 0, -1), new(-1, 0, 0));
        await Applied(session, new PlaceBodyCommand { BodyId = turned, Qw = half, Qx = 0, Qy = 0, Qz = half, Dx = 10, Dy = 0, Dz = 0 }, "bodyId");
        At(Assert.Single(await Hardware(session)), new(10, 0, 5), new(0, 0, -1), new(0, -1, 0));
        var moved = await Applied(session, new TranslateCommand { BodyId = turned, Dx = 1, Dy = 0, Dz = 0 }, "bodyId");
        At(Assert.Single(await Hardware(session)), new(11, 0, 5), new(0, 0, -1), new(0, -1, 0));
        await Applied(session, new RotateCommand { BodyId = moved, Qw = half, Qx = half, Qy = 0, Qz = 0 }, "bodyId");
        At(Assert.Single(await Hardware(session)), new(11, -5, 0), new(0, 1, 0), new(0, 0, -1));
        await Applied(session, new UndoCommand());
        At(Assert.Single(await Hardware(session)), new(11, 0, 5), new(0, 0, -1), new(0, -1, 0));
    }

    // The "done when": an old project with screws opens, and GetHardware counts each screw with the place that GetScrews gives.
    [NativeManifoldFact]
    public async Task An_Old_Project_With_Screws_Opens_And_Counts_Them()
    {
        var path = Path.Combine(_folder, "old" + DocumentFile.Extension);
        File.Copy(RepositoryFiles.Path("testdata", "projects", "undo-and-faults.3de"), path);
        var session = new DocumentSession(DesignHosting.CreateDefault(_backend));
        await DocumentFile.Open(session, path);
        var screws = (await session.Query<ScrewsInfo>(new GetScrewsQuery())).Result!.Screws;
        Assert.NotEmpty(screws);
        Assert.Equal(
            screws.Select(screw => (screw.Id, "screw", (Guid?)null, (string?)screw.Head, screw.Size, (double?)screw.Length, screw.Body, screw.Frame, screw.HoleDiameter)),
            (await Hardware(session)).Select(piece => (piece.Id, piece.Kind, piece.SheetId, piece.Head, piece.Size, piece.Length, piece.Body, piece.Frame, piece.HoleDiameter)));
        session.Close();
    }

    // Item 3: each wrong piece is refused, and the hardware does not change. Item 5: a bought body is not printed.
    [NativeManifoldFact]
    public async Task Each_Wrong_Piece_Is_Refused()
    {
        var (session, body, nut) = await Scene();
        var (screws, holes) = (await Sheet(session, Library("iso-4762")), await Sheet(session, Library("iso-273")));
        var id = await Applied(session, new AddHardwareCommand { Hardware = nut });
        var screw = nut with { Kind = "screw", SheetId = screws, Length = 16 };
        var before = JsonSerializer.Serialize(await Hardware(session));
        foreach (var (word, piece) in new (string, HardwareRecord)[]
        {
            ("not a kind", nut with { Kind = "nail" }),
            ("of the kind 'nut'", nut with { Kind = "pin" }),
            ("of the kind 'hole'", nut with { SheetId = holes }),
            ("no size 'M7'", nut with { Size = "M7" }),
            ("no size '16'", screw with { Size = "16" }),
            ("no length to give", nut with { Length = 5 }),
            ("needs a length", screw with { Length = null }),
            ("needs a length", screw with { Length = double.NaN }),
            ("not list the length 17", screw with { Length = 17 }),
            ("offset", nut with { Offset = double.PositiveInfinity }),
            ("not a live body", nut with { BodyId = nut.Seat.FeatureId }),
            ("direction of the corner", nut with { Turn = new(0, 0, 2) }),
            ("direction of the corner", nut with { Turn = new(1, double.NaN, 0) }),
        })
            await Refused(session, "E-HARDWARE-INVALID", word, new AddHardwareCommand { Hardware = piece });
        await Refused(session, "E-HARDWARE-INVALID", "", new AddHardwareCommand { Hardware = nut with { Hole = nut.Seat } });
        await Refused(session, "E-HARDWARE-INVALID", "changes nothing", new SetHardwareCommand { Hardware = nut with { Id = id } });
        await Refused(session, "E-HARDWARE-NOT-FOUND", "", new SetHardwareCommand { Hardware = nut with { Id = body } });
        await Refused(session, "E-HARDWARE-NOT-FOUND", "", new RemoveHardwareCommand { HardwareId = body });
        for (var i = 0; i < 1024; i++) // A piece takes the id of its command. The refused commands fill the cache of the results.
            await session.Apply(new RedoCommand());
        Assert.Equal("E-HARDWARE-ID-IN-USE", (await session.Apply(new AddHardwareCommand { CommandId = body, Hardware = nut })).Error?.Code);
        Assert.Equal(before, JsonSerializer.Serialize(await Hardware(session)));

        await Applied(session, new SetBodyRoleCommand { BodyId = body, Role = "bought" });
        Assert.Equal((BodyRecord.Bought, 1), await session.Read((document, _) => (document.Bodies.Single().RoleOrPrint, document.Bodies.Count)));
    }
}
