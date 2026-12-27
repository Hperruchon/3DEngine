using System.Diagnostics;
using Design.Tests.Governance;

namespace Design.Tests.Pipeline;

// P0.507 (TASK-1222): eng/lane/close.js writes the closing lines of a row. Each test has its own documents in its own folder.
public sealed class CloseToolTests : IDisposable
{
    private const string Ledger = "# Ledger\n\n## v0.7 — Old (B1.0, TASK-0001)\n\nOld text.\n";
    private const string Task = "---\nstatus: Active\n---\n\n## Outcome\nStatus: Active\n";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"close-{Guid.NewGuid():N}");

    public CloseToolTests()
    {
        // Git writes CRLF on Windows: the ledger has it here, and the other files have LF.
        Write("docs/CURRENT-STATE.md", Ledger.Replace("\n", "\r\n", StringComparison.Ordinal));
        Write("main/CURRENT-STATE.md", Ledger);
        Write("docs/fr/ou-on-en-est.md", "à la version v0.7.\n\n| Préparation | État |\n|---|---|\n| Le but | Validé |\n\nSuite.\n");
        Write("tasks/TASK-0002-a-row.md", Task);
        Write("text.txt", "The title\n| La ligne | Faite |\n\nThe entry.\n");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string At(string file) => Path.Combine(_root, file);

    private string Read(string file) => File.ReadAllText(At(file));

    private void Write(string file, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(file))!);
        File.WriteAllText(At(file), text);
    }

    private (int Exit, string Output) Close(string row = "P0.2")
    {
        var start = new ProcessStartInfo("node") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in (string[])[RepositoryFiles.Path("eng", "lane", "close.js"), row, "TASK-0002", At("text.txt")])
            start.ArgumentList.Add(argument);
        start.Environment["LANE_FOLDER"] = _root;
        start.Environment["LANE_MAIN"] = At("main");
        start.Environment["LANE_DATA"] = At("data");
        start.Environment["LANE_DIR"] = At("locks");
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, (output + error.Result).Trim());
    }

    [Fact]
    public void A_Row_Gets_Its_Lines_With_The_Next_Version()
    {
        Assert.Equal((0, "v0.8"), Close());

        Assert.Equal((Ledger + "\n## v0.8 — The title (P0.2, TASK-0002)\n\nThe entry.\n").Replace("\n", "\r\n", StringComparison.Ordinal), Read("docs/CURRENT-STATE.md"));
        Assert.Equal("à la version v0.8.\n\n| Préparation | État |\n|---|---|\n| Le but | Validé |\n| La ligne | Faite |\n\nSuite.\n", Read("docs/fr/ou-on-en-est.md"));
        Assert.Equal("---\nstatus: Done\n---\n\n## Outcome\nStatus: Done · the commit that closes this task · v0.8\n", Read("tasks/TASK-0002-a-row.md"));
    }

    [Fact]
    public void A_Missing_Place_Changes_No_File()
    {
        // The task file is the last place that the tool reads.
        Write("tasks/TASK-0002-a-row.md", "---\nstatus: Active\n---\n");
        var before = (Read("docs/CURRENT-STATE.md"), Read("docs/fr/ou-on-en-est.md"));

        var (exit, output) = Close();

        Assert.Equal(1, exit);
        Assert.Contains("Outcome", output, StringComparison.Ordinal);
        Assert.Equal(before, (Read("docs/CURRENT-STATE.md"), Read("docs/fr/ou-on-en-est.md")));
    }
}
