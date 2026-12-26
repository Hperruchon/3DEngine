using System.Net;
using System.Text.Json;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Design.Tests.Export;

// ADR-0197 (phase P14, TASK-0494): the role of a body and the print export. ADR-0197 names this file in enforced-by.
public sealed class PrintExportTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("3de-print-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static (DocumentSession Session, InMemoryEventSink Events) NewSession(IGeometryBackend? backend = null)
    {
        var kit = DesignHosting.CreateDefault(backend ?? new InProcessMeshBackend());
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

    private static async Task<Guid> Box(DocumentSession session, string? name = null, double size = 10)
    {
        var result = await Applied(session, new CreateBoxCommand { SizeX = size, SizeY = size, SizeZ = size });
        var id = result.Outputs.TryGet<Guid>("bodyId", out var body) ? body : throw new InvalidOperationException();
        if (name is not null)
            await Applied(session, new RenameBodyCommand { BodyId = id, NewName = name });
        return id;
    }

    private static Task<BodyRecord> Record(DocumentSession session, Guid id)
        => session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == id));

    // Items 1 and 2: SetBodyRole sets the role of a live body; the role print is stored as null; a role that is not one of the
    // three and a body that is not live are refused; one Undo gives the role back; the events, GetBodies and GetBodyInfo give it.
    [Fact]
    public async Task SetBodyRole_Sets_The_Role_And_The_Surface_Gives_It()
    {
        var (session, events) = NewSession();
        var lamp = await Box(session, "Lamp");
        Assert.Null((await Record(session, lamp)).Role);

        var mark = events.Snapshot().Count;
        await Applied(session, new SetBodyRoleCommand { BodyId = lamp, Role = BodyRecord.Context });
        Assert.Equal(BodyRecord.Context, (await Record(session, lamp)).Role);
        var changed = (IReadOnlyDictionary<string, object?>)events.Snapshot().Skip(mark).Single(record => record.Kind == "body.changed").Payload!;
        Assert.Equal(BodyRecord.Context, changed["role"]);
        Assert.Equal(BodyRecord.Context, (await session.Query<BodyInfo>(new GetBodyInfoQuery { BodyId = lamp })).Result!.Role);
        Assert.Equal(BodyRecord.Context, Assert.Single((await session.Query<BodiesInfo>(new GetBodiesQuery())).Result!.Bodies).Role);

        await Applied(session, new SetBodyRoleCommand { BodyId = lamp, Role = BodyRecord.Print });
        Assert.Null((await Record(session, lamp)).Role);
        await Applied(session, new UndoCommand());
        Assert.Equal(BodyRecord.Context, (await Record(session, lamp)).Role);

        Assert.Equal(DiagnosticCodes.ValBodyRoleInvalid, await Refused(session, new SetBodyRoleCommand { BodyId = lamp, Role = "printed" }));
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, await Refused(session, new SetBodyRoleCommand { BodyId = Guid.NewGuid(), Role = BodyRecord.Excluded }));
        var created = (IReadOnlyDictionary<string, object?>)events.Snapshot().First(record => record.Kind == "body.created").Payload!;
        Assert.Equal(BodyRecord.Print, created["role"]);
    }

    // Item 2: the new body of a move and of a boolean keeps the role of its operand, as it keeps its name.
    [NativeManifoldFact]
    public async Task A_Move_And_A_Boolean_Keep_The_Role_Of_The_Operand()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _) = NewSession(backend);
        var table = await Box(session, "Table", 20);
        var tool = await Box(session, "Tool", 4);
        await Applied(session, new SetBodyRoleCommand { BodyId = table, Role = BodyRecord.Context });
        var moved = (await Applied(session, new TranslateCommand { BodyId = table, Dx = 1, Dy = 0, Dz = 0 })).Outputs.Values["bodyId"];
        Assert.Equal(BodyRecord.Context, (await Record(session, (Guid)moved!)).Role);
        var cut = (await Applied(session, new SubtractCommand { MinuendBodyId = (Guid)moved, SubtrahendBodyId = tool })).Outputs.Values["bodyId"];
        Assert.Equal(BodyRecord.Context, (await Record(session, (Guid)cut!)).Role);

        // Finding T208 of the third codebase review of 2026-11-28 (TASK-0498): and a Rotate, a Union and an Intersect, which take
        // the role of the first operand.
        var turned = (await Applied(session, new RotateCommand { BodyId = (Guid)cut, Qw = 0, Qx = 0, Qy = 0, Qz = 1 })).Outputs.Values["bodyId"];
        Assert.Equal(BodyRecord.Context, (await Record(session, (Guid)turned!)).Role);
        var block = await Box(session, "Block", 8);
        var joined = (await Applied(session, new UnionCommand { FirstBodyId = (Guid)turned, SecondBodyId = block })).Outputs.Values["bodyId"];
        Assert.Equal(BodyRecord.Context, (await Record(session, (Guid)joined!)).Role);
        var core = await Box(session, "Core", 6);
        await Applied(session, new SetBodyRoleCommand { BodyId = core, Role = BodyRecord.Excluded });
        var common = (await Applied(session, new IntersectCommand { FirstBodyId = core, SecondBodyId = (Guid)joined })).Outputs.Values["bodyId"];
        Assert.Equal(BodyRecord.Excluded, (await Record(session, (Guid)common!)).Role);
    }

    // Finding E256 of the third codebase review of 2026-11-28 (TASK-0498): a part whose vertices a float does not hold is refused
    // with E-EXPORT-RANGE, as the whole export refuses it, and the other parts keep their files (the answer Q4 A).
    [Fact]
    public void The_Check_Of_A_Mesh_Refuses_A_Vertex_That_A_Float_Does_Not_Hold()
        => Assert.Equal(DiagnosticCodes.ExportRange, StlExport.MeshFault(Guid.NewGuid(), new Tessellation([0, 0, 0, 1e39, 0, 0, 0, 1, 0], [0, 1, 2]))!.Code);

    // E256: and through the print export of a Document, with a native backend that gives the triangles.
    [NativeManifoldFact]
    public async Task A_Part_Beyond_The_Range_Of_A_Float_Is_Refused_And_The_Other_Parts_Are_Written()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _) = NewSession(backend);
        var near = await Box(session, "Near");
        var far = await Box(session, "Far");
        await Applied(session, new PlaceBodyCommand { BodyId = far, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 1e39, Dy = 0, Dz = 0 });

        var parts = await session.ReadGeometry(StlExport.Print);

        Assert.Equal([near, far], parts.Select(part => part.BodyId));
        Assert.Null(parts[0].Error);
        Assert.NotNull(parts[0].Content);
        Assert.Equal(DiagnosticCodes.ExportRange, parts[1].Error!.Code);
        Assert.Null(parts[1].Content);
        Assert.Equal(DiagnosticCodes.ExportRange, (await session.ReadGeometry((document, geometry) => StlExport.Part(document, geometry, far))).Error!.Code);
    }

    // Finding E260 of the third codebase review of 2026-11-28 (TASK-0498): a reserved name of Windows is not a file name, with no
    // regard to case and also with an extension; a name that is the identifier of another part is not unique.
    [Fact]
    public async Task A_Reserved_Name_And_The_Identifier_Of_Another_Part_Are_Not_The_Name_Of_A_File()
    {
        foreach (var name in new[] { "CON", "con", "Nul.part", "COM1", "lpt9", "AUX .x", "PRN" })
            Assert.Null(StlExport.FileName(name));
        foreach (var name in new[] { "Console", "COM10", "Null", "Arm 2.1" })
            Assert.Equal(name, StlExport.FileName(name));

        var (session, _) = NewSession();
        var plain = await Box(session);
        var copy = await Box(session, plain.ToString("D"));
        var parts = await session.ReadGeometry(StlExport.Print);
        Assert.Equal([$"{plain:D}.stl", $"{copy:D}.stl"], parts.Select(part => part.File));
    }

    // Item 4: the check of a mesh, on the floats of the file. A closed and oriented tetrahedron passes; a missing triangle, a
    // turned triangle, a triangle on one line and two vertices that one float holds each fail.
    [Fact]
    public void The_Check_Of_A_Mesh_Finds_An_Open_Mesh_And_A_Degenerate_Triangle()
    {
        double[] corners = [0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1];
        uint[] closed = [0, 2, 1, 0, 1, 3, 0, 3, 2, 1, 2, 3];
        var body = Guid.NewGuid();
        Assert.Null(StlExport.MeshFault(body, new Tessellation(corners, closed)));
        Assert.Equal(DiagnosticCodes.ExportMeshOpen, StlExport.MeshFault(body, new Tessellation(corners, closed[..9]))!.Code);
        Assert.Equal(DiagnosticCodes.ExportMeshOpen, StlExport.MeshFault(body, new Tessellation(corners, [0, 1, 2, 0, 1, 3, 0, 3, 2, 1, 2, 3]))!.Code);
        Assert.Equal(DiagnosticCodes.ExportMeshOpen, StlExport.MeshFault(body, new Tessellation([], []))!.Code);
        Assert.Equal(DiagnosticCodes.ExportMeshDegenerate, StlExport.MeshFault(body, new Tessellation([0, 0, 0, 1, 0, 0, 2, 0, 0], [0, 1, 2]))!.Code);
        Assert.Equal(DiagnosticCodes.ExportMeshDegenerate, StlExport.MeshFault(body, new Tessellation([1, 0, 0, 1 + 1e-12, 0, 0, 0, 1, 0], [0, 1, 2]))!.Code);
    }

    // Finding T208 of the third codebase review of 2026-11-28 (TASK-0606): item 4 checks that the mesh is closed and oriented, and
    // not that its triangles face out. A closed tetrahedron whose triangles all face in passes, and its signed volume is below
    // zero. The check keeps this choice: a body of the kernel gives triangles that face out, and the reader of the printer takes
    // the order of the vertices of the file. A change of the choice must change this test.
    [Fact]
    public void The_Check_Of_A_Mesh_Takes_A_Closed_Mesh_Whose_Triangles_Face_In()
    {
        double[] corners = [0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1];
        uint[] outward = [0, 2, 1, 0, 1, 3, 0, 3, 2, 1, 2, 3];
        uint[] inward = [.. Enumerable.Range(0, outward.Length / 3).SelectMany(t => new[] { outward[3 * t], outward[(3 * t) + 2], outward[(3 * t) + 1] })];

        static double Volume(double[] p, uint[] triangles)
        {
            var sum = 0.0;
            for (var t = 0; t < triangles.Length; t += 3)
            {
                var (a, b, c) = (3 * (int)triangles[t], 3 * (int)triangles[t + 1], 3 * (int)triangles[t + 2]);
                sum += (p[a] * ((p[b + 1] * p[c + 2]) - (p[b + 2] * p[c + 1])))
                    - (p[a + 1] * ((p[b] * p[c + 2]) - (p[b + 2] * p[c])))
                    + (p[a + 2] * ((p[b] * p[c + 1]) - (p[b + 1] * p[c])));
            }

            return sum / 6;
        }

        Assert.True(Volume(corners, outward) > 0);
        Assert.True(Volume(corners, inward) < 0);
        Assert.Null(StlExport.MeshFault(Guid.NewGuid(), new Tessellation(corners, outward)));
        Assert.Null(StlExport.MeshFault(Guid.NewGuid(), new Tessellation(corners, inward)));
    }

    // Items 3 and 5: the print export writes one file for each body with the role print, in the order of the log, named by the
    // body, or by its identifier for a body with no name, a name that is not a plain file name, or a name of two parts; a body with
    // another role has no file, and the export of one body that is not to print is refused.
    [NativeManifoldFact]
    public async Task The_Print_Export_Gives_One_Checked_File_For_Each_Part_To_Print()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _) = NewSession(backend);
        var crossbar = await Box(session, "Crossbar");
        var lamp = await Box(session, "Lamp");
        var plain = await Box(session);
        var slash = await Box(session, "Arm/2");
        var first = await Box(session, "Knob");
        var second = await Box(session, "knob");
        await Applied(session, new SetBodyRoleCommand { BodyId = lamp, Role = BodyRecord.Context });

        var parts = await session.ReadGeometry(StlExport.Print);

        Assert.Equal([crossbar, plain, slash, first, second], parts.Select(part => part.BodyId));
        Assert.Equal(["Crossbar.stl", $"{plain:D}.stl", $"{slash:D}.stl", $"{first:D}.stl", $"{second:D}.stl"], parts.Select(part => part.File));
        Assert.All(parts, part =>
        {
            Assert.Null(part.Error);
            Assert.Equal(12, part.Triangles);
            Assert.Equal(84 + (50 * 12), part.Content!.Length);
        });
        Assert.Equal(DiagnosticCodes.ExportNotPrint, (await session.ReadGeometry((document, geometry) => StlExport.Part(document, geometry, lamp))).Error!.Code);
    }

    // Item 3 (the answer Q3 A): GET /export/stl?bodyId= gives the file of one part to print, 422 for a body with another role,
    // 404 for a body that is not live and 400 for a text that is not an identifier; with no bodyId it gives each body, as before.
    [NativeManifoldFact]
    public async Task The_Route_Gives_One_Part_For_Each_Request()
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        var part = await Box(host.Session, "Part");
        var context = await Box(host.Session, "Context");
        await Applied(host.Session, new SetBodyRoleCommand { BodyId = context, Role = BodyRecord.Context });
        await using var app = await StartSurface(host);
        using var http = new HttpClient();
        var root = app.Urls.First() + "/export/stl";

        using var one = await http.GetAsync($"{root}?bodyId={part}");
        using var other = await http.GetAsync($"{root}?bodyId={context}");
        using var absent = await http.GetAsync($"{root}?bodyId={Guid.NewGuid()}");
        using var bad = await http.GetAsync($"{root}?bodyId=wibble");
        using var all = await http.GetAsync(root);

        Assert.Equal(HttpStatusCode.OK, one.StatusCode);
        Assert.Equal(84 + (50 * 12), (await one.Content.ReadAsByteArrayAsync()).Length);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, other.StatusCode);
        Assert.Equal(DiagnosticCodes.ExportNotPrint, Code(await other.Content.ReadAsStringAsync()));
        Assert.Equal(HttpStatusCode.NotFound, absent.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal(84 + (50 * 24), (await all.Content.ReadAsByteArrayAsync()).Length);
    }

    // Items 3 and 4 (the answer Q4 A): design export print writes the folder of the files, and gives each file and each refusal.
    [NativeManifoldFact]
    public async Task The_Command_Line_Writes_A_Folder_Of_Parts()
    {
        var document = Path.Combine(_folder, "lamp" + DocumentFile.Extension);
        Guid crossbar, cable;
        using (var backend = new ManifoldGeometryBackend())
        {
            var (session, _) = NewSession(backend);
            DocumentFile.Create(session, document);
            crossbar = await Box(session, "Crossbar");
            cable = await Box(session, "Cable");
            await Applied(session, new SetBodyRoleCommand { BodyId = cable, Role = BodyRecord.Excluded });
            session.Close();
        }

        var folder = Path.Combine(_folder, "parts");
        var stdout = new StringWriter();
        var exit = global::Design.Cli.Cli.Run(["export", "print", document, folder], stdout, new StringWriter());

        Assert.Equal(0, exit);
        var output = JsonDocument.Parse(stdout.ToString()).RootElement;
        var file = Assert.Single(output.GetProperty("files").EnumerateArray());
        Assert.Equal(crossbar, file.GetProperty("body").GetGuid());
        Assert.Equal("Crossbar.stl", file.GetProperty("file").GetString());
        Assert.Empty(output.GetProperty("refused").EnumerateArray());
        Assert.Equal(["Crossbar.stl"], Directory.GetFiles(folder).Select(Path.GetFileName));
        Assert.Equal(84 + (50 * 12), File.ReadAllBytes(Path.Combine(folder, "Crossbar.stl")).Length);
    }

    // ADR-0817 (row B7.6, TASK-1647): design export make writes the files of each part and the sheet, and GET /export/make gives the same files in one ZIP file.
    [NativeManifoldFact]
    public async Task The_Command_Line_And_The_Surface_Give_The_Files_To_Make()
    {
        var document = Path.Combine(_folder, "lamp" + DocumentFile.Extension);
        using var backend = new ManifoldGeometryBackend();
        Guid part;
        {
            var (session, _) = NewSession(backend);
            DocumentFile.Create(session, document);
            part = await Box(session, "Pied");
            session.Close();
        }

        var folder = Path.Combine(_folder, "make");
        var stdout = new StringWriter();
        Assert.Equal(0, global::Design.Cli.Cli.Run(["export", "make", document, folder, "--language", "en"], stdout, new StringWriter()));
        var output = JsonDocument.Parse(stdout.ToString()).RootElement;
        var files = output.GetProperty("files").EnumerateArray().Select(file => file.GetString()!).ToList();
        Assert.Equal(3, files.Count);
        Assert.Equal(files.Order(StringComparer.Ordinal), Directory.GetFiles(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal)!);
        Assert.False(Assert.Single(output.GetProperty("parts").EnumerateArray()).GetProperty("refused").GetBoolean());
        Assert.Contains("not verified", File.ReadAllText(Path.Combine(folder, files.Single(file => file.EndsWith(".txt", StringComparison.Ordinal)))), StringComparison.Ordinal);
        Assert.Equal(2, global::Design.Cli.Cli.Run(["export", "make", document, folder, "--language", "de"], new StringWriter(), new StringWriter()));
        Assert.Equal(2, global::Design.Cli.Cli.Run(["export", "stl", document, Path.Combine(_folder, "a.stl"), "--language", "en"], new StringWriter(), new StringWriter()));

        await using var app = await StartSurface(new DesignHost(new ManifoldGeometryBackend(), new DocumentFileOptions(document)));
        using var http = new HttpClient();
        var root = app.Urls.First() + "/export/make";
        using var zip = new System.IO.Compression.ZipArchive(await http.GetStreamAsync(root + "?language=en"));
        Assert.Equal(files.Order(StringComparer.Ordinal), zip.Entries.Select(entry => entry.Name));
        Assert.Equal(File.ReadAllBytes(Path.Combine(folder, files.Single(file => file.EndsWith(".stl", StringComparison.Ordinal)))), await http.GetByteArrayAsync($"{root}?bodyId={part}"));
        using var absent = await http.GetAsync($"{root}?bodyId={Guid.NewGuid()}");
        using var wrong = await http.GetAsync($"{root}?bodyId=wibble");
        using var other = await http.GetAsync($"{root}?language=de");
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.BadRequest, HttpStatusCode.BadRequest), (absent.StatusCode, wrong.StatusCode, other.StatusCode));
    }

    private static string? Code(string json) => JsonDocument.Parse(json).RootElement.GetProperty("error").GetProperty("code").GetString();

    private static async Task<WebApplication> StartSurface(DesignHost host)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.AddDesignSurface(_ => host);
        var app = builder.Build();
        app.MapDesignSurface();
        await app.StartAsync();
        return app;
    }
}
