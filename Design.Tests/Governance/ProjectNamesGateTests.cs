using System.Text.RegularExpressions;
using Xunit;

namespace Design.Tests.Governance;

// The gate of ADR-0294 (row P0.286, TASK-0654): a name says what the project or the class does. The rename changed each old name
// one time. A new file with an old name, copied from an old commit or from memory, would bring two names for one thing.
public class ProjectNamesGateTests
{
    // The places that hold an old name for a reason, each with the reason.
    private static readonly string[] PermittedFiles =
    [
        "Design.Tests/Governance/ProjectNamesGateTests.cs", // the patterns below
        "docs/adr/0294-names-that-say-what-is-done.md",     // the decision
        "tasks/TASK-0654-names-that-say-what-is-done.md",   // the task
    ];

    // The old projects of a person, and the packages.
    private static readonly string[] PermittedFolders = ["testdata/", "nuget/"];

    // The package of Manifold keeps its old name until the new binaries are accepted (R-0109). Remove this line and its use then.
    private static readonly Regex PermittedPackage = new(@"(?<![A-Za-z0-9_])Engine\.Geometry\.Manifold\.Native(?![;A-Za-z0-9_]|\.[A-Za-z])", RegexOptions.Compiled);

    // The words of ADR-0294 item 8 say nothing about the purpose of a class.
    private static readonly Regex EmptyWord = new(
        @"\b(?:class|struct|interface|enum|record(?:\s+(?:class|struct))?)\s+(\w*(?:Helpers?|Managers?|Utils?|Utilities|Common|Misc))\b", RegexOptions.Compiled);

    // A name with a version is a file of an old package, and "IThreeDEngine" left the code before the rename: records name them.
    private static readonly Regex Old = new(
        @"(?:(?<![A-Za-z0-9_])|(?<=\\[nrt0]|%0A))Engine(?:\\*\.|%2E)(?=[A-Z*({""'`$])(?!Geometry\.Manifold\.Native\.[0-9]|Native\.DearImGui\.[0-9])"
        + @"|(?<!\bI)ThreeDEngine"
        + @"|(?<![A-Za-z0-9_])3DEngine(?:\\*\.|%2E)(?=[A-Za-z*({""'`$])(?!sln|lnk|files\.)"
        + @"|(?<![A-Za-z0-9_/\\>)-])3DEngine[/\\](?!assets|unsaved|projects)"
        + @"|--project 3DEngine(?![A-Za-z0-9_])"
        + @"|(?<=(?:Design|Client)\.[A-Za-z.]+`?, `?)3DEngine(?![A-Za-z0-9_.:/\\])"
        + @"|(?<![A-Za-z0-9_./\\])3DEngine(?=`?, `?(?:Design|Client)\.[A-Z]| --[a-z])"
        + @"|engine-api-http|(?<![A-Za-z0-9_])engine\.(?:dll|exe)|(?<![A-Za-z0-9_])Engine:(?:Asset|Document)Folder"
        + @"|DesktopEngineHost|DesktopUi|ServerEngine|EngineWait|EngineHost|EngineKit|EngineSurface|HeadlessClients",
        RegexOptions.Compiled);

    [Fact]
    public void No_File_Holds_An_Old_Name_Of_A_Project_Or_A_Type()
    {
        var files = Files();
        Assert.Contains(PermittedFiles[0], files);

        var offences = new List<string>();
        foreach (var file in files.Where(file => !PermittedFiles.Contains(file) && !PermittedFolders.Any(folder => file.StartsWith(folder, StringComparison.Ordinal))))
        {
            if (Old.IsMatch(file))
                offences.Add($"{file}: the path");
            var text = File.ReadAllText(RepositoryFiles.Path(file.Split('/')));
            if (!text.AsSpan(0, Math.Min(8000, text.Length)).Contains('\0'))
                offences.AddRange(OldNames(file, text));
        }

        Assert.True(offences.Count == 0,
            "ADR-0294: a name says what the project or the class does. docs/design/registry.md, section 2.1, gives the new name of each old one:\n  " + string.Join("\n  ", offences.Take(50)));
    }

    [Fact]
    public void No_Type_Has_A_Name_That_Says_Nothing()
    {
        var sources = Files().Where(file => file.EndsWith(".cs", StringComparison.Ordinal) && file != PermittedFiles[0]).ToList();
        Assert.True(sources.Count > 500, $"The gate read {sources.Count} files only.");
        var offences = sources.SelectMany(file => EmptyNames(File.ReadAllText(RepositoryFiles.Path(file.Split('/')))).Select(name => $"{file}: {name}")).ToList();

        Assert.True(offences.Count == 0, "ADR-0294 item 8: give the class a name that says its purpose:\n  " + string.Join("\n  ", offences));
    }

    [Theory]
    [InlineData("using Engine.Core;", true)]
    [InlineData("the file `3DEngine.App/Ui/Pad.cs`", true)]
    [InlineData("--project 3DEngine", true)]
    [InlineData("- 3DEngine/Program.cs", true)]
    [InlineData("new DesktopUi()", true)]
    [InlineData("Areas: Client.App, 3DEngine, Client.Android.", true)]
    [InlineData("`3DEngine --file <path>` opens the file", true)]
    [InlineData("<local application data>/3DEngine/assets", false)]
    [InlineData("\"3DEngine\", \"unsaved\"", false)]
    [InlineData("3DEngine.sln", false)]
    [InlineData("The engine reads the file. Engine code knows no process.", false)]
    [InlineData("nuget/Engine.Geometry.Manifold.Native.3.5.2.1.nupkg", false)]
    [InlineData("<PackageReference Include=\"Engine.Geometry.Manifold.Native\" Version=\"3.5.2.2\" />", false)]
    [InlineData("using Engine.Geometry.Manifold.Native;", true)]
    [InlineData("typeof(Engine.Geometry.Manifold.Native.ManifoldNative)", true)]
    public void The_Gate_Finds_An_Old_Name_Only(string line, bool offence) => Assert.Equal(offence, OldNames("a.md", line).Any());

    [Theory]
    [InlineData("| P0.280 | Project `Engine.Values` | P0.272, P0.286 |", true)]
    [InlineData("  [\"S1.1\",\"`Engine.Core/`\",[\"P0.286\"]],", true)]
    [InlineData("| P0.286 | `Engine.*` becomes `Design.*` |", false)]
    [InlineData("P0.286 changes `Engine.*`", false)]
    public void The_Plan_Gives_An_Old_Name_On_The_Row_Of_The_Rename_Only(string line, bool offence) => Assert.Equal(offence, OldNames("docs/design/order.md", line).Any());

    [Theory]
    [InlineData("internal static class BodyHelper", true)]
    [InlineData("public sealed record struct PartUtils(int A);", true)]
    [InlineData("internal sealed class BodyTurn", false)]
    public void The_Gate_Finds_A_Name_That_Says_Nothing(string line, bool offence) => Assert.Equal(offence, EmptyNames(line).Any());

    private static List<string> Files() => DependencyDirectionGateTests.TrackedFiles().Where(file => File.Exists(RepositoryFiles.Path(file.Split('/')))).ToList();

    private static IEnumerable<string> EmptyNames(string source)
        => source.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .SelectMany(line => EmptyWord.Matches(line)).Select(match => match.Groups[1].Value);

    // The table of the names in the plan, and the lines of the plan on the row P0.286, give the old names. The line of another row that
    // only needs P0.286 does not: its task would make a file with the old name.
    private static readonly Regex OtherRow = new(@"^(?:\| |\s*\["")(?!P0\.286\b)(?:P0\.|B|S)[0-9]+[0-9.]*\b", RegexOptions.Compiled);

    private static IEnumerable<string> OldNames(string file, string text)
    {
        var plan = file.StartsWith("docs/design/", StringComparison.Ordinal) || file == "docs/roadmap.md";
        var table = false;
        var number = 0;
        foreach (var line in text.Split('\n'))
        {
            number++;
            if (file == "docs/design/registry.md" && line.StartsWith('#'))
                table = line.StartsWith("### 2.1 ", StringComparison.Ordinal);
            if (file == "docs/design/review-2026-12-24.md" && line.StartsWith('#'))
                table = Regex.IsMatch(line, @"P0\.286|[Ss]ection 2\.1|trap 1");
            if (!table && !(plan && line.Contains("P0.286", StringComparison.Ordinal) && !OtherRow.IsMatch(line)) && Old.Match(PermittedPackage.Replace(line, "")) is { Success: true } match)
                yield return $"{file}:{number}: {match.Value}";
        }
    }
}
