using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Design.Api.Http;
using Design.Cli;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using WriteSetCheck;

namespace Design.Tests.Persistence;

// ADR-0296 (row P0.274, TASK-0656): each step that a host writes records the version of the app, and nothing else of the file
// changes. Client.App.Tests/PhoneFilesTests.cs holds the host of the phone. GroupHistoryTests holds the bytes of a step with no version.
public sealed class AppVersionTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("app-version-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // The version that a line records, or null.
    private static string? AppOf(string line)
    {
        using var step = JsonDocument.Parse(line);
        return step.RootElement.TryGetProperty("app", out var app) ? app.GetString() : null;
    }

    // The version is the last one of the ledger, with the commit of the build.
    [Fact]
    public async Task The_Host_Of_The_Pc_And_The_Command_Line_Record_The_Version()
    {
        var pc = Path.Combine(_folder, "pc.3de");
        var host = new DesignHost(new InProcessMeshBackend(), new DocumentFileOptions(pc, null));
        await host.Session.Apply(new NoOpCommand { Echo = "x" });
        host.Session.Close();
        var line = Path.Combine(_folder, "line.3de");
        var managed = new BackendChoice(() => new InProcessMeshBackend(), () => false);
        var exit = await global::Design.Cli.Cli.RunAsync(["apply", "NoOp", "--file", line, "--param", "echo=x"], new StringWriter(), new StringWriter(), CancellationToken.None, managed);

        Assert.Equal(0, exit);
        var ledger = File.ReadLines(RepositoryFiles.Path("docs", "CURRENT-STATE.md")).Last(text => text.StartsWith("## v", StringComparison.Ordinal));
        var version = Regex.Escape(Regex.Match(ledger, @"v\d+\.\d+").Value);
        foreach (var file in new[] { pc, line })
        {
            var apps = File.ReadAllLines(file).Select(AppOf).ToArray();
            Assert.Equal(2, apps.Length);
            Assert.Null(apps[0]);
            Assert.Matches($@"^{version}\+([0-9a-f]{{8}}(\.modified)?|unknown)$", apps[1]);

            // A copy of the sources with no git gives "unknown". In a repository the text names a commit of it.
            if (Path.Exists(RepositoryFiles.Path(".git")))
                Assert.True(IsCommit(Regex.Match(apps[1]!, @"\+(\w+)").Groups[1].Value), $"{apps[1]} names no commit of this repository.");
        }
    }

    private static bool IsCommit(string name)
    {
        var git = Judge.FindGit(RepositoryFiles.Root, Environment.GetEnvironmentVariable("PATH"));
        using var process = Process.Start(new ProcessStartInfo(git!, ["cat-file", "-e", name + "^{commit}"]) { WorkingDirectory = RepositoryFiles.Root, RedirectStandardError = true })!;
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0;
    }

    // An old project keeps each of its bytes when a new step comes, the new step holds the member beside the backend, and the file
    // opens again with a host and with no host.
    [NativeManifoldFact]
    public async Task A_New_Step_Of_An_Old_Project_Records_The_Version_And_Changes_No_Old_Byte()
    {
        var before = await File.ReadAllBytesAsync(RepositoryFiles.Path("testdata", "projects", "lamp.3de"));
        var path = Path.Combine(_folder, "lamp.3de");
        await File.WriteAllBytesAsync(path, before);
        var id = new Guid("11111111-2222-3333-4444-555555555555");

        async Task<long> Open(string? app, Command? next)
        {
            using var backend = new ManifoldGeometryBackend();
            var session = new DocumentSession(DesignHosting.CreateDefault(backend, app: app));
            try
            {
                Assert.Empty(await DocumentFile.Open(session, path));
                if (next is not null)
                    Assert.Equal(CommandStatus.Applied, (await session.Apply(next)).Status);
                return await session.Read((document, _) => document.Version);
            }
            finally
            {
                session.Close();
            }
        }

        var version = await Open("v0.1+01234567.modified", new NoOpCommand { CommandId = id, Echo = "x" });

        var after = await File.ReadAllBytesAsync(path);
        Assert.True(after.AsSpan().StartsWith(before));
        Assert.Equal(
            $"{{\"version\":{version},\"backend\":{{\"name\":\"manifold\",\"version\":\"{ManifoldVersion()}\"}},\"app\":\"v0.1+01234567.modified\","
            + "\"command\":{\"name\":\"NoOp\",\"schemaVersion\":1,\"commandId\":\"11111111-2222-3333-4444-555555555555\","
            + "\"expectedDocumentVersion\":null,\"parameters\":{\"echo\":\"x\"}}}\n",
            Encoding.UTF8.GetString(after.AsSpan(before.Length)));
        Assert.Equal(version, await Open(null, null));
        Assert.Equal(version, await Open("v0.2+89abcdef", null));
        Assert.Equal(after, await File.ReadAllBytesAsync(path));
    }

    private static string ManifoldVersion()
    {
        using var backend = new ManifoldGeometryBackend();
        return backend.Identity.Version;
    }
}
