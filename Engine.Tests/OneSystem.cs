namespace Engine.Tests;

// The owner, 2026-12-20, Q1 A (TASK-0614): the job "Gate" runs some tests on Ubuntu only, so the runners of Windows and macOS
// finish sooner. Two kinds of tests run there only:
// - each test of the namespace Engine.Tests.Governance, because a gate reads the files of the repository, and the files are
//   the same on each system;
// - each test with the trait below, which is in the list Members: the registry gate of the diagnostic codes, which reads files
//   too. The slow tests of the engine that were in this list are gone (TASK-0645).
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
        "Engine.Tests.Diagnostics.DiagnosticsRegistryGateTests",
    ];
}
