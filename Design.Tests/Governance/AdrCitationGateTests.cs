using System.Text.RegularExpressions;

namespace Design.Tests.Governance;

// A code file cites an ADR that exists (finding T171 of the codebase review of 2026-11-07 (b), TASK-0272). Until ADR-0823
// this gate also held each citing file in a list of files of the ADR (finding T167, TASK-0263).
public class AdrCitationGateTests
{
    // The first ADR that this rule holds.
    private const int FirstAdr = 82;

    private static readonly Regex Citation = new(@"ADR-(\d{4})", RegexOptions.Compiled);

    // Finding T171 of the codebase review of 2026-11-07 (b) (TASK-0272): the shaders and the PowerShell files cite ADRs too.
    private static readonly string[] CodeExtensions = [".cs", ".csproj", ".js", ".sh", ".yml", ".props", ".targets", ".frag", ".vert", ".ps1"];

    // A worktree of another session under .claude/ is a copy of another commit, not a part of this checkout (TASK-0641).
    private static readonly string[] SkippedFolders = [".git", ".claude", "bin", "obj", "node_modules", "docs", "tasks"];

    [Fact]
    public void Each_Code_File_That_Cites_An_Adr_From_0082_Cites_One_That_Exists()
    {
        var files = CodeFiles(RepositoryFiles.Root)
            .Select(path => (Path: RepositoryFiles.Relative(path), Text: File.ReadAllText(path)))
            .ToArray();
        var offences = Offences(files, AdrNumbers());

        Assert.True(files.Length > 0, "No code file was read.");
        Assert.True(offences.Count == 0, "A code file cites an ADR that has no file (finding T171).\n  " + string.Join("\n  ", offences));
    }

    // Faults that the rule must see, and cases that it must not see: an ADR before 0082 is not held, and a test project is not
    // read.
    [Fact]
    public void A_Citation_Of_A_Record_With_No_File_Is_An_Offence()
    {
        (string, string)[] files =
        [
            ("Design.Core/Import/StlReader.cs", "// ADR-0083 item 3"),
            ("Design.Core/Queries/GetFacesQueryHandler.cs", "// ADR-0077 item 6"),
            ("Design.Tests/Import/StlImportTests.cs", "// ADR-9999 item 3"),
            ("Client.Vulkan/Shaders/ui.frag", "// ADR-9999 item 1"),
        ];

        Assert.Equal(["Client.Vulkan/Shaders/ui.frag cites ADR-9999, which has no file"], Offences(files, new HashSet<string> { "0083" }));
    }

    // TASK-0641: the gate read the worktrees of other sessions, and it failed in the checkout that holds them.
    [Fact]
    public void A_File_In_A_Worktree_Of_Another_Session_Is_Not_Read()
    {
        var root = Path.Combine(Path.GetTempPath(), $"citations-{Guid.NewGuid():N}");
        try
        {
            foreach (var folder in (string[])["Design.Core", ".claude/worktrees/a/Design.Core", "Design.Core/bin"])
                File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(root, folder)).FullName, "A.cs"), "// ADR-0083");
            Assert.Equal([Path.Combine(root, "Design.Core", "A.cs")], CodeFiles(root));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    internal static List<string> Offences(IEnumerable<(string Path, string Text)> files, IReadOnlySet<string> adrs)
    {
        var offences = new List<string>();
        foreach (var (path, text) in files.Where(file => !IsTest(file.Path)))
        {
            foreach (var id in Citation.Matches(text).Select(match => match.Groups[1].Value).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
            {
                if (int.Parse(id, System.Globalization.CultureInfo.InvariantCulture) >= FirstAdr && !adrs.Contains(id))
                    offences.Add($"{path} cites ADR-{id}, which has no file");
            }
        }

        return offences;
    }

    // A test cites a number that no record has, as a case.
    private static bool IsTest(string path) => path.Split('/')[0].EndsWith("Tests", StringComparison.Ordinal);

    // The name of each record starts with its number, and AdrGateTests holds the field id equal to it.
    private static HashSet<string> AdrNumbers()
        => Directory.EnumerateFiles(RepositoryFiles.Path("docs", "adr"), "0*.md")
            .Select(file => Path.GetFileName(file)[..4])
            .ToHashSet(StringComparer.Ordinal);

    private static IEnumerable<string> CodeFiles(string directory)
    {
        foreach (var file in Directory.EnumerateFiles(directory))
        {
            if (CodeExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                yield return file;
        }

        foreach (var folder in Directory.EnumerateDirectories(directory))
        {
            if (SkippedFolders.Contains(Path.GetFileName(folder), StringComparer.OrdinalIgnoreCase))
                continue;
            foreach (var file in CodeFiles(folder))
                yield return file;
        }
    }
}
