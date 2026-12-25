namespace WriteSetCheck;

// The names of the projects that the judge and the gates read as text (ADR-0294). A filter on a name that no project has finds
// nothing and passes, so WriteSetJudgeTests checks that each project exists.
public static class ProjectNames
{
    // The start of the name of each project of the design side.
    public const string DesignPrefix = "Design.";

    // The project that holds the gates.
    public const string GateProject = "Design.Tests";

    // The project whose public shape needs a decision.
    public const string ContractsProject = "Design.Contracts";

    // The project file of each test project of the solution; MSBuild reads the case of a path as the file system does.
    public static readonly IReadOnlySet<string> TestProjectFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Design.Tests/Design.Tests.csproj",
        "Client.Core.Tests/Client.Core.Tests.csproj",
        "Client.App.Tests/Client.App.Tests.csproj",
    };

    public static bool IsDesignProject(string project) => project.StartsWith(DesignPrefix, StringComparison.Ordinal);

    public static bool IsGateProjectFile(string file) => file.StartsWith(GateProject + "/", StringComparison.Ordinal);
}
