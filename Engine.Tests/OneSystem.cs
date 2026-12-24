namespace Engine.Tests;

// The owner, 2026-12-20, Q1 A (TASK-0614): the job "Gate" runs some tests on Ubuntu only, so the runners of Windows and macOS
// finish sooner. Two kinds of tests run there only:
// - each test of the namespace Engine.Tests.Governance, because a gate reads the files of the repository, and the files are
//   the same on each system;
// - each test with the trait below, which is in the list Members: the slowest tests of the engine, each above about 30
//   seconds on a computer of the owner, and the registry gate of the diagnostic codes, which reads files too.
// The filter of the step "Test" in .github/workflows/ci.yml excludes them off Linux. OneSystemListTests holds the list and the
// filter, so a new member needs a change of this file.
internal static class OneSystem
{
    public const string Trait = "Systems";

    public const string Linux = "Linux";

    // The filter of the step "Test" off Linux.
    public const string Filter = "FullyQualifiedName!~.Governance.&Systems!=Linux";

    // The filter on Linux, and of the quick check of the PC: the gates that the program eng/repo-gates runs do not run a second
    // time (ADR-0290). That program compiles each file *GateTests.cs of Governance and the registry gate of the codes.
    public const string LinuxFilter = "(FullyQualifiedName!~.Governance.|FullyQualifiedName!~GateTests.)&FullyQualifiedName!~.DiagnosticsRegistryGateTests.";

    // Each member with the trait: a class, or a class and a method.
    public static readonly string[] Members =
    [
        "Engine.Tests.Assembly.BookcaseScenarioTests.A_Stale_Proposal_Asks_Again_Only_When_Its_Result_Differs",
        "Engine.Tests.Commands.PrimitiveSizeTests.A_New_Diameter_Of_The_Collar_Rebuilds_The_Knob_And_The_Check_Reads_It",
        "Engine.Tests.Diagnostics.DiagnosticsRegistryGateTests",
        "Engine.Tests.Drawing.SectionCutTests.The_Cut_By_A_Plane_Gives_The_Section_Of_The_Subtract_Of_A_Box",
        "Engine.Tests.Http.PoseSequenceTests.Twenty_Poses_Through_The_Preview_Give_The_Overlap_Of_One_Pose_And_Change_Nothing",
        "Engine.Tests.Queries.CheckInterferenceQueryTests.Two_Spheres_Apart_Need_Few_Tests_And_A_Check_Stops_At_Its_Limit",
        "Engine.Tests.Queries.MeasureQueryTests.A_Cone_Or_A_Sphere_Through_A_Plate_Gives_The_Volume_Of_The_Curve",
        "Engine.Tests.Scenarios.ScenarioHarnessTests.The_Lamp_Support_Meets_Each_Criterion",
    ];
}
