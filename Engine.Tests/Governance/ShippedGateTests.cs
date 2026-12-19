using System.Text.RegularExpressions;
using Xunit;

namespace Engine.Tests.Governance;

// The gate of the section "Shipped" of docs/roadmap.md (row P0.218, TASK-0535, G10 A of the
// review of the roadmap of 2026-12-06, ADR-0213 item 14). The roadmap says that a phase that
// is not in "Shipped" is pending. The review found eight done phases with no line there, so
// the roadmap gave a false answer to the question "did this phase ship".
//
// A row is done when its text says "Done at", or when a task with the status Done names the
// row in its field phase: the status of the task file is the authority. The label of a line
// of "Shipped" is the text between "- " and " — ", and it can name more than one row.
public class ShippedGateTests
{
    // A line of "Shipped": "- R48 — ...". The label ends at the first " — ".
    private static readonly Regex ShippedLine = new(@"^- (?<label>.+?) — ", RegexOptions.Compiled);

    // The words that join two rows in one label: "R30h, R30d", "R42 and R44", "P23, then R39".
    private static readonly Regex LabelJoin = new(@", then |, | and | then ", RegexOptions.Compiled);

    // A row of a table of phases: "| P0.218 | ... |".
    private static readonly Regex TableRow = new(@"^\| (?<id>[^|]+?) \|", RegexOptions.Compiled);

    [Fact]
    public void Each_Done_Row_Has_A_Line_In_Shipped()
    {
        var (shipped, rows) = Roadmap();
        var labels = shipped
            .Select(line => ShippedLine.Match(line))
            .Where(match => match.Success)
            .SelectMany(match => LabelJoin.Split(match.Groups["label"].Value))
            .Select(part => part.Trim())
            .ToHashSet(StringComparer.Ordinal);

        var done = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (id, text) in rows)
        {
            if (text.Contains("Done at", StringComparison.Ordinal))
                done.TryAdd(id, "the row says \"Done at\"");
        }

        var rowIds = rows.Select(row => row.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var task in RepositoryFiles.Tasks().Where(task => task.Status == "Done"))
        {
            if (task.Fields.TryGetValue("phase", out var phase) && rowIds.Contains(phase))
                done.TryAdd(phase, $"{task.Id} is Done");
        }

        var problems = done
            .Where(entry => !labels.Contains(entry.Key))
            .Select(entry => $"{entry.Key} ({entry.Value})")
            .ToList();

        Assert.True(
            problems.Count == 0,
            "docs/roadmap.md: each done row must have a line in the section \"Shipped\", \"- <row> — <what shipped>. "
            + "<version>, <task>.\". A phase that is not in \"Shipped\" is pending.\n  " + string.Join("\n  ", problems));
    }

    // Finding T219 of the codebase review of 2026-12-18 (b) (TASK-0597): a task that is Done and whose phase names no row escaped the
    // gate above, because the gate reads only a phase that names a row. For a product phase CodebaseReviewGateTests caught it; a
    // task of track 0 escaped both gates. The phase "governance" names the codebase reviews, which have no row.
    [Fact]
    public void Each_Done_Task_Names_A_Row_In_Its_Phase()
    {
        var (_, rows) = Roadmap();
        var rowIds = rows.Select(row => row.Id).ToHashSet(StringComparer.Ordinal);
        var problems = RepositoryFiles.Tasks()
            .Where(task => task.Status == "Done")
            .Select(task => (task.Id, Phase: task.Fields.GetValueOrDefault("phase", string.Empty)))
            .Where(task => task.Phase != "governance" && !rowIds.Contains(task.Phase))
            .Select(task => $"{task.Id}: the phase \"{task.Phase}\" names no row")
            .ToList();

        Assert.True(
            problems.Count == 0,
            "docs/roadmap.md: the phase of each Done task must name a row of a table of phases, so that the gate of \"Shipped\" "
            + "reads it. Add the row, or correct the phase.\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void Each_Line_Of_Shipped_Has_A_Label()
    {
        var (shipped, rows) = Roadmap();
        var problems = shipped.Where(line => !ShippedLine.IsMatch(line)).ToList();

        Assert.True(shipped.Count > 0, "docs/roadmap.md: the section \"Shipped\" has no line.");
        Assert.True(rows.Count > 0, "docs/roadmap.md has no row of a table of phases.");
        Assert.True(
            problems.Count == 0,
            "docs/roadmap.md, section \"Shipped\": each line must start with \"- <row> — \", so that the gate reads "
            + "its label.\n  " + string.Join("\n  ", problems));
    }

    // The lines of "Shipped" that start an item, and the identifier and the text of each row of a table.
    private static (List<string> Shipped, List<(string Id, string Text)> Rows) Roadmap()
    {
        var lines = RepositoryFiles.Read("docs", "roadmap.md").Replace("\r", string.Empty).Split('\n');
        var start = Array.IndexOf(lines, "## Shipped");
        Assert.True(start >= 0, "docs/roadmap.md has no heading \"## Shipped\".");
        var end = Array.FindIndex(lines, start + 1, line => line.StartsWith("## ", StringComparison.Ordinal));

        var shipped = lines[(start + 1)..(end < 0 ? lines.Length : end)]
            .Where(line => line.StartsWith("- ", StringComparison.Ordinal))
            .ToList();

        var rows = lines
            .Select(line => (Match: TableRow.Match(line), Line: line))
            .Where(row => row.Match.Success)
            .Select(row => (Id: row.Match.Groups["id"].Value.Trim(), Text: row.Line))
            .Where(row => row.Id != "Phase" && !row.Id.StartsWith("---", StringComparison.Ordinal))
            .ToList();

        return (shipped, rows);
    }
}
