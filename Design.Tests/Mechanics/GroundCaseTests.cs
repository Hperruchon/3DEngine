using Design.Tests.Governance;

namespace Design.Tests.Mechanics;

// ADR-0402 item 8 (row S7.0, TASK-0808): the expected answers of the ground, the shocks and the walk. No code of the ground exists yet, so this
// test holds the files only: each one has its name, its rows and its answers, and each planted error names an answer and misses it.
public sealed class GroundCaseTests
{
    private static readonly string Folder = RepositoryFiles.Path("Design.Tests", "Mechanics", "Cases", "Ground");

    [Fact]
    public void Each_Planted_Error_Misses_The_Answer_That_It_Names()
    {
        var files = Directory.GetFiles(Folder, "*.json").Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(50, files.Length);
        var faults = ExpectedCaseFiles.Faults(files);
        Assert.True(faults.Length == 0, string.Join("\n", faults));
    }
}
