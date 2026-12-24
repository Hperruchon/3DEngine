using System.Text.Json.Nodes;
using Engine.Contracts;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;
using Engine.Tests.Governance;

namespace Engine.Tests.Persistence;

// Row P0.273 (TASK-0800): a project that an older version wrote opens with the same design. The projects are in
// testdata/projects, whose README.md says how they were made. The setting ENGINE_OLD_PROJECTS can name one more folder, on the PC
// only: it holds copies of projects of the owner, each with its stored design, and a folder "assets" with their images and meshes.
public sealed class OldProjectTests : IDisposable
{
    public const string FolderSetting = "ENGINE_OLD_PROJECTS";

    private static readonly string Repository = RepositoryFiles.Path("testdata", "projects");

    private readonly string _folder = Directory.CreateTempSubdirectory("old-projects-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // The projects of the repository, then those of the folder of the setting. A setting of a folder that does not exist, or that
    // holds no project, is a fault: a test that read nothing is not evidence.
    internal static IReadOnlyList<string> Projects(string? folder)
    {
        string[] Of(string place) => [.. Directory.GetFiles(place, "*" + DocumentFile.Extension).Order(StringComparer.Ordinal)];
        if (string.IsNullOrEmpty(folder))
            return Of(Repository);
        if (!Directory.Exists(folder) || Of(folder) is not { Length: > 0 } others)
            throw new InvalidOperationException($"The setting {FolderSetting} names a folder with no project.");
        return [.. Of(Repository), .. others];
    }

    public static TheoryData<string> Names() => [.. Projects(Environment.GetEnvironmentVariable(FolderSetting)).Select(Name)];

    // A project of the repository by its file name, and another one by its whole path.
    private static string Name(string path) => Path.GetDirectoryName(path) == Repository ? Path.GetFileName(path) : path;

    [NativeManifoldTheory]
    [MemberData(nameof(Names))]
    public async Task A_Project_Of_An_Older_Version_Opens_With_The_Same_Design(string name)
    {
        var original = Path.Combine(Repository, name);
        var stored = Path.ChangeExtension(original, ".json");
        Assert.True(File.Exists(stored), $"{name} has no stored design {Path.GetFileName(stored)}. The head of OldProjectContent.cs says how to make it.");
        var before = await File.ReadAllBytesAsync(original);
        var copy = Path.Combine(_folder, Path.GetFileName(original));
        await File.WriteAllBytesAsync(copy, before);

        var assets = Path.GetDirectoryName(original) == Repository
            ? RepositoryFiles.Path("testdata", "stl")
            : Path.Combine(Path.GetDirectoryName(original)!, "assets");
        JsonObject now;
        try
        {
            now = await OldProjectContent.Read(copy, assets);
        }
        catch (DocumentFileException failure)
        {
            Assert.Fail($"{name} does not open: {failure.Message}");
            throw;
        }

        var differences = OldProjectContent.Differences(JsonNode.Parse(await File.ReadAllTextAsync(stored)), now);
        Assert.True(differences.Count == 0, $"{name} opens with another design, {differences.Count} differences:\n  {string.Join("\n  ", differences.Take(20))}");
        var after = await File.ReadAllBytesAsync(copy);
        Assert.True(before.AsSpan().SequenceEqual(after), $"The open of {name} changed its file.");
    }

    // The proof of the row: without the handler of one command, the open fails, and its message names the step and the command.
    [NativeManifoldFact]
    public async Task An_Open_With_No_Handler_Of_A_Command_Names_The_Step()
    {
        using var backend = new ManifoldGeometryBackend();
        var full = EngineHosting.CreateDefault(backend);
        var commands = new CommandRegistry();
        foreach (var handler in HandlerCatalog.CommandHandlers().Where(handler => handler.CommandName != "RenameBody"))
            commands.Register(handler);
        var session = new DocumentSession(full with { CommandRegistry = commands });
        try
        {
            var failure = await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Read(session, Path.Combine(Repository, "bookcase.3de")));
            Assert.Equal(DiagnosticCodes.IoLoadFailed, failure.Code);
            Assert.Contains("version 3 names the command RenameBody@", failure.Message);
        }
        finally
        {
            session.Close();
        }
    }

    [Fact]
    public void The_Folder_Of_The_Setting_Adds_Its_Projects_And_A_Folder_With_None_Is_A_Fault()
    {
        var own = Projects(null);
        Assert.NotEmpty(own);
        Assert.Throws<InvalidOperationException>(() => Projects(_folder));
        Assert.Throws<InvalidOperationException>(() => Projects(Path.Combine(_folder, "absent")));
        var more = Path.Combine(_folder, "mine.3de");
        File.WriteAllText(more, "");
        Assert.Equal([.. own, more], Projects(_folder));
    }

    // The comparison finds a changed value, a lost member, and a lost or a new item; it accepts new information and a new text of
    // a message.
    [Theory]
    [InlineData("""{"a":1,"b":[1,2]}""", 0)]
    [InlineData("""{"a":1,"b":[1,2],"c":3}""", 0)]
    [InlineData("""{"a":1.0000000000000002,"b":[1,2]}""", 1)]
    [InlineData("""{"b":[1,2]}""", 1)]
    [InlineData("""{"a":null,"b":[1,2]}""", 1)]
    [InlineData("""{"a":1,"b":[1]}""", 1)]
    [InlineData("""{"a":1,"b":[1,2,3]}""", 1)]
    [InlineData("""{"a":1,"b":{}}""", 1)]
    public void The_Comparison_Names_Each_Difference(string now, int count)
        => Assert.Equal(count, OldProjectContent.Differences(JsonNode.Parse("""{"a":1,"b":[1,2]}"""), JsonNode.Parse(now)).Count);

    [Fact]
    public void The_Text_Of_A_Message_Is_Not_The_Design_And_Its_Code_Is()
    {
        var stored = JsonNode.Parse("""{"Fault":{"Code":"E-A","Message":"old"}}""");
        Assert.Empty(OldProjectContent.Differences(stored, JsonNode.Parse("""{"Fault":{"Code":"E-A","Message":"new"}}""")));
        Assert.Equal(["/Fault/Code is \"E-B\", and it was \"E-A\""], OldProjectContent.Differences(stored, JsonNode.Parse("""{"Fault":{"Code":"E-B","Message":"old"}}""")));
    }
}
