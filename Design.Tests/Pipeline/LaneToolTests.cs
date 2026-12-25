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
    private const long Hour = 60 * Minute;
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

    private (int Exit, string Output) LaneIn(string folder, params string[] arguments) => End(BeginIn(Path.Combine(_root, folder), Tool("lane.js"), Start, Data, arguments));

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

    // The task of the lane gets no session, and the text says why.
    private void NoSession(string message, long time, string lane)
    {
        var (exit, output) = Lane(time, "due", lane);
        Assert.True(exit == 2, $"due {lane} gave {exit}: {output}");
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

    [Theory]
    [InlineData("merge")]
    [InlineData("review")]
    [InlineData("plan")]
    public void Another_Lock_Belongs_To_One_Session_That_Holds_A_Lane(string name)
    {
        Refused("Take a lane first", Start, "lock", name, "b");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "lock", name, "b");
        Refused("It is alive", Start, "lock", name, "s");
        Accepted(Start, "mine", name, "b");
        Refused("is not yours", Start, "mine", name, "s");

        // The other lane writes its own time only.
        Accepted(Start, "mine", "S", "s");
        Accepted(Start, "mine", name, "b");
        Assert.Contains("You do not hold the lock", Accepted(Start, "give", name, "s"), StringComparison.Ordinal);
        Refused("is not yours", Start, "give", "B", "s");
        Assert.Equal($"yours: B, {name}", Accepted(Start, "mine", "B", "b"));

        // The time of the lane is also the time of this lock: a session that waits for the pipeline keeps the two.
        Accepted(Start + 30 * Minute, "mine", "B", "b");
        Refused("It is alive", Start + 60 * Minute, "lock", name, "s");
        Accepted(Start + 60 * Minute, "mine", name, "b");
        Refused("It is alive", Start + 100 * Minute, "lock", name, "s");
        Accepted(Start + 100 * Minute, "give", name, "b");
        Accepted(Start + 100 * Minute, "lock", name, "s");

        // A session that lost its lane cannot keep this lock.
        Accepted(Start + 200 * Minute, "take", "S", "s2");
        Refused("Your lane is not yours any more", Start + 200 * Minute, "mine", name, "s");
        Accepted(Start + 200 * Minute, "lock", name, "s2");
        Refused("The lock must be", Start + 200 * Minute, "lock", "other", "s2");
        Refused("For merge, review or plan: lock <name> <session>", Start, "take", name, "b");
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

    // The folder "mutex" exists while a program reads and changes the locks. A program that crashed left it: its time is far from now.
    [Theory]
    [InlineData(-1)]
    [InlineData(60)]
    public void A_Command_Waits_While_Another_Program_Changes_The_Locks(int minutes)
    {
        var mutex = Directory.CreateDirectory(Path.Combine(Locks, "mutex")).FullName;
        var command = Begin(Tool("lane.js"), Start, Data, "take", "B", "b");
        Assert.False(command.WaitForExit(1000));
        Assert.False(File.Exists(Path.Combine(Locks, "lane-B.json")));
        Directory.Delete(mutex);
        Assert.Equal(0, End(command).Exit);

        Directory.CreateDirectory(mutex);
        File.WriteAllText(Path.Combine(mutex, "a file"), "");
        Directory.SetLastWriteTimeUtc(mutex, DateTime.UtcNow.AddMinutes(minutes));
        Accepted(Start, "mine", "B", "b");
        Assert.False(Directory.Exists(mutex));
    }

    [Fact]
    public void A_Lock_File_That_Does_Not_Parse_Is_A_Dead_Lock()
    {
        Lock("lane-B.json", "");
        var session = Accepted(Start, "take", "B");
        Accepted(Start, "mine", "B", session);
    }

    // The clock of the PC went back: the time of the lock is later than now.
    [Fact]
    public void A_Lock_That_Comes_From_Far_In_The_Future_Is_A_Dead_Lock()
    {
        Accepted(Start + 44 * Minute, "take", "B", "later");
        Refused("It is alive", Start, "take", "B", "b");
        Accepted(Start + 46 * Minute, "take", "S", "later");
        Accepted(Start, "take", "S", "s");
    }

    // Two sessions in one folder change the same files, and no lock sees it.
    [Fact]
    public void A_Lane_Works_In_Its_Own_Worktree_Only()
    {
        // A refused command does not bind the lane to a wrong folder.
        Assert.Equal(1, LaneIn("data", "mine", "B", "b").Exit);
        Accepted(Start, "take", "B", "b");
        foreach (var command in (string[][])[["take", "B", "b"], ["mine", "B", "b"], ["start", "B", "b", "B1.1"]])
        {
            var (exit, output) = LaneIn("data", command);
            Assert.Equal(1, exit);
            Assert.Contains($"Lane B works in {Path.Combine(_root, "B")}", output, StringComparison.Ordinal);
        }

        foreach (var command in (string[])["due", "take"])
            Assert.Contains("This folder is the worktree of lane B", LaneIn("B", command, "S").Output, StringComparison.Ordinal);

        foreach (var lane in (string[])["B2", "S2"])
            Assert.Contains("This folder is the worktree of lane B", LaneIn("B", "take", lane).Output, StringComparison.Ordinal);

        // A lane whose worktree does not exist any more takes the folder of its next session.
        Directory.Delete(Path.Combine(_root, "B"));
        Assert.Equal(0, LaneIn("data", "take", "B", "b").Exit);
        Assert.Contains($"lane B works in {Data}", Accepted(Start, "status"), StringComparison.Ordinal);
    }

    // Another session took the lane in a wrong worktree. The scheduled task names the right one, and nobody corrects a file by hand.
    [Fact]
    public void The_Scheduled_Task_Brings_A_Lane_Back_To_Its_Worktree()
    {
        Assert.Equal(0, LaneIn("data", "take", "B", "b").Exit);
        Assert.Equal(2, LaneIn("B", "due", "B").Exit);
        Assert.Equal(0, LaneIn("data", "give", "B", "b").Exit);
        Assert.Equal(1, LaneIn("B", "take", "B", "b").Exit);
        var session = Accepted(Start, "due", "B");
        Accepted(Start, "mine", "B", session);

        Lock("folders.json", "{");
        Accepted(Start, "mine", "B", session);
        Accepted(Start, "take", "S", "s");
        Assert.Contains($"lane S works in {Path.Combine(_root, "S")}", Accepted(Start, "status"), StringComparison.Ordinal);
    }

    // With no variable of a test: the two worktrees of one clone share the locks and the rows on main.
    [Fact]
    public void Two_Worktrees_Of_One_Clone_See_The_Same_Locks_And_The_Same_Main()
    {
        string first = Path.Combine(_root, "clone"), second = Path.Combine(_root, "second"), third = Path.Combine(_root, "third");
        string In(string folder, int expected, string program, params string[] arguments)
        {
            var (exit, output) = End(Run(program, arguments, start => start.WorkingDirectory = folder));
            Assert.True(exit == expected, $"{program} {string.Join(' ', arguments)} gave {exit}: {output}");
            return output;
        }

        string LaneOf(string folder, int expected, params string[] arguments) => In(folder, expected, "node", [Path.Combine("eng", "lane", "lane.js"), .. arguments]);
        void Commit(string folder)
        {
            In(folder, 0, "git", "add", "-A");
            In(folder, 0, "git", "-c", "user.name=a", "-c", "user.email=a@b", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "a");
        }

        var rows = Directory.CreateDirectory(Path.Combine(first, "docs", "design", "lane")).FullName;
        var tool = Directory.CreateDirectory(Path.Combine(first, "eng", "lane")).FullName;
        foreach (var file in (string[])["lane.js", "store.js"])
            File.Copy(Tool(file), Path.Combine(tool, file));
        WriteRows(rows);
        WriteDone(rows, []);
        In(first, 0, "git", "init", "-q");
        Commit(first);
        In(first, 0, "git", "update-ref", "refs/remotes/origin/main", "HEAD");
        In(first, 0, "git", "worktree", "add", "-q", "--detach", second);

        LaneOf(first, 0, "take", "B", "b");
        Assert.Contains("B: session b", LaneOf(second, 0, "status"), StringComparison.Ordinal);
        Assert.Contains("Lane B works in", LaneOf(second, 1, "take", "B", "b"), StringComparison.Ordinal);
        LaneOf(second, 0, "take", "S", "s");

        // The row is Done in the branch, then on main. The other worktree is older, and it does not get the row again.
        LaneOf(first, 0, "start", "B", "b", "B1.1");
        LaneOf(first, 0, "done", "B1.1");
        LaneOf(first, 1, "merged", "B", "b", "B1.1");
        Commit(first);
        In(first, 0, "git", "update-ref", "refs/remotes/origin/main", "HEAD");
        LaneOf(first, 0, "merged", "B", "b", "B1.1");
        Assert.StartsWith("B1.2 | ", LaneOf(second, 0, "next", "B"), StringComparison.Ordinal);

        // Main changes the rows. The branch that changes them goes on, and the other worktree takes main first.
        File.AppendAllText(Path.Combine(rows, "packages-s.js"), "\n");
        Commit(first);
        LaneOf(first, 0, "next", "B");
        In(first, 0, "git", "update-ref", "refs/remotes/origin/main", "HEAD");
        foreach (var command in (string[][])[["next", "S"], ["start", "S", "s", "S3.12"], ["wait", "S", "s", "reason"]])
            Assert.Contains("the rows or the tool changed on main", LaneOf(second, 1, command), StringComparison.Ordinal);
        LaneOf(second, 0, "give", "S", "s");
        var time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
        File.WriteAllText(Path.Combine(first, ".git", "lanes", "waiting-S.json"), $"{{\"time\":{time},\"reason\":\"x\",\"except\":[\"S3.12\",\"S3.13\",\"S3.14\",\"S3.15\"]}}");
        LaneOf(second, 0, "due", "S");

        // The same is true when the tool changes on main: an old tool does not know each lane.
        In(second, 0, "git", "checkout", "-q", "--detach", "origin/main");
        LaneOf(second, 0, "next", "S");
        File.AppendAllText(Path.Combine(tool, "lane.js"), "\n");
        Commit(first);
        In(first, 0, "git", "update-ref", "refs/remotes/origin/main", "HEAD");
        Assert.Contains("the rows or the tool changed on main", LaneOf(second, 1, "next", "S"), StringComparison.Ordinal);

        // Git does not list a worktree whose link is lost, also when its folder stays. The lane can then move.
        File.Delete(Path.Combine(second, ".git"));
        In(first, 0, "git", "worktree", "prune");
        In(first, 0, "git", "worktree", "add", "-q", "--detach", third);
        LaneOf(third, 2, "due", "S");
        File.Delete(Path.Combine(first, ".git", "lanes", "lane-S.json"));
        LaneOf(third, 0, "take", "S", "s");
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

    // The other worktree, or an older branch, does not hold the work of the row before it takes main.
    [Fact]
    public void A_Worktree_That_Is_Older_Than_Main_Takes_Main_First()
    {
        Accepted(Start, "take", "B", "b");
        WriteDone(Main, ["B1.1"]);
        Assert.Equal("B1.2", Next("B"));
        Refused("is Done", Start, "start", "B", "b", "B1.1");
        Refused("Take main first, or start a new branch from origin/main: the row B2.1 needs B1.1", Start, "start", "B", "b", "B2.1");
        WriteDone(Main, ["B1.1", "B1.2"]);
        Refused("Take main first", Start, "next", "B");

        // A merge that is taken back leaves the list of main, so the row comes back.
        WriteDone(Main, []);
        Assert.Equal("B1.1", Next("B"));
    }

    [Theory]
    [InlineData("S3.12", "B1.3", "B")]
    [InlineData("B2.9", "S4.1", "S")]
    public void A_Row_That_Needs_A_Stop_Row_Waits_For_The_Visit_Of_The_Owner(string stop, string row, string lane)
    {
        string[] others = ["B1.1", "B1.2", "B2.1", "P0.286", "S3.13", "S3.14", "S3.15"];
        Done(others);
        Refused("is not on main", Start, "visit", stop, "2027-01-01", "ok");
        Done([.. others, stop]);
        Accepted(Start, "take", lane, "x");
        Refused("it waits for the visit of the owner at " + stop, Start, "start", lane, "x", row);
        Refused("is not a stop. The stops are B2.9, S3.12", Start, "visit", "B1.1", "2027-01-01", "ok");
        Accepted(Start, "visit", stop, "2027-01-01", "the", "words");
        Accepted(Start, "start", lane, "x", row);
    }

    [Fact]
    public void An_Open_Row_Is_Not_The_Next_One_And_It_Holds_Its_Shared_Files_Until_The_Merge()
    {
        Done("S3.12");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "start", "B", "b", "B1.1");
        Assert.Equal("B1.2", Next("B"));
        Assert.Contains("S3.13: lane B holds the shared files D (B1.1)", Accepted(Start, "next", "S"), StringComparison.Ordinal);
        Refused("holds the shared files D", Start, "start", "S", "s", "S3.13");

        // A second open row keeps the files of the first one, and a dead session keeps the files of its branches.
        Accepted(Start, "start", "B", "b", "B1.2");
        Assert.Equal("S3.15", Next("S", Start + 2 * Hour));
        Done("S3.12", "B1.1");
        Accepted(Start, "merged", "B", "b", "B1.1");
        Assert.Equal("S3.13", Next("S"));
        Refused("holds the shared files U", Start, "start", "S", "s", "S3.14");
        Accepted(Start, "leave", "B", "b", "B1.2", "none");
        Accepted(Start, "give", "B", "b");
        Accepted(Start, "start", "S", "s", "S3.14");
    }

    // A lane cuts a row and adds a number. The other worktree does not have this row in its plan yet.
    [Fact]
    public void An_Open_Row_That_This_Worktree_Does_Not_Know_Holds_Its_Shared_Files()
    {
        Done("S3.12");
        Lock("open-B.json", "[{\"id\":\"B1.99\",\"letters\":[\"D\"],\"block\":\"B1\"}]");
        Assert.Contains("S3.13: lane B holds the shared files D (B1.99)", Accepted(Start, "next", "S"), StringComparison.Ordinal);
        Assert.Equal("S3.14", Next("S"));
    }

    [Fact]
    public void A_Repair_That_Is_Not_In_The_Plan_Holds_The_Shared_Files_That_It_Names()
    {
        Done("S3.12");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "take", "S", "s");
        Refused("Unknown row: B1.99", Start, "start", "B", "b", "B1.99");
        Refused("capital letters", Start, "start", "B", "b", "P0.290", "d");
        Refused("capital letters", Start, "start", "B", "b", "P0.290", "D", "now");
        Refused("Give no letters", Start, "start", "B", "b", "B1.1", "D");
        Refused("Unknown row: P0.290", Start, "done", "P0.290");
        Accepted(Start, "start", "B", "b", "P0.290", "D");
        Refused("holds the shared files D (P0.290)", Start, "start", "S", "s", "S3.13");
        Refused("holds the shared files D (P0.290)", Start, "start", "S", "s", "P0.500", "D");
        Accepted(Start, "start", "S", "s", "P0.500");
        Accepted(Start, "merged", "B", "b", "P0.290");
        Accepted(Start, "give", "B", "b");
        Accepted(Start, "start", "S", "s", "S3.13");
    }

    // No row merges while main is red, so a repair of main must not wait for the files of a row.
    [Fact]
    public void A_Repair_Of_A_Red_Main_Waits_For_No_Row()
    {
        Done("B1.2", "S3.12");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "start", "B", "b", "B1.1");
        Accepted(Start, "start", "S", "s", "S3.14");
        Refused("holds the shared files", Start, "start", "S", "s", "P0.500", "DU");
        Accepted(Start, "start", "S", "s", "P0.500", "DU", "main");
        Refused("P0.500 repairs main already. Continue your own row", Start, "start", "B", "b", "P0.290", "main");
        Refused("P0.500 repairs main already", Start, "start", "S", "s", "P0.502", "main");

        // The other lane is dead, so this lane repairs main.
        Accepted(Start + Hour, "take", "B", "b");
        Accepted(Start + Hour, "start", "B", "b", "P0.290", "main");
        Accepted(Start + Hour, "merged", "B", "b", "P0.290");

        Lock("open-B.json", "[{\"id\":\"P0.286\",\"letters\":[\"D\"],\"block\":\"B2\"}]");
        Lock("open-S.json", "[]");
        Refused("P0.286 runs alone", Start, "start", "S", "s", "P0.501", "D");
        Accepted(Start, "start", "S", "s", "P0.501", "D", "main");
    }

    [Fact]
    public void The_Letter_Of_The_Rules_Holds_Nothing()
    {
        Done("B1.1", "S3.12", "S3.13", "S3.14");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "B2.1");
        Assert.Equal("S3.15", Next("S"));
    }

    [Fact]
    public void The_Boxes_Go_First_When_The_Two_Lanes_Want_The_Same_Files()
    {
        Done("S3.12");
        Assert.Equal("S3.13", Next("S"));
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "take", "S", "s");
        Assert.Contains("S3.13: the boxes go first: B1.1 takes the shared files D", Accepted(Start, "next", "S"), StringComparison.Ordinal);
        Refused("the boxes go first", Start, "start", "S", "s", "S3.13");
        Assert.Equal("S3.14", Next("S"));
    }

    [Fact]
    public void The_Row_That_Changes_Each_File_Runs_Alone()
    {
        Done("B1.1", "B1.2", "B1.3", "S3.12");
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "S", "s", "S3.13");

        // The needs of P0.286 are on main. The worktree does not hold them yet, and no other row starts before it all the same.
        WriteDone(Main, ["B1.1", "B1.2", "B1.3", "B2.1", "S3.12"]);
        Refused("P0.286 is next, and it runs alone", Start, "start", "S", "s", "S3.14");
        Refused("it runs alone, and these rows are open: S3.13", Start, "start", "B", "b", "P0.286");
        Accepted(Start, "start", "S", "s", "P0.500");
        Accepted(Start, "merged", "S", "s", "P0.500");
        Done("B1.1", "B1.2", "B1.3", "B2.1", "S3.12", "S3.13");
        Accepted(Start, "merged", "S", "s", "S3.13");
        Accepted(Start, "start", "B", "b", "P0.286");
        Refused("P0.286 runs alone", Start, "start", "S", "s", "S3.14");
        Refused("P0.286 runs alone", Start, "start", "S", "s", "P0.501");
        Accepted(Start, "leave", "B", "b", "P0.286", "none");
        Assert.Contains("P0.286 is next", Lane(Start, "next", "S").Output, StringComparison.Ordinal);
        Accepted(Start, "park", "P0.286", "two", "failures");
        Accepted(Start, "start", "S", "s", "S3.14");
    }

    // The phone is not there, so the session looks for the row after it.
    [Fact]
    public void A_Row_That_The_Session_Cannot_Take_Does_Not_Hide_The_Row_After_It()
    {
        Done("S3.12");
        Accepted(Start, "take", "S", "s");
        Assert.Equal("S3.13", Next("S"));
        var output = Accepted(Start, "next", "S", "except", "S3.13");
        Assert.StartsWith("S3.14 | ", output, StringComparison.Ordinal);
        Assert.Contains("S3.13: you cannot take it now", output, StringComparison.Ordinal);
        Refused("next S except S3.13,S3.14", Start, "wait", "S", "s", "except", "S3.13", "no", "phone");
        Assert.Equal(2, Lane(Start, "next", "S", "except", "S3.13,S3.14,S3.15").Exit);
        Refused("Unknown row: NO", Start, "next", "S", "except", "S3.13,NO");
    }

    // The work is good, and the pipeline has no runner: the branch waits. The other lane does not make the row again.
    [Fact]
    public void A_Row_Whose_Work_Waits_In_A_Branch_Stays_In_Its_Lane()
    {
        string[] own = ["S3.12", "S3.13", "S3.14", "S3.15", "S4.1"];
        Done(own);
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "start", "B", "b", "B1.1");
        Refused("the branch that holds the work, or \"none\"", Start, "leave", "B", "b", "B1.1");
        Accepted(Start, "leave", "B", "b", "B1.1", "b1-1-lid");
        Assert.Contains("left by lane B: B1.1, in the branch b1-1-lid", Accepted(Start, "status"), StringComparison.Ordinal);
        Assert.Contains("its work waits in the branch b1-1-lid: continue it", Accepted(Start, "next", "B"), StringComparison.Ordinal);
        Assert.Equal("B1.2", Next("S"));
        Refused("lane B left it in the branch b1-1-lid", Start, "start", "S", "s", "B1.1");

        Accepted(Start, "start", "B", "b", "B1.1");
        Done([.. own, "B1.1"]);
        Accepted(Start, "merged", "B", "b", "B1.1");
        Assert.DoesNotContain("left by", Accepted(Start, "status"), StringComparison.Ordinal);

        Accepted(Start, "start", "B", "b", "B1.2");
        Accepted(Start, "leave", "B", "b", "B1.2", "b1-2");
        Accepted(Start, "start", "B", "b", "B1.2");
        Accepted(Start, "leave", "B", "b", "B1.2", "none");
        Assert.Equal("B1.2", Next("S"));
    }

    // A row that failed is parked in the folder of the locks: a new branch and the other lane see it at once.
    [Fact]
    public void A_Parked_Row_Is_Not_The_Next_One()
    {
        File.WriteAllText(Path.Combine(Data, "parked-rows.json"), "{\"B1.1\":\"it waits for the key\"}");
        Assert.Contains("B1.1: it is parked: it waits for the key", Accepted(Start, "next", "B"), StringComparison.Ordinal);
        Assert.Equal("B1.2", Next("B"));
        Accepted(Start, "park", "B1.2", "two", "failures");
        Assert.Contains("parked: B1.2, two failures", Accepted(Start, "status"), StringComparison.Ordinal);
        Assert.Contains("B1.2: it is parked: two failures", Lane(Start, "next", "B").Output, StringComparison.Ordinal);
        Assert.Equal("{\"B1.1\":\"it waits for the key\"}", File.ReadAllText(Path.Combine(Data, "parked-rows.json")));
        Accepted(Start, "unpark", "B1.2");
        Accepted(Start, "unpark", "B1.1");
        Assert.Equal("B1.1", Next("B"));
        Refused("is not parked", Start, "unpark", "B1.1");
    }

    // The owner, 2026-12-25: no work far in advance. The answers of a block (a row ".0") wait until the block is one of the first
    // four of its list that still have work. A parked row is no work, and other rows of a far block do not wait.
    [Fact]
    public void The_Answers_Of_A_Far_Block_Wait()
    {
        File.WriteAllText(Path.Combine(Data, "packages-b.js"), Rows(
            Block("B1", Row("B1.1", "", "D"), Row("B1.2", "", "D")), Block("B2", Row("B2.1", "", "D")), Block("B3", Row("B3.1", "", "D")),
            Block("B4", Row("B4.1", "", "D")), Block("B5", Row("B5.0", "", ""), Row("B5.1", "", "D")), Block("B6", Row("B6.0", "", ""), Row("B6.1", "", ""))));
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "start", "S", "s", "S3.13");
        var output = Accepted(Start, "next", "B");
        Assert.Contains("B5.0: its block is too far: only the answers of B1, B2, B3, B4 are written now", output, StringComparison.Ordinal);
        Assert.Equal("B6.1", Next("B"));
        Accepted(Start, "take", "B", "b");
        Refused("too far", Start, "start", "B", "b", "B6.0");

        Done("B1.1");
        Refused("too far", Start, "start", "B", "b", "B5.0");
        Accepted(Start, "park", "B1.2", "it", "failed");
        Assert.Equal("B5.0", Next("B"));
        Refused("too far", Start, "start", "B", "b", "B6.0");
        Accepted(Start, "start", "B", "b", "B5.0");
    }

    // The owner, 2026-12-25: some far answers fill an empty place, B7.0 with no end and the others until his weekly reset. Each other
    // free row goes first, and a far answer that he did not name still waits.
    [Fact]
    public void The_Far_Answers_That_The_Owner_Freed_Fill_An_Empty_Place()
    {
        var end = new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
        File.WriteAllText(Path.Combine(Data, "packages-b.js"), Rows(
            Block("B1", Row("B1.1", "", "D")), Block("B2", Row("B2.1", "", "D")), Block("B3", Row("B3.1", "", "D")), Block("B4", Row("B4.1", "", "D")),
            Block("B6", Row("B6.0", "", ""), Row("B6.1", "", "D")), Block("B7", Row("B7.0", "", "")), Block("B9", Row("B9.0", "", "")),
            Block("B10", Row("B10.1", "", ""))));
        Accepted(end - 1, "take", "S", "s");
        Accepted(end - 1, "start", "S", "s", "S3.13");
        Accepted(end - 1, "take", "B", "b");
        Assert.Equal("B10.1", Next("B", end - 1));
        Done("B10.1");
        Assert.Equal("B7.0", Next("B", end - 1));
        Refused("too far", end - 1, "start", "B", "b", "B6.0");
        Refused("too far", end, "start", "B", "b", "B9.0");
        Accepted(end - 1, "start", "B", "b", "B9.0");
        Accepted(end, "start", "B", "b", "B7.0");
    }

    // Blocks whose work waits for a parked row or for the owner do not keep the four places. Answers that another block needs, and
    // answers that already wait in a branch, are free.
    [Fact]
    public void The_Answers_Of_A_Far_Block_Do_Not_Wait_For_Work_That_Cannot_Come()
    {
        File.WriteAllText(Path.Combine(Data, "packages-b.js"), Rows(
            Block("B1", Row("B1.1", "", "D"), Row("B1.2", "'B1.1'", "D")), Block("B2", Row("B2.1", "'S3.12'", "D")), Block("B3", Row("B3.1", "'B1.2'", "D")),
            Block("B4", Row("B4.1", "", "D")), Block("B5", Row("B5.1", "", "D")), Block("B6", Row("B6.1", "", "D")),
            Block("B7", Row("B7.1", "", "D")), Block("B8", Row("B8.0", "", ""), Row("B8.1", "'B8.0'", "D")),
            Block("B9", Row("B9.0", "", ""), Row("B9.1", "'B9.0'", "D")), Block("B10", Row("B10.1", "'B9.0'", "D"))));
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "B9.0");
        Refused("only the answers of B1, B3, B4, B5 are written now", Start, "start", "B", "b", "B8.0");

        Accepted(Start, "park", "B1.1", "it", "failed");
        Refused("only the answers of B4, B5, B6, B7 are written now", Start, "start", "B", "b", "B8.0");
        Done("B4.1");
        Accepted(Start, "start", "B", "b", "B8.0");
        Accepted(Start, "leave", "B", "b", "B8.0", "b8-0-answers");
        Accepted(Start, "unpark", "B1.1");
        Accepted(Start, "start", "B", "b", "B8.0");
    }

    [Fact]
    public void A_Lane_Takes_A_Row_Of_Another_Block_Of_The_Other_Lane_When_It_Has_None_Left()
    {
        string[] own = ["S3.12", "S3.13", "S3.14", "S3.15", "S4.1"];
        Accepted(Start, "take", "S", "s");
        Refused("belongs to the other list", Start, "start", "S", "s", "B1.1");
        Refused("Unknown row: NO", Start, "start", "S", "s", "NO");
        Done(own);
        Assert.Equal("B1.1", Next("S"));

        // B1.2 is open, so the block B1 is not for lane S, also when its row B1.3 is free.
        Done([.. own, "B1.1"]);
        Accepted(Start, "visit", "S3.12", "2027-01-01", "ok");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "B1.2");
        Assert.Equal("B2.1", Next("S"));
        Accepted(Start, "start", "S", "s", "B2.1");
        Refused("lane S has it open", Start, "start", "B", "b", "B2.1");
    }

    // The two lanes of one list take its rows in its order. Two rows of one block often change the same files, so the second lane
    // takes a row of another block first, and a row of the same block when no other one is free.
    [Fact]
    public void Two_Lanes_Of_One_List_Take_Two_Rows()
    {
        Done("B1.1", "S3.12");
        foreach (var (lane, session) in (ValueTuple<string, string>[])[("B", "b"), ("B2", "b2"), ("S", "s"), ("S2", "s2")])
            Accepted(Start, "take", lane, session);
        Accepted(Start, "start", "B", "b", "B1.2");
        Assert.Equal("B2.1", Next("B2"));
        Refused("lane B has it open", Start, "start", "B2", "b2", "B1.2");
        Accepted(Start, "start", "B2", "b2", "B2.1");
        Assert.Equal("S3.13", Next("S"));
        Accepted(Start, "start", "S", "s", "S3.13");
        Refused("lane B holds the shared files U (B1.2)", Start, "start", "S2", "s2", "S3.14");
        Assert.Equal("S3.15", Next("S2"));
        Accepted(Start, "start", "S2", "s2", "S3.15");
        Assert.Contains("lane S2, open rows: S3.15", Accepted(Start, "status"), StringComparison.Ordinal);

        // The files of a row are free after its merge, for each lane.
        Done("B1.1", "B1.2", "S3.12", "S3.15");
        Accepted(Start, "merged", "B", "b", "B1.2");
        Accepted(Start, "merged", "S2", "s2", "S3.15");
        Accepted(Start, "start", "S2", "s2", "S3.14");
    }

    // Each lane sees the row, the files, the repair and the folder of each of the three others.
    [Theory]
    [InlineData("S", "B")]
    [InlineData("S", "B2")]
    [InlineData("S", "S2")]
    [InlineData("B", "B2")]
    [InlineData("B", "S2")]
    [InlineData("B2", "S")]
    public void Each_Lane_Sees_What_Each_Other_Lane_Holds(string lane, string holder)
    {
        // P0.286 is the next row of each list.
        string[] rows = ["B1.1", "B1.2", "B1.3", "B2.1", "S3.12", "S3.13", "S3.14", "S3.15", "S4.1"];
        Done(rows);
        Accepted(Start, "take", lane, "x");
        Accepted(Start, "take", holder, "h");
        Accepted(Start, "start", holder, "h", "P0.290", "U");
        Refused($"lane {holder} has it open", Start, "start", lane, "x", "P0.290");
        Refused("it runs alone, and these rows are open: P0.290", Start, "start", lane, "x", "P0.286");
        Accepted(Start, "park", "P0.286", "two", "failures");
        Refused($"lane {holder} holds the shared files U (P0.290)", Start, "start", lane, "x", "P0.500", "U");
        Accepted(Start, "start", holder, "h", "P0.291", "main");
        Refused("P0.291 repairs main already", Start, "start", lane, "x", "P0.501", "main");
        Assert.Contains($"This folder is the worktree of lane {holder}", LaneIn(holder, "take", lane, "y").Output, StringComparison.Ordinal);
    }

    [Fact]
    public void The_Answer_Of_The_Owner_Ends_The_Wait_Of_Each_Lane()
    {
        Done("S3.12");
        foreach (var lane in Lanes)
            Lock($"waiting-{lane}.json", $"{{\"time\":{Start},\"reason\":\"x\",\"except\":[]}}");
        Accepted(Start, "visit", "S3.12", "2027-01-01", "ok");
        Assert.Empty(Directory.GetFiles(Locks, "waiting-*.json"));
    }

    // S3.14 and S4.1 are free. The other lane of the list has a row of the block S3 open, so S4.1 goes first.
    [Theory]
    [InlineData("S", "S2")]
    [InlineData("S2", "S")]
    public void A_Row_Of_A_Block_That_No_Other_Lane_Has_Open_Goes_First(string lane, string other)
    {
        Done("B2.9", "S3.12");
        Accepted(Start, "visit", "B2.9", "2027-01-01", "ok");
        Assert.Equal("S3.13", Next(lane));
        Accepted(Start, "take", other, "o");
        Accepted(Start, "start", other, "o", "S3.13");
        Assert.Equal("S4.1", Next(lane));
        Accepted(Start, "take", lane, "x");
        Accepted(Start, "start", lane, "x", "S3.14");
    }

    // B1.1 is the last row of the boxes. Lane B2 can never take it, so it helps the other list and does not wait.
    [Fact]
    public void A_Lane_Helps_The_Other_List_When_The_Last_Rows_Of_Its_List_Belong_To_Another_Lane()
    {
        Done("B1.2", "B1.3", "B2.1", "P0.286", "B2.9");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "take", "B2", "b2");
        Accepted(Start, "start", "B", "b", "B1.1");
        Assert.Equal("S3.12", Next("B2"));
        Accepted(Start, "leave", "B", "b", "B1.1", "b1-1-lid");
        Assert.Equal("S3.12", Next("B2"));
        Refused("is free", Start, "wait", "B2", "b2", "no", "row");
        Assert.Equal("B1.1", Next("B"));
    }

    // Each lane of the calculation leaves the shared files to a lane of the boxes that has no open row.
    [Fact]
    public void The_Boxes_Go_First_For_Each_Of_Their_Lanes()
    {
        Done("S3.12");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "P0.290");
        Accepted(Start, "take", "S2", "s2");
        Assert.Equal("S3.13", Next("S2"));
        Accepted(Start, "take", "B2", "b2");
        Refused("the boxes go first: B1.1", Start, "start", "S2", "s2", "S3.13");

        // Two lanes of the boxes take their next rows: B1.1 with the files D, then B1.2 with the files U.
        Accepted(Start, "merged", "B", "b", "P0.290");
        Refused("the boxes go first: B1.2 takes the shared files U", Start, "start", "S2", "s2", "S3.14");
        Assert.Equal("S3.15", Next("S2"));

        // Lane B2 has a row of the block B1 open, so lane B takes B2.1 first, and the files U are free.
        Done("B1.1", "S3.12");
        Accepted(Start, "visit", "S3.12", "2027-01-01", "ok");
        Accepted(Start, "start", "B2", "b2", "B1.3");
        Assert.Equal("B2.1", Next("B"));
        Accepted(Start, "start", "S2", "s2", "S3.14");
    }

    // The boxes have no row left. A lane of the boxes helps the calculation, and it does not go first there.
    [Fact]
    public void A_Lane_Of_The_Boxes_That_Helps_Does_Not_Go_First()
    {
        Done("B1.1", "B1.2", "B1.3", "B2.1", "P0.286", "B2.9", "S3.12");
        Accepted(Start, "visit", "B2.9", "2027-01-01", "ok");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "start", "S", "s", "S3.15");
        Assert.Equal("S4.1", Next("B"));
        Accepted(Start, "start", "S", "s", "S3.14");
    }

    [Fact]
    public void Done_Writes_One_Row_On_One_Line_In_The_Order_Of_The_Plan()
    {
        Done("S3.12", "B1.2");
        Accepted(Start, "done", "B1.1");
        Accepted(Start, "done", "B1.1");
        Assert.Equal("[\n  \"B1.1\",\n  \"B1.2\",\n  \"S3.12\"\n]\n", File.ReadAllText(Path.Combine(Data, "done.json")));
        Refused("Unknown row", Start, "done", "B9.9");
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

    [Fact]
    public void The_Scheduled_Task_Takes_A_Lane_That_Its_Session_Gave_Back()
    {
        var session = Accepted(Start, "due", "B");
        NoSession("a session holds lane B", Start + 44 * Minute, "B");
        Accepted(Start + 44 * Minute, "give", "B", session);
        Accepted(Start + 44 * Minute, "due", "B");
    }

    // A session can live after a sleep of the PC, and it changes files. A second session waits for its sign first.
    [Fact]
    public void The_Scheduled_Task_Takes_A_Dead_Lane_At_Its_Second_Look()
    {
        Accepted(Start, "take", "B", "b");
        NoSession("session b did not give lane B back", Start + 8 * Hour, "B");
        Accepted(Start + 8 * Hour + 10 * Minute, "mine", "B", "b");
        NoSession("a session holds lane B", Start + 8 * Hour + 30 * Minute, "B");

        NoSession("session b did not give lane B back", Start + 20 * Hour, "B");
        NoSession("session b did not give lane B back", Start + 20 * Hour + 19 * Minute, "B");

        // The PC slept again between two looks, so the session had no time to give its sign.
        NoSession("session b did not give lane B back", Start + 22 * Hour, "B");
        NoSession("session b did not give lane B back", Start + 22 * Hour + 15 * Minute, "B");
        Accepted(Start + 22 * Hour + 30 * Minute, "due", "B");
        Refused("is not yours", Start + 22 * Hour + 31 * Minute, "mine", "B", "b");

        Lock("lane-B.json", "{\"session\":\"b\",\"time\":1,\"seen\":\"x\"}");
        NoSession("session b did not give lane B back", Start, "B");
        Accepted(Start + 30 * Minute, "due", "B");
    }

    private void Wait(long time, string session, params string[] reason)
    {
        Accepted(time, ["wait", "S", session, .. reason]);
        Accepted(time, "give", "S", session);
    }

    // Lane S has no free row: it waits for the visit at S3.12, for the shared files of the other lane, and for B2.9.
    [Fact]
    public void A_Lane_That_Waits_Gets_One_Session_Each_24_Hours_Until_A_Row_Is_Free()
    {
        Done("S3.12", "S3.13", "S3.15");
        Accepted(Start, "take", "S", "s");
        Refused("The row S3.14 is free. Start it.", Start, "wait", "S", "s", "no", "row");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "B1.2");
        Refused("Missing argument: the reason", Start, "wait", "S", "s");
        Wait(Start, "s", "no", "row", "is", "free");
        NoSession("lane S waits. no row is free", Start + 23 * Hour, "S");

        // One look each 24 hours. A session that found nothing waits again, and a session that stopped has a next one.
        var look = Accepted(Start + 25 * Hour, "due", "S");
        Assert.DoesNotContain("lane S waits", Accepted(Start, "status"), StringComparison.Ordinal);
        Wait(Start + 25 * Hour, look, "no", "row");
        NoSession("lane S waits", Start + 48 * Hour, "S");

        // The clock was 90 days in advance when the lane wrote its file.
        Lock("waiting-S.json", $"{{\"time\":{Start + 90 * 24 * Hour},\"reason\":\"x\"}}");
        Accepted(Start + 48 * Hour, "give", "S", Accepted(Start + 48 * Hour, "due", "S"));

        // The other lane gives the files of the row back, so a row is free.
        Accepted(Start + 48 * Hour, "take", "S", "s");
        Wait(Start + 48 * Hour, "s", "no", "row");
        Accepted(Start + 48 * Hour, "take", "B", "b");
        Accepted(Start + 48 * Hour, "leave", "B", "b", "B1.2", "none");
        Accepted(Start + 48 * Hour, "give", "B", "b");
        Accepted(Start + 49 * Hour, "due", "S");
    }

    [Theory]
    [InlineData("resume")]
    [InlineData("visit")]
    [InlineData("start")]
    public void The_Wait_Of_A_Lane_Ends(string way)
    {
        Accepted(Start, "take", "S", "s");
        Done("S3.12");
        Accepted(Start, "start", "S", "s", "S3.14");
        Refused("These rows are open: S3.14", Start, "wait", "S", "s", "reason");
        Accepted(Start, "leave", "S", "s", "S3.14", "none");

        // The session cannot take the free row: its sheet is absent, or the register is full.
        Refused("The row S3.13 is free", Start, "wait", "S", "s", "except", "S3.14,S3.15", "no", "sheet");
        Refused("The row S3.14 is free", Start, "wait", "S", "s", "except", "S3.13", "no", "sheet");
        Accepted(Start, "wait", "S", "s", "except", "S3.13,S3.14,S3.15", "no", "sheet");
        _ = way switch
        {
            "resume" => Accepted(Start, "resume", "S"),
            "visit" => Accepted(Start, "visit", "S3.12", "2027-01-01", "ok"),
            _ => Accepted(Start, "start", "S", "s", "S3.14"),
        };
        Assert.False(File.Exists(Path.Combine(Locks, "waiting-S.json")));
    }

    [Fact]
    public void A_Lane_That_Waits_Beside_A_Free_Row_Gets_A_Session_When_Another_Row_Is_Free()
    {
        Done("S3.12", "S3.14");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "B1.1");
        Accepted(Start, "take", "S", "s");
        Wait(Start, "s", "except", "S3.15", "no", "sheet");
        NoSession("lane S waits. no sheet", Start + Hour, "S");
        Accepted(Start, "leave", "B", "b", "B1.1", "none");
        Accepted(Start, "give", "B", "b");
        Accepted(Start + Hour, "due", "S");
    }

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

    // The next row of a lane is a row that is not Done, or no row is free (exit 2), for example when the owner is absent.
    [Theory]
    [InlineData("B")]
    [InlineData("S")]
    [InlineData("B2")]
    [InlineData("S2")]
    public void The_Real_Rows_Give_A_Row_That_Is_Not_Done_Or_No_Row(string lane)
    {
        var data = RepositoryFiles.Path("docs", "design", "lane");
        var (exit, output) = End(Begin(Tool("lane.js"), Start, data, "next", lane));
        Assert.True(exit is 0 or 2, output);
        if (exit == 0)
            Assert.DoesNotContain(output.Split(' ')[0], JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(data, "done.json")))!);
    }

    // render.js writes order.md from the data, and check.js plays the two lanes and finds a need that does not exist.
    [Fact]
    public void The_Order_Is_The_Output_Of_Its_Data_And_Its_Data_Has_No_Fault()
    {
        var copy = Directory.CreateDirectory(Path.Combine(_root, "design", "lane")).FullName;
        foreach (var file in Directory.EnumerateFiles(RepositoryFiles.Path("docs", "design", "lane")))
            File.Copy(file, Path.Combine(copy, Path.GetFileName(file)));
        var (exit, output) = End(Begin(Path.Combine(copy, "render.js"), Start, Data));
        Assert.True(exit == 0, output);
        static string Text(string path) => File.ReadAllText(path).Replace("\r", string.Empty, StringComparison.Ordinal);
        Assert.True(Text(Path.Combine(_root, "design", "order.md")) == Text(RepositoryFiles.Path("docs", "design", "order.md")),
            "docs/design/order.md is not the output of docs/design/lane/render.js. Change the data or the template, and run render.js.");
    }
}
