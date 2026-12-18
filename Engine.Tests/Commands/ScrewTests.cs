using Engine.Contracts;
using Engine.Contracts.Fasteners;
using Engine.Contracts.Geometry;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// ADR-0255 (row P19, TASK-0571): a screw as data. ADR-0255 names this file in enforced-by. The scene is a plate of 40 x 40 x 10
// about the origin with a hole of diameter 6 through it on the z axis, from the face +z.
public sealed class ScrewTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-screw-" + Guid.NewGuid().ToString("N"));

    public ScrewTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private const int Places = 9;

    private static (DocumentSession Session, InMemoryEventSink Events) NewSession(IGeometryBackend backend)
    {
        var kit = EngineHosting.CreateDefault(backend);
        return (new DocumentSession(kit), kit.Events);
    }

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task<string> Refused(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.Equal(CommandStatus.Rejected, result.Status);
        return result.Error!.Code;
    }

    private static Guid Output(CommandResult result, string key = "bodyId")
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<(Guid Plate, Guid Body, DatumReference Hole)> Plate(DocumentSession session)
    {
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 }));
        var body = Output(await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 6 }));
        var faces = (await session.Query<ConnectorsInfo>(new GetConnectorsQuery { BodyId = body })).Result!.Faces;
        return (plate, body, Assert.Single(faces, face => face.Reference.Element == "wall").Reference);
    }

    private static AddScrewCommand Screw(Guid body, DatumReference hole, Guid plate, string seat = "+z") => new()
    {
        BodyId = body,
        HoleFeatureId = hole.FeatureId,
        HoleElement = hole.Element,
        HoleItemId = hole.ItemId,
        SeatFeatureId = plate,
        SeatElement = seat,
        Size = "M5",
        Length = 16,
        Head = ScrewRecord.SocketHead,
    };

    private static async Task<IReadOnlyList<ScrewEntry>> Screws(DocumentSession session)
        => (await session.Query<ScrewsInfo>(new GetScrewsQuery())).Result!.Screws;

    private static void At(DatumFrame? frame, double z)
    {
        Assert.NotNull(frame);
        Assert.Equal((0, 0, z), (Math.Round(frame.Origin.X, Places), Math.Round(frame.Origin.Y, Places), Math.Round(frame.Origin.Z, Places)));
        Assert.Equal((0, 0, -1), (Math.Round(frame.Normal.X, Places), Math.Round(frame.Normal.Y, Places), Math.Round(frame.Normal.Z, Places)));
    }

    // Items 1 to 5 (Q3 to Q5 A): a screw on the axis of the hole sits on the plane of the seat and points into the plate. GetScrews
    // gives the values of the table and the place, which follows a move of the body. Undo removes it, Redo gives it back, a file
    // that is opened again holds it, and no body is made.
    [NativeManifoldFact]
    public async Task A_Screw_Sits_On_The_Axis_Of_Its_Hole_And_Follows_The_Body()
    {
        var path = Path.Combine(_folder, "screw" + DocumentFile.Extension);
        using var backend = new ManifoldGeometryBackend();
        var (session, events) = NewSession(backend);
        DocumentFile.Create(session, path);
        var (plate, body, hole) = await Plate(session);
        var bodies = await session.Read((document, _) => document.Bodies.Count);

        var id = Output(await Applied(session, Screw(body, hole, plate)), "screwId");

        Assert.Equal(bodies, await session.Read((document, _) => document.Bodies.Count));
        var entry = Assert.Single(await Screws(session));
        Assert.Equal((id, "M5", 16.0, ScrewRecord.SocketHead, (Guid?)body), (entry.Id, entry.Size, entry.Length, entry.Head, entry.Body));
        Assert.Equal((5.0, 0.8, 8.5, 5.0), (entry.Diameter, entry.Pitch, entry.HeadDiameter, entry.HeadHeight));
        Assert.Equal(6, Math.Round(entry.HoleDiameter!.Value, 6));
        Assert.Null(entry.Fault);
        At(entry.Frame, 5);
        var created = (IReadOnlyDictionary<string, object?>)events.Snapshot().Single(record => record.Kind == "screw.created").Payload!;
        Assert.Equal((id, "M5", hole), ((Guid)created["screwId"]!, (string)created["size"]!, (DatumReference)created["hole"]!));

        var moved = Output(await Applied(session, new TranslateCommand { BodyId = body, Dx = 0, Dy = 0, Dz = 10 }));
        entry = Assert.Single(await Screws(session));
        Assert.Equal((Guid?)moved, entry.Body);
        At(entry.Frame, 15);

        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        Assert.Empty(await Screws(session));
        await Applied(session, new RedoCommand());
        At(Assert.Single(await Screws(session)).Frame, 5);

        session.Close();
        using var second = new ManifoldGeometryBackend();
        var (opened, _) = NewSession(second);
        await DocumentFile.Open(opened, path);
        At(Assert.Single(await Screws(opened)).Frame, 5);
        await Applied(opened, new RemoveScrewCommand { ScrewId = id });
        Assert.Empty(await Screws(opened));
        opened.Close();
    }

    // Items 2 to 4: each wrong screw is refused, and the Document does not change.
    [NativeManifoldFact]
    public async Task Each_Wrong_Screw_Is_Refused()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _) = NewSession(backend);
        var (plate, body, hole) = await Plate(session);
        var good = Screw(body, hole, plate);

        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { BodyId = Guid.NewGuid() }));
        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { Size = "M7" }));
        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { Head = "DIN 912" }));
        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { Size = "M2", Head = ScrewRecord.ButtonHead }));
        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { Length = 0 }));
        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { Length = 301 }));
        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { Length = double.NaN }));
        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { Head = ScrewRecord.Countersunk, Length = 3.1 }));
        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { SeatElement = "+x" }));
        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { HoleFeatureId = plate, HoleElement = "+z", HoleItemId = null }));
        Assert.Equal(DiagnosticCodes.ScrewInvalid, await Refused(session, good with { SeatFeatureId = hole.FeatureId, SeatElement = hole.Element, SeatItemId = hole.ItemId }));
        Assert.Equal(DiagnosticCodes.ScrewNotFound, await Refused(session, new RemoveScrewCommand { ScrewId = Guid.NewGuid() }));
        Assert.Empty(await Screws(session));

        // The face -z is a seat too: the screw then points up, and a countersunk head longer than its head is taken.
        var under = Output(await Applied(session, good with { SeatElement = "-z", Head = ScrewRecord.Countersunk, Length = 3.2 }), "screwId");
        var entry = Assert.Single(await Screws(session));
        Assert.Equal((under, 3.1), (entry.Id, entry.HeadHeight));
        Assert.Equal((0, 0, -5, 1), (Math.Round(entry.Frame!.Origin.X, Places), Math.Round(entry.Frame.Origin.Y, Places), Math.Round(entry.Frame.Origin.Z, Places), Math.Round(entry.Frame.Normal.Z, Places)));

        // A screw takes the identifier of its command, so the identifier of a command of the log is refused.
        for (var i = 0; i < 1024; i++)
            await session.Apply(new RedoCommand());
        var again = await session.Apply(good with { CommandId = plate });
        Assert.Equal(DiagnosticCodes.ScrewIdInUse, again.Error!.Code);
    }

    // Item 4: the seat must be at a right angle to the axis, with 1 - |cos| at most 1e-6. A plane turned by 1e-4 (1 - cos of about
    // 5e-9) is taken, and the screw sits where the axis meets it; a plane turned by 1e-2 (about 5e-5) is refused.
    [Fact]
    public void The_Seat_Is_At_A_Right_Angle_To_The_Axis()
    {
        var (p, d, q) = (new DatumPoint(1, 2, -3), new DatumAxis(0, 0, 1), new DatumPoint(1, 2, 7));
        static DatumAxis Turned(double s) => new(s, 0, Math.Sqrt(1 - (s * s)));
        var frame = Engine.Core.Fasteners.ScrewPlace.Meet(p, d, q, Turned(1e-4));
        Assert.NotNull(frame);
        Assert.Equal((1, 2, 7), (Math.Round(frame.Origin.X, Places), Math.Round(frame.Origin.Y, Places), Math.Round(frame.Origin.Z, Places)));
        Assert.Null(Engine.Core.Fasteners.ScrewPlace.Meet(p, d, q, Turned(1e-2)));
        Assert.Equal(1, Engine.Core.Fasteners.ScrewPlace.Meet(p, d, q, new DatumAxis(0, 0, -1))!.Normal.Z); // the shank goes against the outward normal
    }
}
