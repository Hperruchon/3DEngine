using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Engine.Tests.Governance;

namespace Engine.Tests.Pipeline;

// ADR-0289 (TASK-0640): the tool of the lanes, eng/lane/lane.js, the program of the scheduled task, eng/lane/restart.js, and
// the data of the rows, docs/design/lane/. Each test has its own folder of locks, its own rows and its own time, so it reads no
// lock of a real session. Only the tests of the last part read the real rows.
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

    private Process Begin(string script, long time, string data, params string[] arguments)
    {
        var start = new ProcessStartInfo("node") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add(script);
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        start.Environment["LANE_DIR"] = Locks;
        start.Environment["LANE_DATA"] = data;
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

    private void Done(params string[] rows) => File.WriteAllText(Path.Combine(Data, "done.json"), JsonSerializer.Serialize(rows));

    private void Lock(string name, string text) => File.WriteAllText(Path.Combine(Locks, name), text);

    // ---- The locks

    [Fact]
    public void A_Live_Lane_Refuses_A_Second_Session_And_A_Dead_One_Changes_Its_Session()
    {
        var first = Accepted(Start, "take", "B");
        Assert.Matches(@"^\d{9}$", first);
        Refused("It is alive", Start + 44 * Minute, "take", "B");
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

    [Fact]
    public void One_Of_Many_Sessions_That_Take_A_Dead_Lane_At_The_Same_Time_Gets_It()
    {
        Accepted(Start, "take", "B", "old");
        var results = Enumerable.Range(0, 8).Select(_ => Begin(Tool("lane.js"), Start + Hour, Data, "take", "B")).ToArray().Select(End).ToArray();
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
        Done("B1.1", "B1.2");
        Assert.Equal("B2.1", Next("B"));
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
        Done("B1.1", "B1.2", "B1.3", "B2.1", "S3.12");
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "S", "s", "S3.13");
        Refused("it runs alone, and these rows are open: S3.13", Start, "start", "B", "b", "P0.286");
        Accepted(Start, "merged", "S", "s", "S3.13");
        Accepted(Start, "start", "B", "b", "P0.286");
        Refused("P0.286 runs alone", Start, "start", "S", "s", "S3.14");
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

    private void Config(string program = "node", string arguments = "[]", string more = "")
        => Lock("restart.json", JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["program"] = program,
            ["arguments"] = JsonDocument.Parse(arguments).RootElement,
            ["off"] = more == "off",
            ["B"] = new Dictionary<string, string> { ["folder"] = _root },
            ["S"] = new Dictionary<string, string> { ["folder"] = _root },
        }));

    private string Restart(long time)
    {
        var (exit, output) = End(Begin(Tool("restart.js"), time, Data, "--dry-run"));
        Assert.True(exit == 0, output);
        using var decisions = JsonDocument.Parse(output);
        return string.Concat(decisions.RootElement.EnumerateObject().Where(lane => lane.Value.GetProperty("start").GetBoolean()).Select(lane => lane.Name));
    }

    [Fact]
    public void The_Scheduled_Task_Starts_Nothing_Without_A_Good_File_Or_When_It_Is_Off()
    {
        Assert.Equal("", Restart(Start));
        Config();
        Assert.Equal("BS", Restart(Start));
        Config(more: "off");
        Assert.Equal("", Restart(Start));
        Config(program: "claude.cmd");
        Assert.Equal("", Restart(Start));
        Config(arguments: "\"-p\"");
        Assert.Equal("", Restart(Start));
        Lock("restart.json", "{\"program\":\"node\",\"arguments\":[],\"S\":{\"folder\":\"x\"}}");
        Assert.Equal("S", Restart(Start));
    }

    [Fact]
    public void The_Scheduled_Task_Starts_No_Session_For_A_Lane_That_Is_Alive()
    {
        Config();
        Accepted(Start, "take", "B");
        Assert.Equal("S", Restart(Start + 44 * Minute));
        Assert.Equal("BS", Restart(Start + 46 * Minute));

        // The lock is dead, but the session that the program started still runs.
        Lock("restart-state.json", $"{{\"B\":{{\"time\":{Start},\"process\":{Environment.ProcessId}}}}}");
        Assert.Equal("S", Restart(Start + 46 * Minute));
        Assert.Equal("BS", Restart(Start + 13 * Hour));

        // A session that started some minutes ago did not take its lane yet.
        Lock("restart-state.json", $"{{\"S\":{{\"time\":{Start + 40 * Minute}}}}}");
        Assert.Equal("B", Restart(Start + 46 * Minute));
    }

    [Fact]
    public void A_Lane_That_Waits_Gets_One_Session_Each_24_Hours_Until_The_Thing_Arrives()
    {
        Config();
        Lock("restart-state.json", $"{{\"S\":{{\"time\":{Start}}},\"B\":{{\"time\":{Start}}}}}");
        Accepted(Start, "take", "S", "s");
        Accepted(Start, "wait", "S", "s", "B1.1,an answer", "no", "row", "is", "free");
        Accepted(Start, "give", "S", "s");
        Assert.Equal("B", Restart(Start + 23 * Hour));
        Assert.Equal("BS", Restart(Start + 25 * Hour));

        // The other lane merges the row that the file names.
        Accepted(Start, "take", "B", "b");
        Accepted(Start, "start", "B", "b", "B1.2");
        Accepted(Start, "start", "B", "b", "B1.1");
        Accepted(Start, "merged", "B", "b", "B1.2");
        Assert.Equal("B", Restart(Start + 23 * Hour));
        Accepted(Start, "merged", "B", "b", "B1.1");
        Assert.Equal("BS", Restart(Start + 23 * Hour));
    }

    [Theory]
    [InlineData("resume")]
    [InlineData("visit")]
    [InlineData("start")]
    public void The_Wait_Of_A_Lane_Ends(string way)
    {
        Config();
        Lock("restart-state.json", $"{{\"S\":{{\"time\":{Start}}}}}");
        Accepted(Start, "take", "S", "s");
        Done("S3.12");
        Accepted(Start, "start", "S", "s", "S3.14");
        Refused("These rows are open: S3.14", Start, "wait", "S", "s", "x", "reason");
        Accepted(Start, "leave", "S", "s", "S3.14");
        Accepted(Start, "wait", "S", "s", "x", "reason");
        Assert.Equal("B", Restart(Start + 23 * Hour));
        _ = way switch
        {
            "resume" => Accepted(Start, "resume", "S"),
            "visit" => Accepted(Start, "visit", "S3.12", "2027-01-01", "ok"),
            _ => Accepted(Start, "start", "S", "s", "S3.14"),
        };
        Assert.Equal("BS", Restart(Start + 23 * Hour));
    }

    [Fact]
    public void The_Scheduled_Task_Starts_The_Program_In_The_Folder_Of_The_Lane_With_Its_Prompt()
    {
        Config(arguments: """["-e", "require('fs').writeFileSync('prompt-' + process.pid + '.txt', process.argv[1])"]""");
        Accepted(Start, "take", "S");
        var (exit, output) = End(Begin(Tool("restart.js"), Start, Data));
        Assert.True(exit == 0, output);
        using var state = JsonDocument.Parse(File.ReadAllText(Path.Combine(Locks, "restart-state.json")));
        var started = Assert.Single(state.RootElement.EnumerateObject());
        Assert.Equal("B", started.Name);
        var process = started.Value.GetProperty("process").GetInt32();
        var file = Path.Combine(_root, $"prompt-{process}.txt");

        // The program must end before the test reads its file and removes its folder.
        Assert.True(SpinWait.SpinUntil(() => Ended(process), TimeSpan.FromSeconds(30)), "the program did not end");
        Assert.StartsWith("You are the session of lane B.", File.ReadAllText(file), StringComparison.Ordinal);
    }

    private static bool Ended(int process)
    {
        try
        {
            using var running = Process.GetProcessById(process);
            return running.HasExited;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    [Fact]
    public void A_Program_That_Does_Not_Start_Leaves_No_State()
    {
        Config(program: "no-such-program-of-the-lanes");
        var (exit, output) = End(Begin(Tool("restart.js"), Start, Data));
        Assert.Equal(1, exit);
        Assert.Contains("lane B: the program did not start", output, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(Locks, "restart-state.json")));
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
