using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Engine.Api.Http;
using Engine.Contracts;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Engine.Tests.Http;

// ADR-0030 items 2, 4 and 5 (TASK-0092): the document folder, the routes of the
// document, and the check of a file before an open. Each test works in its own
// folder of scratch files, and removes it.
public sealed class DocumentEndpointTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("3de-document-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Documents => Path.Combine(_folder, "documents");

    // A name whose file name, with .3de, has 255 characters, and one character more (E81).
    private const string LongestName =
        "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
        + "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string LongName = LongestName + "b";

    private static async Task<WebApplication> StartSurface(EngineHost host, DocumentFolder folder)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(folder);
        builder.AddEngineSurface(_ => host);
        var app = builder.Build();
        app.MapEngineSurface();
        await app.StartAsync();
        return app;
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Post(HttpClient http, string route, object body)
    {
        using var response = await http.PostAsJsonAsync(route, body);
        return (response.StatusCode, JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone());
    }

    [Fact]
    public async Task A_Host_With_No_File_Gives_No_Name()
    {
        var host = new EngineHost(new InProcessMeshBackend());
        await using var app = await StartSurface(host, new DocumentFolder(Documents));
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        var state = JsonDocument.Parse(await http.GetStringAsync("/document")).RootElement;

        Assert.Equal(JsonValueKind.Null, state.GetProperty("name").ValueKind);
        Assert.Equal("mm", state.GetProperty("lengthUnit").GetString());
        Assert.Equal(0, state.GetProperty("version").GetInt64());
    }

    [Fact]
    public async Task A_Save_Moves_The_Unsaved_File_Into_The_Document_Folder()
    {
        // The document folder does not exist yet; the save makes it.
        var host = new EngineHost(new InProcessMeshBackend(), new DocumentFileOptions(null, Path.Combine(_folder, "unsaved")));
        await using var app = await StartSurface(host, new DocumentFolder(Documents));
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        await Post(http, "/commands", new { name = "NoOp", schemaVersion = 1, parameters = new { echo = "x" } });
        var unsaved = host.Session.FilePath!;
        Assert.Equal(JsonValueKind.Null, JsonDocument.Parse(await http.GetStringAsync("/document")).RootElement.GetProperty("name").ValueKind);

        var (status, body) = await Post(http, "/document/save", new { name = "plate" });
        var state = JsonDocument.Parse(await http.GetStringAsync("/document")).RootElement;

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("plate.3de", body.GetProperty("name").GetString());
        Assert.Equal(0, body.GetProperty("warnings").GetArrayLength());
        Assert.Equal("plate.3de", state.GetProperty("name").GetString());
        Assert.Equal(1, state.GetProperty("version").GetInt64());
        Assert.False(File.Exists(unsaved));
        Assert.Equal(Path.Combine(Path.GetFullPath(Documents), "plate.3de"), host.Session.FilePath);
        host.Session.Close();
        Assert.Equal(2, File.ReadAllLines(Path.Combine(Documents, "plate.3de")).Length);
    }

    // Finding E157 of the codebase review of 2026-11-06 (c) (TASK-0231): the host compared the folder of the journal with
    // the unsaved folder as given, so a folder with a final separator gave the document the name of its journal.
    [Fact]
    public async Task An_Unsaved_Folder_With_A_Final_Separator_Gives_No_Name()
    {
        var unsaved = Path.Combine(_folder, "unsaved") + Path.DirectorySeparatorChar;
        using var host = new EngineHost(new InProcessMeshBackend(), new DocumentFileOptions(null, unsaved));

        await host.Session.Apply(new Engine.Core.Commands.NoOpCommand { Echo = "x" });

        Assert.True(File.Exists(host.Session.FilePath!));
        Assert.Null(host.FileName);
    }

    // Finding E159 of the codebase review of 2026-11-06 (d) (TASK-0242): on Windows and macOS a journal of the unsaved
    // folder that a host opens by a path in another case is still a document with no name. Linux keeps the case.
    [Fact]
    public async Task A_Journal_Opened_By_A_Path_In_Another_Case_Has_No_Name_Where_The_Case_Does_Not_Count()
    {
        var unsaved = Path.Combine(_folder, "unsaved");
        string journal;
        using (var first = new EngineHost(new InProcessMeshBackend(), new DocumentFileOptions(null, unsaved)))
        {
            await first.Session.Apply(new NoOpCommand { Echo = "x" });
            journal = first.Session.FilePath!;
            first.Session.Close();
        }

        var other = Path.Combine(Path.GetDirectoryName(journal)!.ToUpperInvariant(), Path.GetFileName(journal));
        if (EngineHost.FolderCase == StringComparison.Ordinal)
            return;

        Assert.True(File.Exists(other));
        using var host = new EngineHost(new InProcessMeshBackend(), new DocumentFileOptions(other, unsaved));
        Assert.Null(host.FileName);
        host.Session.Close();
    }

    [Fact]
    public async Task A_Save_To_A_Name_That_Exists_Gives_A_Conflict()
    {
        Directory.CreateDirectory(Documents);
        File.WriteAllText(Path.Combine(Documents, "taken.3de"), "keep");
        var host = new EngineHost(new InProcessMeshBackend(), new DocumentFileOptions(null, Path.Combine(_folder, "unsaved")));
        await using var app = await StartSurface(host, new DocumentFolder(Documents));
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        var (status, body) = await Post(http, "/document/save", new { name = "taken.3de" });

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(DiagnosticCodes.IoSaveFailed, body.GetProperty("error").GetProperty("code").GetString());
        Assert.Equal("keep", File.ReadAllText(Path.Combine(Documents, "taken.3de")));
        host.Session.Close();
    }

    // ADR-0030 item 2: a name is a plain file name in the document folder. Each route refuses each kind of bad name, on one host.
    private static readonly string[] BadNames =
    [
        "../outside", "sub/plate", "sub\\plate", "C:plate", "..", "", "pla\nte",
        // E81 of the second codebase review of 2026-10-28: the rules of a file name of Windows, on
        // each operating system.
        "CON", "nul", "com1.3de", "LPT9.part",
        // E93 of the codebase review of 2026-10-29: more names that Windows keeps.
        "COM0", "lpt0.3de", "COM\u00B9", "LPT\u00B3.old", "CONIN$", "conout$.3de", "Aux .old",
        "a ", "a.", "a .3de", ".3de", "a*b", "a?b", "a<b", "a>b", "a|b", "a\"b", LongName,
    ];

    [Fact]
    public async Task Each_Name_That_Is_Not_A_Plain_File_Name_Is_Refused()
    {
        var host = new EngineHost(new InProcessMeshBackend(), new DocumentFileOptions(null, Path.Combine(_folder, "unsaved")));
        await using var app = await StartSurface(host, new DocumentFolder(Documents, (_, _) => Task.FromResult<ErrorDetail?>(null)));
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        var before = Directory.GetFileSystemEntries(_folder, "*", SearchOption.AllDirectories);

        foreach (var name in BadNames)
        {
            foreach (var route in new[] { "/document/save", "/document/open" })
            {
                var (status, body) = await Post(http, route, new { name });

                Assert.True(status == HttpStatusCode.BadRequest, $"{route} of {JsonSerializer.Serialize(name)} gave {status}.");
                Assert.Equal(DiagnosticCodes.ApiBadRequest, body.GetProperty("error").GetProperty("code").GetString());
            }
        }

        // No request made a file or a folder, also not outside the document folder.
        Assert.Equal(before, Directory.GetFileSystemEntries(_folder, "*", SearchOption.AllDirectories));
        host.Session.Close();
    }

    [Theory]
    [InlineData("plate", "plate.3de")]
    [InlineData("plate.3de", "plate.3de")]
    [InlineData("plate.3DE", "plate.3DE")]
    [InlineData("a b.c", "a b.c.3de")]
    [InlineData("CONSOLE", "CONSOLE.3de")]
    [InlineData("com10", "com10.3de")]
    [InlineData("nul-plate", "nul-plate.3de")]
    [InlineData(LongestName, LongestName + ".3de")]
    public void A_Plain_Name_Resolves_In_The_Folder_With_The_Extension(string name, string file)
    {
        var folder = new DocumentFolder(Documents);

        Assert.Equal(Path.Combine(Path.GetFullPath(Documents), file), folder.Resolve(name, out var refusal));
        Assert.Null(refusal);
    }

    // E79 of the second codebase review of 2026-10-28: a folder with a final separator
    // refused each name.
    [Fact]
    public void A_Folder_With_A_Final_Separator_Resolves_A_Plain_Name()
    {
        var folder = new DocumentFolder(Documents + Path.DirectorySeparatorChar);

        Assert.Equal(Path.Combine(Path.GetFullPath(Documents), "plate.3de"), folder.Resolve("plate", out var refusal));
        Assert.Null(refusal);
    }

    // ADR-0090 (finding E164, TASK-0291): a save whose delete of the old file fails gives HTTP 200 with the warning
    // W-IO-OLD-FILE-KEPT in its list; until TASK-0291 only the desktop showed it, and an agent saw a plain success.
    [Fact]
    public async Task A_Save_That_Keeps_The_Old_File_Lists_The_Warning()
    {
        var old = Path.Combine(_folder, "old.3de");
        static Stream Open(string file, FileMode mode) => new FileStream(file, mode, FileAccess.ReadWrite, FileShare.Read);
        static void Delete(string file) => throw new IOException("Another program holds the file.");
        var host = new EngineHost(new InProcessMeshBackend());
        host.Session.Attach(Engine.Core.Persistence.DocumentJournal.ForTest(old, Engine.Contracts.Document.Millimetre, null, Open, Delete));
        await host.Session.Apply(new Engine.Core.Commands.NoOpCommand { Echo = "one" });
        await using var app = await StartSurface(host, new DocumentFolder(Documents));
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        var (status, body) = await Post(http, "/document/save", new { name = "plate" });
        host.Session.Close();

        Assert.Equal(HttpStatusCode.OK, status);
        var warning = Assert.Single(body.GetProperty("warnings").EnumerateArray());
        Assert.Equal((DiagnosticCodes.IoOldFileKept, old), (warning.GetProperty("code").GetString(), warning.GetProperty("path").GetString()));
        Assert.True(File.Exists(old));
    }

    // E85: engine-api-http with no --file refused a save with HTTP 409, and an open with 501.
    [Fact]
    public async Task A_Save_On_A_Host_With_No_File_Is_Not_Supported()
    {
        var host = new EngineHost(new InProcessMeshBackend());
        await using var app = await StartSurface(host, new DocumentFolder(Documents));
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        var (status, body) = await Post(http, "/document/save", new { name = "plate" });

        Assert.Equal(HttpStatusCode.NotImplemented, status);
        Assert.Equal(DiagnosticCodes.ApiNotSupported, body.GetProperty("error").GetProperty("code").GetString());
        Assert.False(File.Exists(Path.Combine(Documents, "plate.3de")));
    }

    // E80: a name with a lone surrogate gave HTTP 500 with no body.
    [Fact]
    public async Task A_Name_That_Is_Not_Well_Formed_Text_Is_Refused()
    {
        var host = new EngineHost(new InProcessMeshBackend(), new DocumentFileOptions(null, Path.Combine(_folder, "unsaved")));
        await using var app = await StartSurface(host, new DocumentFolder(Documents, (_, _) => Task.FromResult<ErrorDetail?>(null)));
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        foreach (var route in new[] { "/document/save", "/document/open" })
        {
            using var content = new StringContent("{\"name\":\"\\ud800\"}", System.Text.Encoding.UTF8, "application/json");
            using var response = await http.PostAsync(route, content);
            var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(DiagnosticCodes.ApiBadRequest, body.GetProperty("error").GetProperty("code").GetString());
        }

        host.Session.Close();
    }

    // Finding E105 of the codebase review of 2026-10-31 (TASK-0132): a repeated member took its last
    // value. Each route of a document refuses it, as the envelopes of E101 do.
    [Fact]
    public async Task A_Repeated_Member_Of_A_Document_Route_Is_Refused()
    {
        var host = new EngineHost(new InProcessMeshBackend(), new DocumentFileOptions(null, Path.Combine(_folder, "unsaved")));
        await using var app = await StartSurface(host, new DocumentFolder(Documents, (_, _) => Task.FromResult<ErrorDetail?>(null)));
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        foreach (var route in new[] { "/document/save", "/document/open" })
        {
            using var content = new StringContent("{\"name\":\"a\",\"name\":\"b\"}", System.Text.Encoding.UTF8, "application/json");
            using var response = await http.PostAsync(route, content);
            var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(DiagnosticCodes.ApiBadRequest, body.GetProperty("error").GetProperty("code").GetString());
        }

        Assert.False(File.Exists(Path.Combine(Documents, "a.3de")) || File.Exists(Path.Combine(Documents, "b.3de")));
        host.Session.Close();
    }

    // ADR-0030 item 4: engine-api-http cannot start itself again.
    [Fact]
    public async Task An_Open_On_A_Host_That_Cannot_Start_Again_Is_Not_Supported()
    {
        var host = new EngineHost(new InProcessMeshBackend());
        await using var app = await StartSurface(host, new DocumentFolder(Documents));
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        var (status, body) = await Post(http, "/document/open", new { name = "plate" });

        Assert.Equal(HttpStatusCode.NotImplemented, status);
        Assert.Equal(DiagnosticCodes.ApiNotSupported, body.GetProperty("error").GetProperty("code").GetString());
    }

    // Row P0.286 (ADR-0294 item 4): a settings file of before the new names holds the group "Engine". A host still reads it, and the
    // new key wins.
    [Fact]
    public void An_Old_Settings_File_Still_Gives_The_Folders()
    {
        Directory.CreateDirectory(_folder);
        IConfiguration Settings(string text)
        {
            var file = Path.Combine(_folder, "settings.json");
            File.WriteAllText(file, text);
            return new ConfigurationBuilder().AddJsonFile(file).Build();
        }

        var old = Settings("""{ "Engine": { "AssetFolder": "C:/old/assets", "DocumentFolder": "C:/old/documents" } }""");
        Assert.Equal(("C:/old/assets", "C:/old/documents"), (EngineSurface.FolderSetting(old, "AssetFolder"), EngineSurface.FolderSetting(old, "DocumentFolder")));
        var both = Settings("""{ "Engine": { "AssetFolder": "C:/old/assets" }, "Design": { "AssetFolder": "C:/new/assets" } }""");
        Assert.Equal("C:/new/assets", EngineSurface.FolderSetting(both, "AssetFolder"));
        Assert.Null(EngineSurface.FolderSetting(both, "DocumentFolder"));
    }

    // ADR-0030 item 2: a host with no folder of its own, as engine-api-http, reads the
    // setting Design:DocumentFolder and cannot start itself again.
    [Fact]
    public async Task A_Surface_With_No_Folder_Of_Its_Own_Reads_The_Setting_And_Refuses_An_Open()
    {
        var host = new EngineHost(new InProcessMeshBackend(), new DocumentFileOptions(null, Path.Combine(_folder, "unsaved")));
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration["Design:DocumentFolder"] = Documents;
        builder.AddEngineSurface(_ => host);
        await using var app = builder.Build();
        app.MapEngineSurface();
        await app.StartAsync();
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        Directory.CreateDirectory(Documents);

        var (opened, _) = await Post(http, "/document/open", new { name = "plate" });
        var (saved, _) = await Post(http, "/document/save", new { name = "plate" });

        Assert.Equal(HttpStatusCode.NotImplemented, opened);
        Assert.Equal(HttpStatusCode.OK, saved);
        Assert.Equal(Path.Combine(Path.GetFullPath(Documents), "plate.3de"), host.Session.FilePath);
        host.Session.Close();
    }

    // V37 of the second codebase review of 2026-10-28: after an accepted open, the surface
    // refuses each command, save and open with HTTP 503, so no command changes the old document.
    [Fact]
    public async Task An_Open_Gives_The_Path_To_The_Host_And_Its_Answer_To_The_Agent()
    {
        var asked = new List<string>();
        var host = new EngineHost(new InProcessMeshBackend(), new DocumentFileOptions(null, Path.Combine(_folder, "unsaved")));
        var folder = new DocumentFolder(Documents, (path, _) =>
        {
            asked.Add(path);
            return Task.FromResult<ErrorDetail?>(path.EndsWith("bad.3de", StringComparison.Ordinal)
                ? new ErrorDetail(DiagnosticCodes.IoLoadFailed, "no")
                : null);
        });
        await using var app = await StartSurface(host, folder);
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

        var (refused, body) = await Post(http, "/document/open", new { name = "bad" });
        var (applied, _) = await Post(http, "/commands", new { name = "NoOp", schemaVersion = 1, parameters = new { echo = "before" } });
        var (accepted, _) = await Post(http, "/document/open", new { name = "plate" });
        var after = new[]
        {
            await Post(http, "/commands", new { name = "NoOp", schemaVersion = 1, parameters = new { echo = "after" } }),
            await Post(http, "/document/save", new { name = "copy" }),
            await Post(http, "/document/open", new { name = "other" }),
        };
        var state = JsonDocument.Parse(await http.GetStringAsync("/document")).RootElement;

        Assert.Equal(HttpStatusCode.Conflict, refused);
        Assert.Equal(DiagnosticCodes.IoLoadFailed, body.GetProperty("error").GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.OK, applied);
        Assert.Equal(HttpStatusCode.Accepted, accepted);
        Assert.True(folder.OpenAccepted);
        foreach (var (status, reply) in after)
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
            Assert.Equal(DiagnosticCodes.ApiOpenPending, reply.GetProperty("error").GetProperty("code").GetString());
        }

        Assert.Equal(1, state.GetProperty("version").GetInt64());
        Assert.Equal([Path.Combine(Path.GetFullPath(Documents), "bad.3de"), Path.Combine(Path.GetFullPath(Documents), "plate.3de")], asked);
        host.Session.Close();
    }

    // ADR-0030 item 5: the check opens the file in a scratch session, and gives the code of a
    // file that does not open. With no hold it reads the file that the host itself holds. With
    // the hold, a held file fails on Windows (V31 of the second codebase review of 2026-10-28):
    // on Linux and macOS .NET takes no lock for a write with the share of a read.
    [Fact]
    public async Task The_Check_Before_An_Open_Reads_A_Held_File_And_Gives_The_Code_Of_A_Bad_One()
    {
        var path = Path.Combine(_folder, "held.3de");
        var session = new DocumentSession(EngineHosting.CreateDefault(new InProcessMeshBackend()));
        DocumentFile.Create(session, path);
        await session.Apply(new NoOpCommand { Echo = "x" });

        var good = await DocumentFile.Check(path, new InProcessMeshBackend(), hold: false);
        var otherBackend = await DocumentFile.Check(path, NullGeometryBackend.Instance, hold: false);
        var heldElsewhere = await DocumentFile.Check(path, new InProcessMeshBackend());
        if (OperatingSystem.IsWindows())
            Assert.Equal(DiagnosticCodes.IoLoadFailed, heldElsewhere!.Code);
        session.Close();
        var bad = Path.Combine(_folder, "bad.3de");
        File.WriteAllText(bad, "{\"format\":\"another\"}\n");
        var badHeader = await DocumentFile.Check(bad, new InProcessMeshBackend());

        Assert.Null(good);
        Assert.Equal(DiagnosticCodes.IoBackendMismatch, otherBackend!.Code);
        Assert.Equal(DiagnosticCodes.IoLoadFailed, badHeader!.Code);
        Assert.Equal(2, File.ReadAllLines(path).Length);
    }
}
