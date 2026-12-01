using System.Text.Json;
using Engine.Core;
using Engine.Core.Geometry;
using Engine.Geometry.Manifold;

namespace Engine.Tests.Cli;

// ADR-0204 items 1 to 5 (phase P0.206, TASK-0507, findings E6 (c) and (e) of the codebase review of 2026-09-23): apply and query
// work on a document file. Until TASK-0507 each run built an empty Document, so a query found no body and a second command could
// not build on the first, and an unknown command name got its refusal outside the bus. The managed backend holds boxes, which is
// enough for these commands, so the tests do not need the native library.
public sealed class CliDocumentFileTests : IDisposable
{
    private static readonly BackendChoice Managed = new(() => new InProcessMeshBackend(), () => false);

    private readonly string _folder = Directory.CreateTempSubdirectory("cli-file-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string FilePath => Path.Combine(_folder, "part.3de");

    private static (int Exit, string Output, string Error) Run(params string[] arguments)
    {
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var exit = global::Engine.Cli.Cli.RunAsync(arguments, stdout, stderr, CancellationToken.None, Managed).GetAwaiter().GetResult();
        return (exit, stdout.ToString(), stderr.ToString());
    }

    private (int Exit, JsonElement Root) Box()
    {
        var (exit, output, _) = Run("apply", "CreateBox", "--file", FilePath, "--param", "sizeX=10", "--param", "sizeY=20", "--param", "sizeZ=30");
        return (exit, JsonDocument.Parse(output).RootElement.Clone());
    }

    [Fact]
    public void A_Query_On_The_File_Finds_The_Body_That_An_Apply_Wrote()
    {
        var (exit, created) = Box();
        var body = created.GetProperty("outputs").GetProperty("bodyId").GetString();

        var (queryExit, output, error) = Run("query", "GetBodies", "--file", FilePath);

        Assert.Equal(0, exit);
        Assert.True(File.Exists(FilePath));
        Assert.Equal(0, queryExit);
        Assert.Equal(string.Empty, error);
        var root = JsonDocument.Parse(output).RootElement;
        Assert.Equal(1, root.GetProperty("asOfDocumentVersion").GetInt64());
        var bodies = root.GetProperty("result").GetProperty("bodies").EnumerateArray().Select(item => item.GetProperty("bodyId").GetString()).ToArray();
        Assert.Equal(body, Assert.Single(bodies));
    }

    [Fact]
    public void A_Second_Apply_Builds_On_The_First()
    {
        var (_, created) = Box();
        var body = created.GetProperty("outputs").GetProperty("bodyId").GetString();

        var (exit, output, _) = Run("apply", "RenameBody", "--file", FilePath, "--param", $"bodyId={body}", "--param", "name=Plate");
        var (_, read, _) = Run("query", "GetBodyInfo", "--file", FilePath, "--param", $"bodyId={body}");

        Assert.Equal(0, exit);
        var root = JsonDocument.Parse(output).RootElement;
        Assert.Equal("Applied", root.GetProperty("status").GetString());
        Assert.Equal(2, root.GetProperty("documentVersion").GetInt64());
        Assert.Equal("Plate", JsonDocument.Parse(read).RootElement.GetProperty("result").GetProperty("name").GetString());
    }

    // ADR-0204 item 3: a new file that no command changed holds a header only, so a refused first command leaves no file.
    [Theory]
    [InlineData("CreateBox", "sizeX=0")]
    [InlineData("CreateBx", null)]
    public void A_Refused_First_Command_Leaves_No_File(string name, string? parameter)
    {
        string[] arguments = parameter is null
            ? ["apply", name, "--file", FilePath]
            : ["apply", name, "--file", FilePath, "--param", parameter, "--param", "sizeY=1", "--param", "sizeZ=1"];

        var (exit, output, _) = Run(arguments);

        Assert.Equal(1, exit);
        Assert.Equal("Rejected", JsonDocument.Parse(output).RootElement.GetProperty("status").GetString());
        Assert.False(File.Exists(FilePath));
    }

    // ADR-0204 item 5 (finding E6 (c)): the bus gives the refusal of an unknown name, with the version of the Document, and the
    // file does not change. Until TASK-0507 the command line gave the version 0.
    [Fact]
    public void An_Unknown_Name_On_A_File_Gets_The_Version_Of_The_Document_And_Does_Not_Change_The_File()
    {
        Box();
        var before = File.ReadAllBytes(FilePath);

        var (exit, output, _) = Run("apply", "CreateBx", "--file", FilePath);

        Assert.Equal(1, exit);
        var root = JsonDocument.Parse(output).RootElement;
        Assert.Equal(DiagnosticCodes.CommandUnknown, root.GetProperty("error").GetProperty("code").GetString());
        Assert.Equal(1, root.GetProperty("documentVersion").GetInt64());
        Assert.Equal(before, File.ReadAllBytes(FilePath));
    }

    // ADR-0204 item 2: query reads the file with no journal, so the file does not change.
    [Fact]
    public void A_Query_Does_Not_Change_The_File()
    {
        Box();
        var before = File.ReadAllBytes(FilePath);

        var (exit, _, _) = Run("query", "GetBodies", "--file", FilePath);

        Assert.Equal(0, exit);
        Assert.Equal(before, File.ReadAllBytes(FilePath));
    }

    [Fact]
    public void A_Query_Of_A_File_That_Does_Not_Exist_Gives_E_IO_LOAD_FAILED_And_Makes_No_File()
    {
        var (exit, output, _) = Run("query", "GetBodies", "--file", FilePath);

        Assert.Equal(1, exit);
        Assert.Equal(DiagnosticCodes.IoLoadFailed, JsonDocument.Parse(output).RootElement.GetProperty("error").GetProperty("code").GetString());
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void A_File_That_Is_Not_A_Document_Gives_E_IO_LOAD_FAILED_And_Does_Not_Change()
    {
        File.WriteAllText(FilePath, "not a document\n");

        var (exit, output, _) = Run("apply", "CreateBox", "--file", FilePath, "--param", "sizeX=1", "--param", "sizeY=1", "--param", "sizeZ=1");

        Assert.Equal(1, exit);
        Assert.Equal(DiagnosticCodes.IoLoadFailed, JsonDocument.Parse(output).RootElement.GetProperty("error").GetProperty("code").GetString());
        Assert.Equal("not a document\n", File.ReadAllText(FilePath));
    }

    // ADR-0204 item 1: a file gives its kind, and a --kind that differs is a usage error.
    [Fact]
    public void A_Kind_That_Differs_From_The_Kind_Of_The_File_Is_A_Usage_Error()
    {
        Box();

        var (exit, _, error) = Run("query", "GetBodies", "--file", FilePath, "--kind", "assembly");

        Assert.Equal(2, exit);
        Assert.Contains("is a document of the kind part", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--file")]
    [InlineData("--file", " ")]
    [InlineData("--file", "a.3de", "--file", "b.3de")]
    public void A_File_Option_With_No_Valid_Path_Or_Two_Times_Is_A_Usage_Error(params string[] options)
    {
        var (exit, output, _) = Run(["query", "GetBodies", .. options]);

        Assert.Equal(2, exit);
        Assert.Equal(string.Empty, output);
    }
}
