using System.Diagnostics;
using Design.Tests.Governance;

namespace Design.Tests.Pipeline;

// TASK-0435 (phase P0.173): eng/report-failed-tests.js names each test that was running at a crash of the test host, from the
// sequence file, with the cause and the dumps. In run 44869058349 the test host of Design.Tests crashed on Linux, and the
// annotation held the first 2000 characters of the error output of the test host: the output of the tests, and not the report
// of the runtime at its end. The tests give the script a folder of results in the form of the test platform.
// TASK-0440 (phase P0.175): in run 44908442870 the message of the annotation named no test, and its cause was the output of
// other tests. The message now starts with the name of the running test, the cause leaves out the output of the tests, and a
// crash with no known running test says so.
public sealed class CrashReportTests
{
    private const string Output = "design-api-http has no document file: the document is in memory only, and a stop loses it.";

    private const string Head = "The active test run was aborted. Reason: Test host process crashed : ";

    // The text of the platform for a crash: the output of the tests, the lines of createdump, then the report of the runtime.
    private static readonly string Crash = Head +
        string.Concat(Enumerable.Repeat(Output + "\n", 40)) +
        "[createdump] Gathering state for process 4242 testhost\n[createdump] Dump successfully written in 312ms\n" +
        "Unhandled exception. System.InvalidOperationException: probe of the crash\n   at Design.Tests.Probe.Run()\n";

    private const string ProbeRunning = "  <Test Name=\"Design.Tests.Done.Passes\" Source=\"Design.Tests.dll\" Completed=\"True\" />\n" +
        "  <Test Name=\"Design.Tests.Probe.Run\" Source=\"Design.Tests.dll\" Completed=\"False\" />\n";

    private const string Dump = "testhost_4242_20261121T000000_crashdump.dmp";

    private static string RunInfo(string outcome, string text) =>
        $"      <RunInfo computerName=\"runner\" outcome=\"{outcome}\" timestamp=\"2026-11-21T00:00:00\">\n" +
        $"        <Text>{System.Security.SecurityElement.Escape(text)}</Text>\n      </RunInfo>\n";

    private static string Report(string reason, string sequence, params string[] dumps) =>
        ReportWith(RunInfo("Error", reason), "", sequence, dumps);

    // The annotations that the script writes for a folder with one .trx file (the given run infos and results), the given
    // sequence and the given dumps.
    private static string ReportWith(string runInfos, string results, string sequence, params string[] dumps)
    {
        var folder = Path.Combine(Path.GetTempPath(), $"crash-report-{Guid.NewGuid():N}");
        var attachments = Path.Combine(folder, Guid.NewGuid().ToString());
        Directory.CreateDirectory(attachments);
        try
        {
            File.WriteAllText(Path.Combine(folder, "run.trx"),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\">\n" +
                $"  <Results>{results}</Results>\n  <ResultSummary outcome=\"Failed\">\n    <RunInfos>\n" + runInfos +
                "    </RunInfos>\n  </ResultSummary>\n</TestRun>\n");
            if (sequence.Length > 0)
                File.WriteAllText(Path.Combine(attachments, $"Sequence_{Guid.NewGuid():N}.xml"), $"<?xml version=\"1.0\"?>\n<TestSequence>\n{sequence}</TestSequence>\n");
            foreach (var dump in dumps)
                File.WriteAllText(Path.Combine(attachments, dump), "dump");

            var start = new ProcessStartInfo("node")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            start.ArgumentList.Add(RepositoryFiles.Path("eng", "report-failed-tests.js"));
            start.ArgumentList.Add(folder);
            start.Environment["RUNNER_OS"] = "Linux";
            start.Environment.Remove("GITHUB_STEP_SUMMARY");
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            Assert.True(process.ExitCode == 0, $"node eng/report-failed-tests.js gave {process.ExitCode}: {error}");
            return output;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string[] Errors(string report) =>
        report.Split('\n').Where(l => l.StartsWith("::error ", StringComparison.Ordinal)).Select(l => l.TrimEnd('\r')).ToArray();

    // A crash during a test: the message starts with the test that did not complete, gives the dump, the lines of createdump
    // and the report of the runtime, and leaves out the output of the tests.
    [Fact]
    public void A_Crash_Names_The_Running_Test_The_Dump_And_The_Report_Of_The_Runtime()
    {
        var report = Report(Crash, ProbeRunning, Dump);

        var line = Assert.Single(Errors(report));
        Assert.StartsWith("::error title=Failed test on Linux%3A Design.Tests.Probe.Run::Design.Tests.Probe.Run: the test did not " +
            "complete, because the test host stopped while it ran. Dumps of the crash: testhost_4242_20261121T000000_crashdump.dmp. " +
            "Cause: The active test run was aborted. Reason: Test host process crashed. [createdump] Gathering state for process " +
            "4242 testhost [createdump] Dump successfully written in 312ms 40 lines of the output of the tests are left out. " +
            "Unhandled exception. System.InvalidOperationException: probe of the crash%0A", line, StringComparison.Ordinal);
        Assert.DoesNotContain(Output, line, StringComparison.Ordinal);
    }
}
