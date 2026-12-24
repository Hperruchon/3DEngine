using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Engine.Tests.Governance;

namespace Engine.Tests.Pipeline;

// ADR-0289 (TASK-0640, TASK-0642): the tool of the lanes, eng/lane/lane.js, and the data of the rows, docs/design/lane/. Each test
// has its own folder of locks, its own rows, its own worktrees and its own time, so it reads no lock of a real session. Only the
// tests of the last part read the real rows.
public sealed class LaneToolTests : IDisposable
{
    private const long Minute = 60_000;
    private const long Hour = 60 * Minute;
    private const long Start = 1_800_000_000_000;

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"lanes-{Guid.NewGuid():N}");

    private string Locks => Path.Combine(_root, "locks");

    private string Data => Path.Combine(_root, "data");

    // Lane B: B1.1 and B1.2 share the files D and U with lane S, and B1.3 needs the stop row S3.12.
    // B2.1 needs B1.1, and P0.286 runs alone. Lane S: the stop row, one row with the files D and R, one with U, one with R.
    public LaneToolTests()
    {
        Directory.CreateDirectory(Locks);
        Directory.CreateDirectory(Data);
        Directory.CreateDirectory(Path.Combine(_root, "B"));
        Directory.CreateDirectory(Path.Combine(_root, "S"));
        File.WriteAllText(Path.Combine(Data, "packages-b.js"), Rows("B",
            Row("B1.1", "", "D"), Row("B1.2", "", "U"), Row("B1.3", "'S3.12'", ""), Row("B2.1", "'B1.1'", "R"), Row("P0.286", "'B2.1'", "")));
        File.WriteAllText(Path.Combine(Data, "packages-s.js"), Rows("S",
            Row("S3.12", "", "", "MACHINES STOP 1. Carriage"), Row("S3.13", "", "DR"), Row("S3.14", "", "U"), Row("S3.15", "", "R")));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static string Row(string id, string needs, string letters, string name = "A row")
        => $"['{id}','{name}','source',[{needs}],'{letters}','files','done when','keep']";

    private static string Rows(string lane, params string[] rows)
        => $"module.exports=[{{id:'{lane}1',lane:'{lane}',sheet:'a sheet',rows:[{string.Join(',', rows)}]}}];";

    // A command for a lane runs in the worktree of this lane.
    private Process Begin(string script, long time, string data, params string[] arguments)
        => BeginIn(Path.Combine(_root, arguments.FirstOrDefault(argument => argument is "B" or "S") ?? "B"), script, time, data, arguments);

    private Process BeginIn(string worktree, string script, long time, string data, params string[] arguments)
    {
        var start = new ProcessStartInfo("node") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add(script);
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        start.Environment["LANE_DIR"] = Locks;
        start.Environment["LANE_DATA"] = data;
        start.Environment["LANE_FOLDER"] = worktree;
        start.Environment["LANE_NOW"] = time.ToString(CultureInfo.InvariantCulture);
        return Process.Start(start)!;
    }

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

    // The rows that are Done in the worktree of the test.
    private void Done(params string[] rows) => File.WriteAllText(Path.Combine(Data, "done.json"), JsonSerializer.Serialize(rows));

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
    public void Another_Lock_Has_One_Session_That_Can_Check_It_And_Give_It_Back(string name)
    {
        Accepted(Start, "lock", name, "one");
        Refused("It is alive", Start, "lock", name, "two");
        Accepted(Start, "mine", name, "one");
        Refused("is not yours", Start, "give", name, "two");
        Accepted(Start, "give", name, "one");
        Accepted(Start, "lock", name, "two");
    }

    [Theory]
    [InlineData("take")]
    [InlineData("due")]
    public void One_Of_Many_Sessions_That_Take_A_Dead_Lane_At_The_Same_Time_Gets_It(string command)
    {
        Accepted(Start, "take", "B", "old");
        var results = Enumerable.Range(0, 8).Select(_ => Begin(Tool("lane.js"), Start + Hour, Data, command, "B")).ToArray().Select(End).ToArray();
        var winner = Assert.Single(results, result => result.Exit == 0);
        Accepted(Start + Hour, "mine", "B", winner.Output);
    }

    // The folder "mutex" exists while a program reads and changes the locks. A program that crashed left it: it is old.
    [Fact]
    public void A_Command_Waits_While_Another_Program_Changes_The_Locks()
    {
        var mutex = Directory.CreateDirectory(Path.Combine(Locks, "mutex")).FullName;
        var command = Begin(Tool("lane.js"), Start, Data, "take", "B", "b");
        Assert.False(command.WaitForExit(1000));
        Assert.False(File.Exists(Path.Combine(Locks, "lane-B.json")));
        Directory.Delete(mutex);
        Assert.Equal(0, End(command).Exit);

        Directory.CreateDirectory(mutex);
        Directory.SetLastWriteTimeUtc(mutex, DateTime.UtcNow.AddMinutes(-1));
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
    public void A_Lock_That_Comes_From_The_Future_Is_A_Dead_Lock()
    {
        Accepted(Start + 4 * Minute, "take", "B", "later");
        Refused("It is alive", Start, "take", "B", "b");
        Accepted(Start + 100 * Hour, "take", "S", "later");
        Accepted(Start, "take", "S", "s");
    }

    // Two sessions in one folder change the same files, and no lock sees it.
    [Fact]
    public void A_Lane_Works_In_Its_Own_Worktree_Only()
    {
        (int Exit, string Output) In(string folder, params string[] arguments) => End(BeginIn(Path.Combine(_root, folder), Tool("lane.js"), Start, Data, arguments));

        Accepted(Start, "take", "B", "b");
        foreach (var command in (string[][])[["take", "B", "b"], ["mine", "B", "b"], ["start", "B", "b", "B1.1"], ["due", "B"]])
        {
            var (exit, output) = In("data", command);
            Assert.True(exit is 1 or 2, output);
        }

        Assert.Contains($"Lane B works in {Path.Combine(_root, "B")}", In("data", "mine", "B", "b").Output, StringComparison.Ordinal);
        Assert.Contains("This folder is the worktree of lane B", In("B", "due", "S").Output, StringComparison.Ordinal);
        Assert.Equal(1, In("B", "take", "S").Exit);

        // A lane whose worktree does not exist any more takes the folder of its next session.
        Directory.Delete(Path.Combine(_root, "B"));
        Assert.Equal(0, In("data", "mine", "B", "b").Exit);
    }

    // ---- The next row

    [Fact]
    public void A_Row_Waits_For_Its_Needs()
    {
        Done("B1.2");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "B1.1");
        var (exit, output) = Lane(Start, "next", "B");
        Assert.Equal(2, exit);
        Assert.Contains("B2.1: it needs B1.1", output, StringComparison.Ordinal);
        Refused("it needs B1.1", Start, "start", "B", "b", "B2.1");

        // The row is Done in its branch. Its branch is not on main: the row that needs it still waits.
        Done("B1.1", "B1.2");
        Refused("it needs B1.1", Start, "start", "B", "b", "B2.1");
        Accepted(Start, "merged", "B", "b", "B1.1");
        Assert.Equal("B2.1", Next("B"));
    }

    // The other worktree, or an older branch, does not have the row in its done.json before it takes main.
    [Fact]
    public void A_Merged_Row_Is_Not_Given_Again_In_A_Worktree_That_Is_Older_Than_The_Merge()
    {
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "B1.1");
        Refused("done.json of this worktree does not hold the row B1.1", Start, "merged", "B", "b", "B1.1");
        Done("B1.1");
        Accepted(Start, "merged", "B", "b", "B1.1");
        Refused("does not have the row B1.1 open", Start, "merged", "B", "b", "B1.1");

        Done();
        Assert.Equal("B1.2", Next("B"));
        Refused("is Done", Start, "start", "B", "b", "B1.1");
        Refused("Take main first", Start, "start", "B", "b", "B2.1");
    }

    // A lane cuts a row and adds a number. The other worktree does not have this row in its plan yet.
    [Fact]
    public void An_Open_Row_That_This_Worktree_Does_Not_Know_Holds_Its_Shared_Files()
    {
        Done("S3.12");
        Lock("open-B.json", "[{\"id\":\"B1.99\",\"letters\":[\"D\"],\"block\":\"B1\"}]");
        Assert.Contains("S3.13: the other lane holds the shared files D (B1.99)", Accepted(Start, "next", "S"), StringComparison.Ordinal);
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
        Refused("Give no letters", Start, "start", "B", "b", "B1.1", "D");
        Accepted(Start, "start", "B", "b", "P0.290", "D");
        Refused("holds the shared files D (P0.290)", Start, "start", "S", "s", "S3.13");
        Refused("holds the shared files D (P0.290)", Start, "start", "S", "s", "P0.500", "D");
        Accepted(Start, "start", "S", "s", "P0.500");
        Accepted(Start, "merged", "B", "b", "P0.290");
        Refused("is Done", Start, "start", "B", "b", "P0.290", "D");
        Accepted(Start, "give", "B", "b");
        Accepted(Start, "start", "S", "s", "S3.13");
    }

    [Fact]
    public void A_Row_That_Needs_A_Stop_Row_Waits_For_The_Visit_Of_The_Owner()
    {
        Done("B1.1", "B1.2");
        Refused("is not Done", Start, "visit", "S3.12", "2027-01-01", "ok");
        Done("B1.1", "B1.2", "S3.12");
        Assert.Contains("B1.3: it waits for the visit of the owner at S3.12", Accepted(Start, "next", "B"), StringComparison.Ordinal);
        Assert.Equal("B2.1", Next("B"));
        Refused("is not a stop", Start, "visit", "B1.1", "2027-01-01", "ok");
        Accepted(Start, "visit", "S3.12", "2027-01-01", "the", "words");
        Assert.Equal("B1.3", Next("B"));
    }

    [Fact]
    public void An_Open_Row_Is_Not_The_Next_One_And_It_Holds_Its_Shared_Files_Until_The_Merge()
    {
        Done("S3.12");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "start", "B", "b", "B1.1");
        Assert.Equal("B1.2", Next("B"));
        Assert.Contains("S3.13: the other lane holds the shared files D (B1.1)", Accepted(Start, "next", "S"), StringComparison.Ordinal);
        Refused("holds the shared files D", Start, "start", "S", "s", "S3.13");

        // A second open row keeps the files of the first one, and a dead session keeps the files of its branches.
        Accepted(Start, "start", "B", "b", "B1.2");
        Assert.Equal("S3.15", Next("S", Start + 2 * Hour));
        Done("S3.12", "B1.1");
        Accepted(Start, "merged", "B", "b", "B1.1");
        Accepted(Start, "leave", "B", "b", "B1.2");
        Accepted(Start, "start", "B", "b", "B1.2");
        Assert.Equal("S3.13", Next("S"));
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
        Done("B1.1", "B1.2", "B1.3", "B2.1", "S3.12");
        Refused("it runs alone, and these rows are open: S3.13", Start, "start", "B", "b", "P0.286");

        // Its needs are Done, so no other row starts before it. A repair of main starts.
        Refused("P0.286 is next, and it runs alone", Start, "start", "S", "s", "S3.14");
        Accepted(Start, "start", "S", "s", "P0.500");
        Accepted(Start, "merged", "S", "s", "P0.500");
        Done("B1.1", "B1.2", "B1.3", "B2.1", "S3.12", "S3.13");
        Accepted(Start, "merged", "S", "s", "S3.13");
        Accepted(Start, "start", "B", "b", "P0.286");
        Refused("P0.286 runs alone", Start, "start", "S", "s", "S3.14");
        Refused("P0.286 runs alone", Start, "start", "S", "s", "P0.501");
        Accepted(Start, "leave", "B", "b", "P0.286");
        Assert.Contains("P0.286 is next", Lane(Start, "next", "S").Output, StringComparison.Ordinal);
        Accepted(Start, "park", "P0.286", "two", "failures");
        Accepted(Start, "start", "S", "s", "S3.14");
    }

    [Fact]
    public void A_Parked_Row_Is_Not_The_Next_One()
    {
        Accepted(Start, "park", "B1.1", "two", "failures");
        Assert.Contains("B1.1: it is parked: two failures", Accepted(Start, "next", "B"), StringComparison.Ordinal);
        Assert.Equal("B1.2", Next("B"));
        Accepted(Start, "unpark", "B1.1");
        Assert.Equal("B1.1", Next("B"));
    }

    [Fact]
    public void A_Lane_Takes_A_Row_Of_The_Other_Lane_Only_When_It_Has_None_Left()
    {
        Accepted(Start, "take", "S", "s");
        Refused("belongs to the other lane", Start, "start", "S", "s", "B1.1");
        Refused("Unknown row: NO", Start, "start", "S", "s", "NO");
        Done("S3.12", "S3.13", "S3.14", "S3.15");
        Assert.Equal("B1.1", Next("S"));
        Accepted(Start, "start", "S", "s", "B1.1");
        Refused("the other lane has it open", Start, "start", "B", Accepted(Start, "take", "B"), "B1.1");
    }

    [Fact]
    public void Done_Writes_One_Row_On_One_Line_In_The_Order_Of_The_Plan()
    {
        Done("S3.12", "B1.2");
        Accepted(Start, "done", "B1.1");
        Accepted(Start, "done", "B1.1");
        Assert.Equal("[\n  \"B1.1\",\n  \"B1.2\",\n  \"S3.12\"\n]\n", File.ReadAllText(Path.Combine(Data, "done.json")));
        Refused("is Done", Start, "start", "B", Accepted(Start, "take", "B"), "B1.1");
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

    // The lanes that get a session at this time. The locks of the test come back, so that a test can ask again.
    private string Due(long time)
    {
        var before = Directory.EnumerateFiles(Locks).ToDictionary(file => file, File.ReadAllText);
        var lanes = string.Concat(new[] { "B", "S" }.Where(lane =>
        {
            var (exit, output) = Lane(time, "due", lane);
            Assert.True(exit is 0 or 2, output);
            if (exit == 0)
                Accepted(time, "mine", lane, output);
            return exit == 0;
        }));
        foreach (var file in Directory.EnumerateFiles(Locks))
            File.Delete(file);
        foreach (var (file, text) in before)
            File.WriteAllText(file, text);
        return lanes;
    }

    [Fact]
    public void The_Scheduled_Task_Takes_A_Lane_With_No_Live_Session()
    {
        Assert.Equal("BS", Due(Start));
        Accepted(Start, "take", "B");
        Assert.Equal("S", Due(Start + 44 * Minute));
        Assert.Equal("BS", Due(Start + 46 * Minute));
    }

    [Fact]
    public void A_Lane_That_Waits_Gets_One_Session_Each_24_Hours_Until_The_Thing_Arrives()
    {
        void Wait(long time, string session)
        {
            Accepted(time, "wait", "S", session, "an answer, B1.1", "no", "row", "is", "free");
            Accepted(time, "give", "S", session);
        }

        Accepted(Start, "take", "S", "s");
        Wait(Start, "s");
        Assert.Equal("B", Due(Start + 23 * Hour));
        Assert.Equal("BS", Due(Start + 25 * Hour));

        // A session that looked and found nothing waits again. A session that stopped during its look has a next one.
        var look = Accepted(Start + 25 * Hour, "due", "S");
        Assert.Equal("BS", Due(Start + 26 * Hour));
        Wait(Start + 25 * Hour, look);
        Assert.Equal("B", Due(Start + 48 * Hour));
        Assert.Equal("BS", Due(Start + 50 * Hour));

        // The other lane merges the row that the file names.
        Done("B1.1", "B1.2");
        Accepted(Start, "take", "B", "b");
        Lock("open-B.json", "[{\"id\":\"B1.1\",\"letters\":[\"D\"],\"block\":\"B1\"},{\"id\":\"B1.2\",\"letters\":[\"U\"],\"block\":\"B1\"}]");
        Accepted(Start, "merged", "B", "b", "B1.2");
        Accepted(Start, "give", "B", "b");
        Assert.Equal("B", Due(Start + 30 * Hour));
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "merged", "B", "b", "B1.1");
        Accepted(Start, "give", "B", "b");
        Assert.Equal("BS", Due(Start + 30 * Hour));

        // The row is on main, so there is nothing to wait for.
        Accepted(Start, "take", "S", "s");
        Refused("These rows are on main: B1.1", Start, "wait", "S", "s", "B1.1", "reason");
        Refused("Missing argument", Start, "wait", "S", "s", " , ", "reason");
    }

    // A file that is not good must not close the lane for ever.
    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"time\":1800000000000,\"for\":\"B1.1\"}")]
    public void A_Waiting_File_That_Is_Not_Good_Does_Not_Close_The_Lane(string text)
    {
        Lock("waiting-B.json", text);
        Accepted(Start, "status");
        Accepted(Start, "due", "B");
        Assert.False(File.Exists(Path.Combine(Locks, "waiting-B.json")));
    }

    // The branch that held the shared files is left: the lane that waits for this row can start now.
    [Fact]
    public void The_Wait_Ends_When_The_Other_Lane_Leaves_The_Row()
    {
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "B1.1");
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "wait", "S", "s", "B1.1", "reason");
        Assert.True(File.Exists(Path.Combine(Locks, "waiting-S.json")));
        Accepted(Start, "leave", "B", "b", "B1.1");
        Assert.False(File.Exists(Path.Combine(Locks, "waiting-S.json")));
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
        Refused("These rows are open: S3.14", Start, "wait", "S", "s", "x", "reason");
        Accepted(Start, "leave", "S", "s", "S3.14");
        Accepted(Start, "wait", "S", "s", "x", "reason");
        Assert.Equal("B", Due(Start + 23 * Hour));
        _ = way switch
        {
            "resume" => Accepted(Start, "resume", "S"),
            "visit" => Accepted(Start, "visit", "S3.12", "2027-01-01", "ok"),
            _ => Accepted(Start, "start", "S", "s", "S3.14"),
        };
        Assert.Equal("BS", Due(Start + 23 * Hour));
    }

    // ---- The real rows

    // The next row of a lane is a row that is not Done, or no row is free (exit 2), for example when the owner is absent.
    [Theory]
    [InlineData("B")]
    [InlineData("S")]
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
