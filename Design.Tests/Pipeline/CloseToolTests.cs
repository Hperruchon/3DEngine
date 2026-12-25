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
        // Git writes CRLF on Windows: the ledger has it here, and the roadmap has LF.
        Write("docs/CURRENT-STATE.md", Ledger.Replace("\n", "\r\n", StringComparison.Ordinal));
        Write("main/CURRENT-STATE.md", Ledger);
        Write("docs/roadmap.md", "## Shipped\n\n- B1.0 — Old. v0.7, TASK-0001.\n\n## Track 0 — Foundations\n\n| Phase | Content | Evenings |\n|---|---|---|\n| P0.1 | First. | 1 |\n\n## The plan\n\n| Phase | Content | Evenings |\n|---|---|---|\n| P0.9 | Later. | 1 |\n| B1.1 | A row. | 1 |\n");
        Write("docs/fr/ou-on-en-est.md", "à la version v0.7.\n\n| Préparation | État |\n|---|---|\n| Le but | Validé |\n\nSuite.\n");
        Write("tasks/TASK-0002-a-row.md", Task);
        Write("text.txt", "The title\nThe sentence\n| La ligne | Faite |\n\nThe entry.\n");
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
        var roadmap = Read("docs/roadmap.md");
        Assert.Contains("TASK-0001.\n- P0.2 — The sentence. v0.8, TASK-0002.\n\n## Track 0", roadmap, StringComparison.Ordinal);
        Assert.Contains("| P0.1 | First. | 1 |\n| P0.2 | The sentence. Track 0. Done at v0.8 (TASK-0002). | 1 |\n\n## The plan", roadmap, StringComparison.Ordinal);
        Assert.Equal("à la version v0.8.\n\n| Préparation | État |\n|---|---|\n| Le but | Validé |\n| La ligne | Faite |\n\nSuite.\n", Read("docs/fr/ou-on-en-est.md"));
        Assert.Equal("---\nstatus: Done\n---\n\n## Outcome\nStatus: Done · the commit that closes this task · v0.8\n", Read("tasks/TASK-0002-a-row.md"));
    }

    [Fact]
    public void A_Second_Run_After_Main_Took_The_Version_Replaces_Its_Lines()
    {
        Close();
        const string Other = "\n## v0.8 — Other (B1.1, TASK-0003)\n\nOther text.\n";
        // Main takes one more version after the rebase, so only the ledger of main knows it.
        Write("main/CURRENT-STATE.md", Ledger + Other + "\n## v0.9 — Third (B1.2, TASK-0004)\n\nThird text.\n");
        // The rebase keeps the two entries.
        Write("docs/CURRENT-STATE.md", Read("docs/CURRENT-STATE.md").Replace("## v0.8", Other.TrimStart() + "\n## v0.8", StringComparison.Ordinal));

        Assert.Equal((0, "v0.10"), Close());

        var ledger = Read("docs/CURRENT-STATE.md").Replace("\r\n", "\n", StringComparison.Ordinal);
        Assert.Equal(Ledger + Other + "\n## v0.10 — The title (P0.2, TASK-0002)\n\nThe entry.\n", ledger);
        var roadmap = Read("docs/roadmap.md");
        Assert.Equal(2, roadmap.Split('\n').Count(line => line.Contains("TASK-0002", StringComparison.Ordinal)));
        Assert.DoesNotContain("v0.8", roadmap, StringComparison.Ordinal);
        Assert.Single(Read("docs/fr/ou-on-en-est.md").Split('\n'), line => line == "| La ligne | Faite |");
    }

    [Fact]
    public void A_Row_Of_The_Plan_Goes_Into_The_List_Of_The_Done_Rows()
    {
        // The rows have the form of the real files, with double quotes.
        Write("data/packages-b.js", "module.exports=[{\"id\":\"B1\",\"rows\":[[\"B1.1\",\"A row\",\"source\",[],\"\",\"files\",\"done\",\"keep\"]]}];");
        Write("data/packages-s.js", "module.exports=[];");

        Assert.Equal(0, Close("B1.1").Exit);

        Assert.Contains("\"B1.1\"", Read("data/done.json"), StringComparison.Ordinal);
        Assert.Contains("| B1.1 | A row. Done at v0.8 (TASK-0002). | 1 |", Read("docs/roadmap.md"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_Missing_Place_Changes_No_File()
    {
        // The task file is the last place that the tool reads.
        Write("tasks/TASK-0002-a-row.md", "---\nstatus: Active\n---\n");
        var before = (Read("docs/CURRENT-STATE.md"), Read("docs/roadmap.md"), Read("docs/fr/ou-on-en-est.md"));

        var (exit, output) = Close();

        Assert.Equal(1, exit);
        Assert.Contains("Outcome", output, StringComparison.Ordinal);
        Assert.Equal(before, (Read("docs/CURRENT-STATE.md"), Read("docs/roadmap.md"), Read("docs/fr/ou-on-en-est.md")));
    }
}
