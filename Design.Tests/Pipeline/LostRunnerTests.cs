using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Design.Tests.Governance;

namespace Design.Tests.Pipeline;

// ADR-0173 (TASK-0417): the choice of eng/lost-runner.js, which the workflow rerun-lost-runner.yml runs after each run of "CI".
// The three saved runs are the first attempts of runs of 2026-11-18 from the public API: a lost macOS runner (run 44337062610),
// a failed test on Windows (run 44409491212) and a failed install of the emulator (run 44416434810). TASK-0435 (phase P0.173)
// adds two first attempts of 2026-11-21: a fault of the artifact service on macOS in the step "Keep the determinism hash"
// (run 44831092608) and a crash of the test host on Linux (run 44869058349). ADR-0173 names this file in its enforced-by field.
public sealed class LostRunnerTests
{
    private static string Saved(string name) => RepositoryFiles.Path("Design.Tests", "Pipeline", "LostRunner", name + ".json");

    // The output of the script for the given arguments.
    private static string Script(params string[] arguments)
    {
        var start = new ProcessStartInfo("node")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.ArgumentList.Add(RepositoryFiles.Path("eng", "lost-runner.js"));
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, $"node eng/lost-runner.js {string.Join(' ', arguments)} gave {process.ExitCode}: {error}");
        return output;
    }

    // The choice of the script for a saved run, from a file.
    private static (bool Rerun, string Reason) Decide(string file)
    {
        using var choice = JsonDocument.Parse(Script("--decide", file));
        return (choice.RootElement.GetProperty("rerun").GetBoolean(), choice.RootElement.GetProperty("reason").GetString()!);
    }

    // The job of the given name in a saved run, and its list of annotations, which the change makes when it is absent.
    private static (JsonNode Job, JsonArray Annotations) Job(JsonNode run, string name)
    {
        var job = run["jobs"]!.AsArray().Single(job => (string)job!["name"]! == name)!;
        var id = job["id"]!.ToString();
        var all = run["annotations"]!.AsObject();
        if (all[id] is null)
            all[id] = new JsonArray();
        return (job, all[id]!.AsArray());
    }

    private static void Fail(JsonNode job, string step)
    {
        job["conclusion"] = "failure";
        job["steps"]!.AsArray().Single(s => (string)s!["name"]! == step)!["conclusion"] = "failure";
    }

    private static JsonObject Annotation(string level, string message) => new() { ["annotation_level"] = level, ["message"] = message };

    // The choice for a saved run after a change of its fields.
    private static (bool Rerun, string Reason) DecideChanged(string name, Action<JsonNode> change)
    {
        var run = JsonNode.Parse(File.ReadAllText(Saved(name)))!;
        change(run);
        var file = Path.Combine(Path.GetTempPath(), $"lost-runner-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(file, run.ToJsonString());
            return Decide(file);
        }
        finally
        {
            File.Delete(file);
        }
    }

    // A run whose only failed job is a macOS job that no runner took gets one re-run.
    [Fact]
    public void A_Lost_Runner_Gets_A_Re_Run()
        => Assert.Equal((true, "GitHub gave no runner to \"Gate on macos-latest\""), Decide(Saved("lost-macos-runner")));

    // A failed test, a failed install of the emulator and a crash of the test host are failed steps of the code, so the run
    // stays red.
    [Theory]
    [InlineData("failed-test", "the job \"Gate on windows-latest\" failed in the step \"Test\"")]
    [InlineData("failed-emulator-install", "the job \"Start the APK on the emulator\" failed in the step \"Install the emulator and a system image of Android 14\"")]
    [InlineData("crashed-test-host", "the job \"Gate on ubuntu-latest\" failed in the step \"Test\"")]
    public void A_Failed_Step_Gets_No_Re_Run(string name, string reason)
        => Assert.Equal((false, reason), Decide(Saved(name)));

    // TASK-0435: a fault of the service together with a fault of the code stays red: a failed test of another job, a failed test
    // of the same job, a crash, a failed upload with another message, a second annotation of a failure, an upload with no
    // annotation, a step that ci.yml does not give as an upload, a message with half of the known texts, and a second attempt.
    [Fact]
    public void A_Fault_Of_The_Service_With_A_Fault_Of_The_Code_Stays_Red()
    {
        const string Hash = "Keep the determinism hash";
        var red = new (string Reason, Action<JsonNode> Change)[]
        {
            ("the job \"Gate on windows-latest\" failed in the step \"Test\"", run =>
            {
                var (windows, notes) = Job(run, "Gate on windows-latest");
                Fail(windows, "Test");
                notes.Add(Annotation("failure", "Assert.True() Failure"));
            }),
            ("the job \"Gate on macos-latest\" failed in the step \"Test\"", run => Fail(Job(run, "Gate on macos-latest").Job, "Test")),
            ("the job \"Gate on macos-latest\" failed in the step \"Test\"", run =>
            {
                var (macos, notes) = Job(run, "Gate on macos-latest");
                Fail(macos, "Test");
                notes.Add(Annotation("failure", "Failed test on macOS: Design.Tests.Probe.Run :: The test did not complete. Cause: Test host process crashed"));
            }),
            ($"the job \"Gate on macos-latest\" failed in the step \"{Hash}\" with no known fault of the service: \"No files were found with the provided path: /Users/runner/work/_temp/determinism/hash.txt. No artifacts will be uploaded.\"", run =>
            {
                var notes = Job(run, "Gate on macos-latest").Annotations;
                notes.Clear();
                notes.Add(Annotation("failure", "No files were found with the provided path: /Users/runner/work/_temp/determinism/hash.txt. No artifacts will be uploaded."));
            }),
            ($"the job \"Gate on macos-latest\" failed in the step \"{Hash}\" with no known fault of the service: \"Process completed with exit code 1.\"", run =>
                Job(run, "Gate on macos-latest").Annotations.Add(Annotation("failure", "Process completed with exit code 1."))),
            ($"the job \"Gate on macos-latest\" failed in the step \"{Hash}\" with no known fault of the service", run =>
                Job(run, "Gate on macos-latest").Annotations.Clear()),
            ("the job \"Gate on macos-latest\" failed in the step \"Keep the hash of the runner\"", run =>
                Job(run, "Gate on macos-latest").Job["steps"]!.AsArray().Single(s => (string)s!["name"]! == Hash)!["name"] = "Keep the hash of the runner"),
            ($"the job \"Gate on macos-latest\" failed in the step \"{Hash}\" with no known fault of the service: \"Request timeout: /twirp/github.actions.results.api.v1.ArtifactService/CreateArtifact\"", run =>
            {
                var notes = Job(run, "Gate on macos-latest").Annotations;
                notes.Clear();
                notes.Add(Annotation("failure", "Request timeout: /twirp/github.actions.results.api.v1.ArtifactService/CreateArtifact"));
            }),
            ("the run is on its attempt 2; only a first attempt gets a re-run", run => run["run"]!["run_attempt"] = 2),
        };

        foreach (var (reason, change) in red)
            Assert.Equal((false, reason), DecideChanged("artifact-service-timeout", change));
    }
}
