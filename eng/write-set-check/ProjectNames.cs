namespace WriteSetCheck;

// The names of the projects that the judge and the gates read as text, while the rename of the row P0.286 is not complete
// (ADR-0294). Each list gives the old name first, then the new name. The pipeline builds the judge from main, so the judge of
// the old main reads the commit that renames, and the judge of the new main reads a commit of before. The script
// eng/rename/rename.js does not change this file. The last merge of the row removes each old name from it.
public static class ProjectNames
{
    // The start of the name of each project of the design side.
    public static readonly IReadOnlyList<string> DesignPrefixes = ["Engine.", "Design."];

    // The project that holds the gates.
    public static readonly IReadOnlyList<string> GateProjects = ["Engine.Tests", "Design.Tests"];

    // The project whose public shape needs a decision.
    public static readonly IReadOnlyList<string> ContractsProjects = ["Engine.Contracts", "Design.Contracts"];

    // The project file of each test project of the solution; MSBuild reads the case of a path as the file system does.
    public static readonly IReadOnlySet<string> TestProjectFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Engine.Tests/Engine.Tests.csproj",
        "3DEngine.Tests/3DEngine.Tests.csproj",
        "3DEngine.ImageTests/3DEngine.ImageTests.csproj",
        "Design.Tests/Design.Tests.csproj",
        "Client.Core.Tests/Client.Core.Tests.csproj",
        "Client.App.Tests/Client.App.Tests.csproj",
    };

    public static bool IsDesignProject(string project)
        => DesignPrefixes.Any(prefix => project.StartsWith(prefix, StringComparison.Ordinal));

    // True when the path is under one of the projects, in the folder that "below" names; an empty text names the project itself.
    public static bool IsUnder(string file, IEnumerable<string> projects, string below = "")
        => projects.Any(project => file.StartsWith($"{project}/{below}", StringComparison.Ordinal));
}
