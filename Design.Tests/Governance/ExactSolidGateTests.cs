using System.Text.RegularExpressions;
using Xunit;

namespace Design.Tests.Governance;

// The question "has this body an exact solid" has one member, ExactSolid.HasExactSolid (R-0500, TASK-1651). Before it, 23
// files of Design.Core compared the kind of a body with the kind of the import step, and no test named a forgotten one when a
// second step made a body with no exact solid. The gate refuses that constant, and the text of the kind, in each C# file of
// each project that is not a test project, outside the step itself and the member.
public class ExactSolidGateTests
{
    private static readonly string[] Allowed =
        ["Design.Core/Commands/ImportStlCommandHandler.cs", "Design.Core/ExactSolid.cs"];

    private static readonly Regex MeshKindName = new(@"\bMeshKind\b|""Mesh""", RegexOptions.Compiled);

    [Fact]
    public void Only_The_Import_Step_And_The_Member_Name_The_Kind_Of_A_Mesh_Body()
    {
        var places = Directory.EnumerateDirectories(RepositoryFiles.Root)
            .Where(folder => !Path.GetFileName(folder).StartsWith('.') && !folder.EndsWith(".Tests", StringComparison.Ordinal))
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
            .Select(RepositoryFiles.Relative)
            .Where(file => !file.Contains("/obj/", StringComparison.Ordinal) && !file.Contains("/bin/", StringComparison.Ordinal))
            .SelectMany(file => File.ReadLines(RepositoryFiles.Path(file))
                .Select((text, index) => (File: file, Line: index + 1, Text: text))
                .Where(line => MeshKindName.IsMatch(line.Text)))
            .ToArray();

        // A scan that reads nothing proves nothing: each permitted file must be found.
        Assert.Equal(Allowed, places.Select(place => place.File).Where(Allowed.Contains).Distinct().Order(StringComparer.Ordinal));

        var wrong = places.Where(place => !Allowed.Contains(place.File)).Select(place => $"{place.File}:{place.Line}").ToArray();
        Assert.True(
            wrong.Length == 0,
            "Ask a body for its exact solid with HasExactSolid (Design.Core/ExactSolid.cs), not with the kind of the import step:\n  "
            + string.Join("\n  ", wrong));
    }
}
