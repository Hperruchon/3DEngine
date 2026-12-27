using System.Reflection;
using Design.Geometry.Manifold;
using Design.Tests.Scenarios;

// ADR-0244 item 3 (phase P28, TASK-0557): builds one scenario of the harness on the native backend and prints one line for each
// criterion, "pass" or "FAIL", and a last line with the count. The exit code is 0 when each criterion passes, 1 when a criterion
// fails, and 2 for a wrong use. The scenario "sixpack" reads the robot files of the owner, from the option or the setting
// ENGINE_ROBOT_FILES.
//
//   dotnet run --project eng/scenario-run -- <bookcase | lamp | sixpack> [--robot-files <folder>]
//   dotnet run --project eng/scenario-run -- <box-1-set-2 | hinge-box-set-2> [--commands]     (row B5.9: the second set of the stop of the boxes)
// The judge of a second set reads the solids of the engine, which only the test project may see. So the program runs the judge in the
// built test project: build the solution first.
if (args is [var set, ..] && set.EndsWith("-set-2", StringComparison.Ordinal))
{
    var tests = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory.Replace(Path.Combine("eng", "scenario-run"), "Design.Tests"), "Design.Tests.dll"));
    var judge = Assembly.LoadFrom(tests).GetType("Design.Tests.Scenarios.SecondSet", throwOnError: true)!.GetMethod("Run")!;
    return await (Task<int>)judge.Invoke(null, [set, args is [_, "--commands"], Console.Out])!;
}

return await ScenarioReport.Run(args, Console.Out, ScenarioFixtures.All, () => new ManifoldGeometryBackend(),
    Environment.GetEnvironmentVariable(ScenarioHarness.RobotFilesSetting));
