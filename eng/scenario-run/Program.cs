using System.Reflection;
using Design.Geometry.Manifold;
using Design.Tests.Scenarios;

// ADR-0244 item 3 (phase P28, TASK-0557): builds one scenario of the harness on the native backend and prints one line for each
// criterion, "pass" or "FAIL", and a last line with the count. The exit code is 0 when each criterion passes, 1 when a criterion
// fails, and 2 for a wrong use. The scenario "sixpack" reads the robot files of the owner, from the option or the setting
// ENGINE_ROBOT_FILES.
//
//   dotnet run --project eng/scenario-run -- <bookcase | lamp | sixpack> [--robot-files <folder>]
//   dotnet run --project eng/scenario-run -- <box-1-set-3 | hinge-box-set-3> [--commands] [good | 1-A]     (row B5.9: a later set of the stop of the boxes)
//   dotnet run --project eng/scenario-run -- <machines-set-1 | machines-set-2>     (row S3.12: the two sets of the stop of the machines)
//   dotnet run --project eng/scenario-run -- faulty-machines [--commands]     (row S6.7: ten faulty machines and three good ones)
// The judge of a later set reads the solids of the engine, which only the test project may see. So the program runs the judge in the
// built test project: build the solution first.
if (args is [var set, ..] && (set == "faulty-machines" || set.Contains("-set-", StringComparison.Ordinal)))
{
    var tests = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory.Replace(Path.Combine("eng", "scenario-run"), "Design.Tests"), "Design.Tests.dll"));
    if (set == "faulty-machines")
        return await (Task<int>)Assembly.LoadFrom(tests).GetType("Design.Tests.Scenarios.FaultyMachines", throwOnError: true)!.GetMethod("Run")!.Invoke(null, [args.Contains("--commands"), Console.Out])!;
    var machines = set.StartsWith("machines-", StringComparison.Ordinal);
    var judge = Assembly.LoadFrom(tests).GetType("Design.Tests.Scenarios." + (machines ? "MachineSet" : "SecondSet"), throwOnError: true)!.GetMethod("Run")!;
    return await (Task<int>)judge.Invoke(null, machines ? [set, Console.Out] : [set, args.Contains("--commands"), args.Skip(1).FirstOrDefault(arg => arg != "--commands"), Console.Out])!;
}

return await ScenarioReport.Run(args, Console.Out, ScenarioFixtures.All, () => new ManifoldGeometryBackend(),
    Environment.GetEnvironmentVariable(ScenarioHarness.RobotFilesSetting));
