using Design.Contracts.Geometry;

namespace Design.Tests.Scenarios;

// ADR-0244 item 3 (phase P28, TASK-0557): the report of the program eng/scenario-run. The program gives its arguments, the
// console, the fixtures, the native backend and the setting of the robot files; the tests give their own, so the program holds
// no logic of its own. The exit code is 0 when each criterion passes, 1 when a criterion fails, and 2 for a wrong use.
internal static class ScenarioReport
{
    public const string RobotFilesOption = "--robot-files";

    public static async Task<int> Run(
        IReadOnlyList<string> args,
        TextWriter output,
        IReadOnlyList<Scenario> scenarios,
        Func<IGeometryBackend> backends,
        string? robotFilesSetting)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(scenarios);
        var robotFiles = robotFilesSetting;
        var wrong = args.Count is not (1 or 3);
        if (args.Count == 3)
        {
            wrong |= args[1] != RobotFilesOption;
            robotFiles = args[2];
        }

        if (wrong)
            return Usage(output, scenarios);
        if (scenarios.FirstOrDefault(scenario => scenario.Name == args[0]) is not { } chosen)
        {
            await output.WriteLineAsync($"No scenario has the name '{args[0]}'.");
            return Usage(output, scenarios);
        }

        if (chosen.NeedsRobotFiles && (string.IsNullOrEmpty(robotFiles) || !Directory.Exists(robotFiles)))
        {
            await output.WriteLineAsync($"The scenario {chosen.Name} reads the robot files of the owner. Give their folder with "
                + $"{RobotFilesOption} <folder> or the setting {ScenarioHarness.RobotFilesSetting}.");
            return 2;
        }

        var folder = Directory.CreateTempSubdirectory("3de-scenario-").FullName;
        IReadOnlyList<ScenarioOutcome> outcomes;
        try
        {
            outcomes = await ScenarioHarness.Run(chosen, backends, folder, robotFiles);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }

        foreach (var outcome in outcomes)
            await output.WriteLineAsync($"{(outcome.Passed ? "pass" : "FAIL")}  {outcome.Criterion}{(outcome.Detail.Length > 0 ? $": {outcome.Detail}" : "")}");
        var failed = outcomes.Count(outcome => !outcome.Passed);
        await output.WriteLineAsync($"{chosen.Name} ({chosen.Row}): {outcomes.Count} criteria, {failed} failed");
        return failed == 0 ? 0 : 1;
    }

    private static int Usage(TextWriter output, IReadOnlyList<Scenario> scenarios)
    {
        output.WriteLine($"Use: dotnet run --project eng/scenario-run -- <scenario> [{RobotFilesOption} <folder>]");
        output.WriteLine("The scenarios: " + string.Join(", ", scenarios.Select(scenario => $"{scenario.Name} ({scenario.Row})")));
        return 2;
    }
}
