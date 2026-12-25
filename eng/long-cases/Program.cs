using System.Diagnostics;
using Design.Tests.Mechanics.Ground;

// ADR-0402 item 9 (row S7.0, TASK-0808): runs the long cases of our own calculation on the PC, before the merge of their row and at each
// stop. One line for each case gives "pass" or "FAIL" with the reason, the time, the largest memory of the program and the commit. The exit
// code is 0 when each case passes, 1 when a case fails, and 2 for an unknown name.
//
//   dotnet run -c Release --project eng/long-cases -- [<case> ...]
//
// Each case gives null, or the reason of its failure. A row adds its cases here.
Dictionary<string, Func<string?>> cases = new(StringComparer.Ordinal)
{
    ["GND-19"] = ShockLaw,
};

var unknown = args.Where(name => !cases.ContainsKey(name)).ToArray();
if (unknown.Length > 0)
{
    Console.Error.WriteLine($"Unknown: {string.Join(", ", unknown)}. The cases are: {string.Join(", ", cases.Keys)}.");
    return 2;
}

var commit = Git("rev-parse", "--short", "HEAD") + (Git("status", "--porcelain").Length > 0 ? " with changes" : "");
var failed = 0;
foreach (var name in args.Length > 0 ? args : [.. cases.Keys])
{
    var watch = Stopwatch.StartNew();
    string? fault;
    try
    {
        fault = cases[name]();
    }
    catch (Exception ex)
    {
        fault = $"{ex.GetType().Name}: {ex.Message}";
    }

    failed += fault is null ? 0 : 1;
    Console.WriteLine(FormattableString.Invariant(
        $"{(fault is null ? "pass" : "FAIL")}  {name}  {watch.Elapsed.TotalSeconds:F1} s  {Process.GetCurrentProcess().PeakWorkingSet64 / 1048576} MB  {commit}  {fault}").TrimEnd());
}

return failed > 0 ? 1 : 0;

// The case GND-19 (row S7.1): the pushes of 30,000 random shocks. The case permits ten with no solution. The two
// weights of the solver leave none, so one is a step back. Each solved one follows the law and gives no energy.
static string? ShockLaw()
{
    var shocks = new RandomShocks();
    var open = new List<int>();
    for (var i = 1; i <= 30000; i++)
    {
        var shock = shocks.Next();
        if (shock.Fault(out var isSolved) is { } fault)
            return $"shock {i}: {fault}";
        if (!isSolved)
            open.Add(i);
    }
    return shocks.State != 107873666 ? $"the row of random numbers ends at {shocks.State}"
        : open.Count > 0 ? $"{open.Count} shocks have no solution: {string.Join(", ", open)}" : null;
}

static string Git(params string[] arguments)
{
    using var git = Process.Start(new ProcessStartInfo("git", arguments) { RedirectStandardOutput = true })!;
    var text = git.StandardOutput.ReadToEnd().Trim();
    git.WaitForExit();
    return git.ExitCode == 0 ? text : throw new InvalidOperationException("Git gives no commit. Run this program in the folder of the repository.");
}
