using System.Text.RegularExpressions;
using Engine.Tests.Governance;

namespace Engine.Tests.Pipeline;

// Finding T215 of the codebase review of 2026-12-06 (TASK-0604): in eng/android/smoke-emulator.sh the check of a step of the life
// cycle took the n-th line "draws document" of the whole log, and the checks of "keeps", "takes" and "an earlier session waits"
// read the whole log. A line from before the step could pass the check. Each step now writes a line to the log first, and each
// check reads the lines after it. The test reads the script as text, because the job of the emulator is the only place where it
// runs.
public sealed class EmulatorLifeCycleTests
{
    private static string[] Lines() => RepositoryFiles.Read("eng", "android", "smoke-emulator.sh")
        .Split('\n').Select(line => line.TrimEnd('\r')).ToArray();

    // A wait for a frame takes the first line after the line of its step, and no wait takes the n-th line of the whole log.
    [Fact]
    public void A_Wait_For_A_Frame_Reads_The_Lines_After_Its_Step()
    {
        var text = string.Join("\n", Lines());
        Assert.DoesNotContain("sed -n \"$1p\"", text, StringComparison.Ordinal);
        Assert.Contains("since_step > \"$report.step\" 2>/dev/null\n    line=$(grep -m 1 \"3DEngine: the engine draws document \" \"$report.step\" || true)", text, StringComparison.Ordinal);
        // With pipefail a "grep -q" at the end of a pipe from since_step fails when its writer gets SIGPIPE (run 50505350122).
        Assert.DoesNotContain("since_step |", text, StringComparison.Ordinal);
        Assert.DoesNotMatch(new Regex(@"^\s+wait_draw [0-9]", RegexOptions.Multiline), text);
    }

    // Each wait for a frame after the first one has a step of its own before it, and no other wait between the two.
    [Fact]
    public void Each_Wait_After_The_Start_Has_A_Step_Of_Its_Own()
    {
        var calls = Lines().Select((line, index) => (line: line.Trim(), index))
            .Where(item => item.line.StartsWith("wait_draw \"", StringComparison.Ordinal) || item.line.StartsWith("step \"", StringComparison.Ordinal))
            .ToList();
        Assert.Equal("wait_draw \"the start\"", calls[0].line);
        var waits = calls.Count(call => call.line.StartsWith("wait_draw", StringComparison.Ordinal));
        Assert.Equal(5, waits);
        for (var i = 1; i < calls.Count; i++)
        {
            if (calls[i].line.StartsWith("wait_draw", StringComparison.Ordinal))
                Assert.StartsWith("step \"", calls[i - 1].line, StringComparison.Ordinal);
        }
    }

    // P0.283 (TASK-1601): SDL ends the engine at the stop of the activity. Back came one time before the stop, the same engine drew
    // on, and the check waited for a new engine (run 51438539407). So each key that leaves or cancels waits for the stop.
    [Fact]
    public void Back_And_Home_Wait_For_The_Stop_Of_The_Activity()
    {
        var lines = Lines().Select(line => line.Trim()).Where(line => !line.StartsWith('#')).ToList();
        var back = Assert.Single(lines, line => line.Contains("KEYCODE_BACK", StringComparison.Ordinal));
        var before = lines.Take(lines.IndexOf(back)).ToList();
        var stop = before.FindIndex(line => line.StartsWith("if stopped_after \"3DEngine: the picker of Android opens for the test.\"", StringComparison.Ordinal));
        Assert.True(stop > before.FindIndex(line => line.StartsWith("[ -n \"$picker\" ] ||", StringComparison.Ordinal)));
        Assert.Contains("[ \"$stopped\" = 1 ] || lifecycle_fail", string.Join("\n", before.Skip(stop)), StringComparison.Ordinal);

        var home = lines.FindIndex(line => line.Contains("KEYCODE_HOME", StringComparison.Ordinal));
        Assert.Equal(home, lines.FindLastIndex(line => line.Contains("KEYCODE_HOME", StringComparison.Ordinal)));
        Assert.InRange(home, lines.IndexOf("press_home() {"), lines.FindIndex(line => line.StartsWith("lifecycle_fail \"the Home key did not stop", StringComparison.Ordinal)));
    }

    // The checks of the session read the lines after the step, not the whole report.
    [Theory]
    [InlineData("3DEngine: the session keeps document 1 ")]
    [InlineData("3DEngine: the session takes document 1 ")]
    [InlineData("3DEngine: an earlier session waits in the background, so the create resumes SDL for it.")]
    public void A_Check_Of_The_Session_Reads_The_Lines_After_Its_Step(string text)
    {
        var lines = Lines().Where(line => line.Contains($"\"{text}\"", StringComparison.Ordinal)).ToList();
        Assert.Single(lines);
        Assert.Contains($"step_has \"{text}\"", lines[0], StringComparison.Ordinal);
    }
}
