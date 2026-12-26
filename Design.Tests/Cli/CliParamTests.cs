using System.Text;
using System.Text.Json;
using Design.Core.Geometry;
using Design.Geometry.Manifold;
using Design.Tests.Governance;

namespace Design.Tests.Cli;

public sealed class CliParamTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("cli-param-").FullName;
    private string FilePath => Path.Combine(_folder, "a file=value.txt");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static async Task<(int Exit, string Output, string Error)> Apply(string command, string pair)
    {
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var exit = await global::Design.Cli.Cli.RunAsync(
            ["apply", command, "--param", pair], stdout, stderr, CancellationToken.None,
            new BackendChoice(() => new InProcessMeshBackend(), () => false));
        return (exit, stdout.ToString(), stderr.ToString());
    }

    [Fact]
    public async Task ApplyReadsALargeDataSheetFromAFile()
    {
        var sheet = RepositoryFiles.Read("Design.Tests", "Data", "Cases", "sheets", "DAT-10.json");
        File.WriteAllText(FilePath, sheet + new string(' ', 64 * 1024 - Encoding.UTF8.GetByteCount(sheet)));

        var result = await Apply("AddDataSheet", $"sheet=@{FilePath}");

        Assert.Equal(0, result.Exit);
        Assert.Equal(string.Empty, result.Error);
    }

    [Fact]
    public async Task FileTextKeepsItsLeadingAtSignAndLineEndings()
    {
        const string text = "@café=1\r\nline two\n";
        File.WriteAllText(FilePath, text, Encoding.UTF8);
        await CheckEcho("@" + FilePath, text);
    }

    [Fact]
    public async Task TwoAtSignsGiveOneLiteralAtSign()
    {
        await CheckEcho("@@a=b", "@a=b");
        await CheckEcho("v", "v");
        await CheckEcho("a=b", "a=b");
    }

    private static async Task CheckEcho(string value, string expected)
    {
        var result = await Apply("NoOp", "echo=" + value);
        Assert.Equal(0, result.Exit);
        using var doc = JsonDocument.Parse(result.Output);
        Assert.Equal(expected, doc.RootElement.GetProperty("outputs").GetProperty("echo").GetString());
    }

    [Theory]
    [InlineData("missing", "Cannot read")]
    [InlineData("large", "65536 bytes")]
    [InlineData("invalid", "UTF-8")]
    public async Task FileErrorNamesThePathAndReason(string fault, string reason)
    {
        if (fault == "large")
            File.WriteAllText(FilePath, new string('é', 32768) + "x");
        if (fault == "invalid")
            File.WriteAllBytes(FilePath, [0xff, 0xfe, 65, 0]);

        var result = await Apply("NoOp", $"echo=@{FilePath}");

        Assert.Equal(2, result.Exit);
        Assert.Equal(string.Empty, result.Output);
        Assert.Contains(FilePath, result.Error, StringComparison.Ordinal);
        Assert.Contains(reason, result.Error, StringComparison.Ordinal);
    }
}
