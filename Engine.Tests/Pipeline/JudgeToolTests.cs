using System.Diagnostics;
using Engine.Tests.Governance;

namespace Engine.Tests.Pipeline;

// ADR-0600 (TASK-1200): the download and the check of the programs that check our numbers, eng/judges/. The cases are in
// eng/judges/cases/get-and-check.js, with a small file and a server of their own. No test downloads or starts a real judge.
public sealed class JudgeToolTests
{
    // The first word of each case, read in the file, so a new case has its test here with no other change.
    public static TheoryData<string> Words => [.. RepositoryFiles.Read("eng", "judges", "cases", "get-and-check.js").Split('\n')
        .Where(line => line.StartsWith("  '", StringComparison.Ordinal)).Select(line => line[3..].Split(' ', ':')[0]).Distinct()];

    [Theory]
    [MemberData(nameof(Words))]
    public void The_Download_And_The_Check_Of_A_Judge_Pass_Their_Cases(string word)
    {
        var (exit, output) = Cases(word);
        Assert.True(exit == 0, output);
        Assert.Contains($"pass  {word}", output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Name_With_No_Case_Is_No_Pass()
    {
        Assert.Contains("JUD-5", Words);
        Assert.Equal(2, Cases("no-such-case").Exit);
    }

    private static (int Exit, string Output) Cases(string word)
    {
        var start = new ProcessStartInfo("node") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add(RepositoryFiles.Path("eng", "judges", "cases", "get-and-check.js"));
        start.ArgumentList.Add(word);
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.GetAwaiter().GetResult());
    }
}
