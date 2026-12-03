using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using Engine.Api.Http;
using Engine.Api.Http.WebSockets;
using Engine.Cli;
using Engine.Core;
using Engine.Core.Geometry;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Engine.Tests.Hosting;

// TASK-0036. Each host requires the native backend and stops with
// E-GEOM-BACKEND-INIT when its library does not load. Until TASK-0036 each host
// took the managed backend with no message (finding E3 of the codebase review of
// 2026-09-23). A probe that answers "not available" stands for a computer with
// no library; a run with the library hidden from the output folders showed the
// same result on the real programs.
public class BackendSelectionTests : IClassFixture<WebApplicationFactory<Program>>
{
    // ADR-0204 item 6 (TASK-0507): the one choice of the backend of each host. A probe that answers false stands for a computer
    // with no library, and a factory of the managed backend is the choice of a test.
    private static readonly BackendChoice NoNativeLibrary = new(null, () => false);

    private static readonly BackendChoice Managed = new(() => new InProcessMeshBackend(), () => false);

    private readonly WebApplicationFactory<Program> _baseFactory;

    public BackendSelectionTests(WebApplicationFactory<Program> factory)
    {
        _baseFactory = factory;
    }

    [Fact]
    public async Task The_Command_Line_Stops_With_E_GEOM_BACKEND_INIT_When_The_Library_Does_Not_Load()
    {
        var stdout = new StringWriter();
        var stderr = new StringWriter();

        var exit = await Engine.Cli.Cli.RunAsync(
            ["apply", "CreateBox", "--param", "sizeX=1", "--param", "sizeY=2", "--param", "sizeZ=3"],
            stdout, stderr, CancellationToken.None, NoNativeLibrary);

        Assert.Equal(Engine.Cli.Cli.ExitBackendUnavailable, exit);
        Assert.Equal(string.Empty, stdout.ToString());
        Assert.StartsWith(DiagnosticCodes.GeomBackendInit + ":", stderr.ToString());
        Assert.Contains(ManifoldGeometryBackend.NativeLibraryName, stderr.ToString());
    }

    // Finding E37 of the codebase review of 2026-10-08 (TASK-0137): with no library, a misspelled command
    // or query gave the exit code 3 of the backend. The name comes before the backend.
    [Fact]
    public async Task With_No_Library_A_Misspelled_Name_Gives_Its_Own_Error()
    {
        var command = new StringWriter();
        var query = new StringWriter();

        var applyExit = await Engine.Cli.Cli.RunAsync(
            ["apply", "CreateBx"], command, new StringWriter(), CancellationToken.None, NoNativeLibrary);
        var queryExit = await Engine.Cli.Cli.RunAsync(
            ["query", "GetBoundingBx"], query, new StringWriter(), CancellationToken.None, NoNativeLibrary);

        Assert.Equal(Engine.Cli.Cli.ExitRejected, applyExit);
        Assert.Contains(DiagnosticCodes.CommandUnknown, command.ToString());
        Assert.Equal(Engine.Cli.Cli.ExitRejected, queryExit);
        Assert.Contains(DiagnosticCodes.QueryUnknown, query.ToString());
    }

    // Finding E38 of the codebase review of 2026-10-08 (TASK-0138): on win-x64 the sentence said that the
    // package holds win-x64. A platform of the package and a platform with no payload give two causes.
    [Fact]
    public void The_Reason_Separates_A_Missing_File_From_A_Platform_With_No_Payload()
    {
        var packaged = ManifoldGeometryBackend.UnavailableReason("win-x64");
        var other = ManifoldGeometryBackend.UnavailableReason("linux-arm64");

        Assert.Contains("the file is not in the folder of the program", packaged, StringComparison.Ordinal);
        Assert.DoesNotContain("platforms win-x64, linux-x64, osx-arm64, android-arm64 and android-x64 only", packaged, StringComparison.Ordinal);
        Assert.Contains("platforms win-x64, linux-x64, osx-arm64, android-arm64 and android-x64 only", other, StringComparison.Ordinal);
        Assert.DoesNotContain("the file is not in the folder of the program", other, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_Test_Can_Give_The_Command_Line_The_Managed_Backend()
    {
        var stdout = new StringWriter();

        var exit = await Engine.Cli.Cli.RunAsync(
            ["apply", "CreateBox", "--param", "sizeX=1", "--param", "sizeY=2", "--param", "sizeZ=3"],
            stdout, new StringWriter(), CancellationToken.None, Managed);

        Assert.Equal(Engine.Cli.Cli.ExitApplied, exit);
    }

    [Fact]
    public void The_Http_Host_Refuses_To_Build_Its_Engine_When_The_Library_Does_Not_Load()
    {
        var error = Assert.Throws<BackendUnavailableException>(
            () => ServerEngine.Create(NoNativeLibrary));

        Assert.StartsWith(DiagnosticCodes.GeomBackendInit + ":", error.Message);
        Assert.Contains(ManifoldGeometryBackend.NativeLibraryName, error.Message);
    }

    // ADR-0204 item 6 (TASK-0507, finding E39): the one choice gives the factory of a test, the native factory, or the reason of
    // the stop.
    [Fact]
    public void The_Choice_Gives_The_Factory_Of_A_Test_Or_The_Reason_Of_The_Stop()
    {
        var managed = Managed.Choose(out var none);
        var stop = NoNativeLibrary.Choose(out var reason);
        var native = new BackendChoice(null, () => true).Choose(out var nothing);

        Assert.Null(none);
        Assert.Equal("managed", managed!().Identity.Name);
        Assert.Null(stop);
        Assert.Equal(ManifoldGeometryBackend.UnavailableReason(), reason);
        Assert.NotNull(native);
        Assert.Null(nothing);
    }

    // ADR-0204 item 6 (TASK-0507, finding E39): the hosts held four copies of the choice until TASK-0507. Only the project of the
    // native backend may probe the library or give the reason of the stop; each host calls BackendChoice.
    [Fact]
    public void Only_The_Project_Of_The_Native_Backend_Probes_The_Library()
    {
        var root = Governance.RepositoryFiles.Root;
        var offenders = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Where(path => path.Split('/') is var parts
                && !parts.Any(part => part is "bin" or "obj" or ".git" or ".claude" || part.Contains("Tests", StringComparison.Ordinal))
                && parts[0] != "Engine.Geometry.Manifold")
            .Where(path => System.Text.RegularExpressions.Regex.IsMatch(
                File.ReadAllText(Path.Combine(root, path)), @"\b(IsNativeAvailable|UnavailableReason)\s*\("))
            .ToArray();

        Assert.Empty(offenders);
    }

    [NativeManifoldFact]
    public async Task Schema_Backend_Gives_The_Name_And_The_Version_Of_The_Native_Backend()
    {
        using var factory = _baseFactory.WithWebHostBuilder(_ => { });

        var json = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/schema/backend");

        Assert.Equal("manifold", json.GetProperty("name").GetString());
        Assert.Equal(ManifoldGeometryBackend.NativeVersion, json.GetProperty("version").GetString());
    }

    [Fact]
    public async Task Schema_Backend_Names_The_Managed_Backend_When_A_Test_Selects_It()
    {
        using var factory = _baseFactory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.Replace(ServiceDescriptor.Singleton(Managed))));

        var json = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/schema/backend");

        Assert.Equal("managed", json.GetProperty("name").GetString());
        // E35 (TASK-0139): the version is the identity of the backend, and not the version of an assembly.
        Assert.Equal(new InProcessMeshBackend().Identity.Version, json.GetProperty("version").GetString());
    }

    // The version that /schema/backend gives must be the version of the native
    // package that the project file pins, so that the answer cannot drift. The
    // package can add a fourth part for a rebuild of the same source (3.5.2.1,
    // TASK-0048); the first three parts are the Manifold version.
    [Fact]
    public void The_Native_Version_Is_The_Version_Of_The_Pinned_Package()
    {
        var project = XDocument.Load(Governance.RepositoryFiles.Path(
            "Engine.Geometry.Manifold", "Engine.Geometry.Manifold.csproj"));

        var pinned = project.Descendants()
            .Where(e => e.Name.LocalName == "PackageReference")
            .Single(e => e.Attribute("Include")?.Value == "Engine.Geometry.Manifold.Native")
            .Attribute("Version")!.Value;

        Assert.Equal(ManifoldGeometryBackend.NativeVersion, string.Join('.', pinned.Split('.').Take(3)));
    }
}
