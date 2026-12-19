using System.Diagnostics;
using Engine.Tests.Governance;

namespace Engine.Tests.Pipeline;

// Finding T213 of the codebase review of 2026-12-18 (b) (TASK-0595): eng/compare-determinism.js, which the job "Compare the
// determinism hashes" runs with the result of the emulator job. The folder holds the hashes of the three desktop runners, which
// are equal, and no hash of the phone.
public sealed class CompareDeterminismTests : IDisposable
{
    private const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private readonly string _folder = Directory.CreateTempSubdirectory("compare-determinism-").FullName;

    public CompareDeterminismTests()
    {
        foreach (var runner in new[] { "ubuntu-latest", "windows-latest", "macos-latest" })
        {
            var folder = Directory.CreateDirectory(Path.Combine(_folder, $"determinism-{runner}")).FullName;
            File.WriteAllText(Path.Combine(folder, "hash.txt"), Hash + "\nbody 1\n");
        }
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // A skipped emulator job fails the comparison; until TASK-0595 it gave a warning and passed. A failed or cancelled job compares
    // the three desktop runners (T152), and a passed job with no hash of the phone fails.
    [Theory]
    [InlineData("skipped", 1)]
    [InlineData("failure", 0)]
    [InlineData("cancelled", 0)]
    [InlineData("success", 1)]
    public void The_Result_Of_The_Emulator_Job_Decides_If_The_Phone_Is_Required(string emulator, int exitCode)
    {
        var start = new ProcessStartInfo("node")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.ArgumentList.Add(RepositoryFiles.Path("eng", "compare-determinism.js"));
        start.ArgumentList.Add(_folder);
        start.ArgumentList.Add(emulator);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == exitCode, $"The emulator job gave {emulator}; the script exited with {process.ExitCode}:\n{output}");
    }
}
