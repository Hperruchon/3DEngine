using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Design.Tests.Governance;

namespace Design.Tests.Pipeline;

// ADR-0289 (TASK-0640, TASK-0642): the tool of the lanes, eng/lane/lane.js, and the data of the rows, docs/design/lane/. Each test
// has its own folder of locks, its own rows, its own worktrees and its own time, so it reads no lock of a real session. Only the
// tests of the last part read the real rows.
public sealed class LaneToolTests : IDisposable
{
    private const long Minute = 60_000;
    private const long Start = 1_800_000_000_000;

    private static readonly string[] Lanes = ["B", "S", "B2", "S2"];

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"lanes-{Guid.NewGuid():N}");

    private string Locks => Path.Combine(_root, "locks");

    // The rows and done.json of the worktree, and done.json of main.
    private string Data => Path.Combine(_root, "data");

    private string Main => Path.Combine(_root, "main");

    // Lane B: B1.1 and B1.2 share the files D and U with lane S, and B1.3 needs the stop row S3.12. B2.1 needs B1.1, P0.286 runs
    // alone, and B2.9 is a stop row. Lane S: a stop row, one row with the files D and R, one with U, one with R, and S4.1 with U needs B2.9.
    public LaneToolTests()
    {
        foreach (var folder in (string[])[Locks, Data, Main, .. Lanes.Select(lane => Path.Combine(_root, lane))])
            Directory.CreateDirectory(folder);
        WriteRows(Data);
    }

    public void Dispose()
    {
        // Git writes its files as read-only, and Windows does not delete such a file.
        foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(_root, recursive: true);
    }

    private static void WriteRows(string folder)
    {
        File.WriteAllText(Path.Combine(folder, "packages-b.js"), Rows(
            Block("B1", Row("B1.1", "", "D"), Row("B1.2", "", "U"), Row("B1.3", "'S3.12'", "")),
            Block("B2", Row("B2.1", "'B1.1'", "R"), Row("P0.286", "'B2.1'", ""), Row("B2.9", "'P0.286'", "", "BOXES STOP 1. Box"))));
        File.WriteAllText(Path.Combine(folder, "packages-s.js"), Rows(
            Block("S3", Row("S3.12", "", "", "MACHINES STOP 1. Carriage"), Row("S3.13", "", "DR"), Row("S3.14", "", "U"), Row("S3.15", "", "R")),
            Block("S4", Row("S4.1", "'B2.9'", "U"))));
    }

    private static string Row(string id, string needs, string letters, string name = "A row")
        => $"['{id}','{name}','source',[{needs}],'{letters}','files','done when','keep']";

    private static string Block(string id, params string[] rows) => $"{{id:'{id}',sheet:'a sheet',rows:[{string.Join(',', rows)}]}}";

    private static string Rows(params string[] blocks) => $"module.exports=[{string.Join(',', blocks)}];";

    private static Process Run(string program, IEnumerable<string> arguments, Action<ProcessStartInfo>? change = null)
    {
        var start = new ProcessStartInfo(program) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        change?.Invoke(start);
        return Process.Start(start)!;
    }

    // A command for a lane runs in the worktree of this lane. The sessions of lane S are "s" and "s2" when no lane is named.
    private Process Begin(string script, long time, string data, params string[] arguments)
        => BeginIn(Path.Combine(_root, arguments.FirstOrDefault(argument => Lanes.Contains(argument)) ?? (arguments.Any(argument => argument is "s" or "s2") ? "S" : "B")), script, time, data, arguments);

    private Process BeginIn(string worktree, string script, long time, string data, params string[] arguments)
        => Run("node", [script, .. arguments], start =>
        {
            start.Environment["LANE_DIR"] = Locks;
            start.Environment["LANE_DATA"] = data;
            start.Environment["LANE_MAIN"] = data == Data ? Main : data;
            start.Environment["LANE_FOLDER"] = worktree;
            start.Environment["LANE_NOW"] = time.ToString(CultureInfo.InvariantCulture);
        });

    private static (int Exit, string Output) End(Process process)
    {
        using (process)
        {
            var error = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return (process.ExitCode, (output + error.Result).Trim());
        }
    }

    private static string Tool(string name) => RepositoryFiles.Path("eng", "lane", name);

    private (int Exit, string Output) Lane(long time, params string[] arguments) => End(Begin(Tool("lane.js"), time, Data, arguments));

    private string Accepted(long time, params string[] arguments)
    {
        var (exit, output) = Lane(time, arguments);
        Assert.True(exit == 0, $"{string.Join(' ', arguments)} gave {exit}: {output}");
        return output;
    }

    private void Refused(string message, long time, params string[] arguments)
    {
        var (exit, output) = Lane(time, arguments);
        Assert.True(exit == 1, $"{string.Join(' ', arguments)} gave {exit}: {output}");
        Assert.Contains(message, output, StringComparison.Ordinal);
    }

    private string Next(string lane, long time = Start) => Accepted(time, "next", lane).Split('\n').First(line => line.Contains(" | ", StringComparison.Ordinal)).Split(' ')[0];

    private static void WriteDone(string folder, string[] rows) => File.WriteAllText(Path.Combine(folder, "done.json"), JsonSerializer.Serialize(rows));

    // The rows that are Done on main, and in the worktree that took main.
    private void Done(params string[] rows)
    {
        WriteDone(Main, rows);
        WriteDone(Data, rows);
    }

    private void Lock(string name, string text) => File.WriteAllText(Path.Combine(Locks, name), text);

    // ---- The locks

    [Fact]
    public void A_Live_Lane_Refuses_A_Second_Session_And_A_Dead_One_Changes_Its_Session()
    {
        var first = Accepted(Start, "take", "B");
        Assert.Matches(@"^\d{9}$", first);
        Refused("It is alive. If \"due\" or \"take\" gave you this number, the lock is yours", Start + 44 * Minute, "take", "B");
        Accepted(Start + 44 * Minute, "mine", "B", first);

        // "mine" wrote the time again, so the lock is alive 45 minutes more.
        Refused("It is alive", Start + 88 * Minute, "take", "B");
        var second = Accepted(Start + 90 * Minute, "take", "B");
        Refused("is not yours", Start + 91 * Minute, "mine", "B", first);
        Accepted(Start + 91 * Minute, "mine", "B", second);
    }

    // The session paused in its wait for the pipeline. Its lane is still its own, and the other lane merges now.
    [Fact]
    public void A_Session_That_Lost_The_Lock_Of_The_Merge_Keeps_Its_Lane_And_Does_Not_Merge()
    {
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "lock", "merge", "b");
        Accepted(Start + 66 * Minute, "take", "S", "s");
        Accepted(Start + 66 * Minute, "lock", "merge", "s");
        Assert.Equal("yours: B", Accepted(Start + 75 * Minute, "mine", "B", "b"));
        Refused("Do not merge and do not push main. Take it again: lock merge b", Start + 75 * Minute, "mine", "merge", "b");
        Accepted(Start + 80 * Minute, "give", "merge", "s");
        Accepted(Start + 80 * Minute, "lock", "merge", "b");
        Assert.Equal("yours: B, merge", Accepted(Start + 80 * Minute, "mine", "merge", "b"));
    }

    [Theory]
    [InlineData("take", 1)]
    [InlineData("due", 2)]
    public void One_Of_Many_Sessions_That_Take_A_Free_Lane_At_The_Same_Time_Gets_It(string command, int refused)
    {
        var results = Enumerable.Range(0, 8).Select(_ => Begin(Tool("lane.js"), Start, Data, command, "B")).ToArray().Select(End).ToArray();
        var winner = Assert.Single(results, result => result.Exit == 0);
        Assert.Equal(7, results.Count(result => result.Exit == refused));
        Accepted(Start, "mine", "B", winner.Output);
    }

    // ---- The next row

    // A row is Done in its branch before the merge. The rows that need it wait for main, also when its branch is left.
    [Fact]
    public void A_Row_Waits_Until_Its_Needs_Are_On_Main()
    {
        Done("B1.2");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "B1.1");
        Accepted(Start, "done", "B1.1");
        var (exit, output) = Lane(Start, "next", "B");
        Assert.Equal(2, exit);
        Assert.Contains("B2.1: it needs B1.1", output, StringComparison.Ordinal);
        Refused("it needs B1.1", Start, "start", "B", "b", "B2.1");
        Refused("done.json of origin/main does not hold the row B1.1", Start, "merged", "B", "b", "B1.1");

        // The branch is left, then it continues: it takes its shared files again.
        Accepted(Start, "leave", "B", "b", "B1.1", "the-branch");
        Refused("it needs B1.1", Start, "start", "B", "b", "B2.1");
        Accepted(Start, "start", "B", "b", "B1.1");

        WriteDone(Main, ["B1.1", "B1.2"]);
        Accepted(Start, "merged", "B", "b", "B1.1");
        Refused("does not have the row B1.1 open", Start, "merged", "B", "b", "B1.1");
        Assert.Equal("B2.1", Next("B"));
    }

    [Theory]
    [InlineData("<<<<<<< HEAD\n[\"B1.1\"]")]
    [InlineData("{}")]
    [InlineData("null")]
    public void A_List_Of_Done_Rows_That_Is_Not_Good_Stops_The_Tool_And_Stays(string text)
    {
        File.WriteAllText(Path.Combine(Data, "done.json"), text);
        Refused("done.json does not", Start, "next", "B");
        Refused("done.json does not", Start, "done", "B1.2");
        Assert.Equal(text, File.ReadAllText(Path.Combine(Data, "done.json")));
    }

    // ---- The scheduled task

    // A file that is not good must not close the lane for ever.
    [Theory]
    [InlineData("waiting-B.json", "")]
    [InlineData("waiting-B.json", "null")]
    [InlineData("waiting-B.json", "{}")]
    [InlineData("visits.json", "{}")]
    public void A_File_That_Is_Not_Good_Does_Not_Close_A_Lane_That_Waits(string name, string text)
    {
        Lock("waiting-B.json", $"{{\"time\":{Start},\"reason\":\"x\"}}");
        Lock(name, text);
        Accepted(Start, "due", "B");
        Assert.False(File.Exists(Path.Combine(Locks, "waiting-B.json")));
    }

    // ---- The real rows
}
