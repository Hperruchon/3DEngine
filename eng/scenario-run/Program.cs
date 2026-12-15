using Engine.Geometry.Manifold;
using Engine.Tests.Scenarios;

// ADR-0244 item 3 (phase P28, TASK-0557): builds one scenario of the harness on the native backend and prints one line for each
// criterion, "pass" or "FAIL", and a last line with the count. The exit code is 0 when each criterion passes, 1 when a criterion
// fails, and 2 for a wrong use. The scenario "sixpack" reads the robot files of the owner, from the option or the setting
// ENGINE_ROBOT_FILES.
//
//   dotnet run --project eng/scenario-run -- <bookcase | lamp | sixpack> [--robot-files <folder>]
return await ScenarioReport.Run(args, Console.Out, ScenarioFixtures.All, () => new ManifoldGeometryBackend(),
    Environment.GetEnvironmentVariable(ScenarioHarness.RobotFilesSetting));
