using System.Text.RegularExpressions;
using Xunit;

namespace Engine.Tests.Governance;

// The gate for the objectives in docs/CHARTER.md. CLAUDE.md cited "Objective 11"
// and docs/roadmap.md cited "Objective 15" for weeks, and no file defined either
// number. The owner confirmed the twenty objectives on 2026-09-20, but the list
// lived only in the transcript of that session. TASK-0029 recorded it.
//
// A citation that names no objective is a statement about the repository that
// did not come from the repository. This gate makes that condition loud.
//
// Row P0.219 (TASK-0534, ADR-0213 item 16): the owner chose the words of objective 21,
// the work of a person with an agent. Until TASK-0534 the gate read a citation in the
// singular only, so "Objectives 9 and 11" passed with no check, and the list "Next" of
// the roadmap could say "No objective yet".
public class ObjectiveReferenceGateTests
{
    private const int ObjectiveCount = 21;

    private const string ObjectivesHeading = "## The twenty-one objectives";

    private static readonly Regex Item = new(@"^(\d+)\. ", RegexOptions.Compiled | RegexOptions.Multiline);

    // "Objective 11" and "objective 11", but not "anti-objective 11". A citation in the
    // plural gives each of its numbers: "Objectives 9 and 11", "objectives 5, 12",
    // "Objectives 17 to 20".
    private static readonly Regex ObjectiveCitation = new(
        @"(?<![Aa]nti-)\b[Oo]bjectives? (\d+(?:(?:, | and | or | to )\d+\b)*)\b", RegexOptions.Compiled);

    private static readonly Regex Number = new(@"\d+", RegexOptions.Compiled);

    // An item of a list: "- R47 — ..." or "1. K33 — ...". A line with an indent continues it.
    private static readonly Regex ListItem = new(@"^(- |\d+\. )", RegexOptions.Compiled);

    private static readonly Regex AntiObjectiveCitation = new(
        @"\b[Aa]nti-objective (\d+)\b", RegexOptions.Compiled);

    [Fact]
    public void The_Charter_Numbers_Each_Objective_In_Order()
    {
        var numbers = Numbers(Section(Charter(), ObjectivesHeading));

        Assert.True(
            numbers.SequenceEqual(Enumerable.Range(1, ObjectiveCount)),
            $"docs/CHARTER.md, section \"{ObjectivesHeading[3..]}\", must number each objective from 1 to "
            + $"{ObjectiveCount} in order. Found: {string.Join(", ", numbers)}");
    }

    [Fact]
    public void Each_Cited_Objective_Exists()
    {
        var known = Numbers(Section(Charter(), ObjectivesHeading)).ToHashSet();
        var problems = Citations(ObjectiveCitation, known, "objective");

        Assert.True(
            problems.Count == 0,
            "A document cites an objective that docs/CHARTER.md does not define. Correct the number, "
            + "or record the objective with a decision from the owner.\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void Each_Cited_Anti_Objective_Exists()
    {
        var known = Numbers(Section(Charter(), "## Anti-objectives")).ToHashSet();
        var problems = Citations(AntiObjectiveCitation, known, "anti-objective");

        Assert.True(
            problems.Count == 0,
            "A document cites an anti-objective that docs/CHARTER.md does not define.\n  "
            + string.Join("\n  ", problems));
    }

    // Row P0.219 (G12 item 9 A of 2026-12-06): each pending row of the order cites its
    // objectives. A row of track 0 says "Track 0" in place of an objective.
    [Fact]
    public void Each_Line_Of_The_List_Next_Cites_An_Objective()
    {
        var problems = NextItems()
            .Where(item => !ObjectiveCitation.IsMatch(item) && !item.Contains("Track 0", StringComparison.Ordinal))
            .Select(item => item.Length > 80 ? item[..80] + "..." : item)
            .ToList();

        Assert.True(
            problems.Count == 0,
            "docs/roadmap.md, section \"Order\", list \"Next\": each line must cite an objective of docs/CHARTER.md, "
            + "or say \"Track 0\".\n  " + string.Join("\n  ", problems));
    }

    // Finding T218 of the codebase review of 2026-12-18 (b) (TASK-0600): the test above joins the lines of an item, but
    // Each_Cited_Objective_Exists reads one line at a time. A citation "Objective" at the end of a line and its number on the next
    // line met the rule of the test above, and no test checked the number. This test checks each number of each joined item.
    [Fact]
    public void Each_Objective_That_The_List_Next_Cites_Exists()
    {
        var known = Numbers(Section(Charter(), ObjectivesHeading)).ToHashSet();
        var problems = NextItems()
            .SelectMany(item => ObjectiveCitation.Matches(item)
                .SelectMany(match => Number.Matches(match.Groups[1].Value).Select(digits => int.Parse(digits.Value)))
                .Where(number => !known.Contains(number))
                .Select(number => $"objective {number} in \"{(item.Length > 60 ? item[..60] + "..." : item)}\""))
            .ToList();

        Assert.True(
            problems.Count == 0,
            "docs/roadmap.md, section \"Order\", list \"Next\": an item cites an objective that docs/CHARTER.md does not define.\n  "
            + string.Join("\n  ", problems));
    }

    // Each item of the lists of the subsection "### Next" of the section "## Order", with its
    // lines of continuation joined.
    private static List<string> NextItems()
    {
        var lines = RepositoryFiles.Read("docs", "roadmap.md").Replace("\r", string.Empty).Split('\n');
        var order = Array.FindIndex(lines, l => l == "## Order");
        Assert.True(order >= 0, "docs/roadmap.md has no heading \"## Order\".");
        var start = Array.FindIndex(lines, order, l => l == "### Next");
        Assert.True(start >= 0, "docs/roadmap.md, section \"Order\", has no heading \"### Next\".");

        var items = new List<string>();
        string? current = null;
        for (var i = start + 1; i < lines.Length && !lines[i].StartsWith('#'); i++)
        {
            if (ListItem.IsMatch(lines[i]))
            {
                if (current is not null)
                    items.Add(current);
                current = lines[i];
            }
            else if (current is not null && lines[i].StartsWith(' '))
            {
                current += " " + lines[i].Trim();
            }
            else
            {
                if (current is not null)
                    items.Add(current);
                current = null;
            }
        }

        if (current is not null)
            items.Add(current);
        Assert.True(items.Count > 0, "docs/roadmap.md, section \"Order\", list \"Next\" has no item.");
        return items;
    }

    private static List<string> Citations(Regex citation, HashSet<int> known, string kind)
    {
        var problems = new List<string>();

        foreach (var file in Documents())
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                foreach (Match match in citation.Matches(lines[i]))
                {
                    foreach (Match digits in Number.Matches(match.Groups[1].Value))
                    {
                        var number = int.Parse(digits.Value);
                        if (!known.Contains(number))
                            problems.Add($"{RepositoryFiles.Relative(file)}:{i + 1} cites {kind} {number}");
                    }
                }
            }
        }

        return problems;
    }

    // Each document that a person or an agent reads for a decision. The archive
    // is excluded, because its header forbids its use.
    private static IEnumerable<string> Documents()
    {
        yield return RepositoryFiles.Path("CLAUDE.md");

        foreach (var root in new[] { "docs", "tasks" })
        {
            foreach (var file in Directory.EnumerateFiles(RepositoryFiles.Path(root), "*.md", SearchOption.AllDirectories))
            {
                if (!RepositoryFiles.Relative(file).StartsWith("docs/archive/", StringComparison.Ordinal))
                    yield return file;
            }
        }
    }

    private static string Charter() => RepositoryFiles.Read("docs", "CHARTER.md");

    // The text from a level-2 heading to the next level-2 heading.
    private static string Section(string text, string headingStart)
    {
        var lines = text.Replace("\r", string.Empty).Split('\n');
        var start = Array.FindIndex(lines, l => l.StartsWith(headingStart, StringComparison.Ordinal));
        Assert.True(start >= 0, $"docs/CHARTER.md has no heading that starts with \"{headingStart}\".");

        var end = Array.FindIndex(lines, start + 1, l => l.StartsWith("## ", StringComparison.Ordinal));
        return string.Join("\n", lines[(start + 1)..(end < 0 ? lines.Length : end)]);
    }

    private static List<int> Numbers(string section)
        => Item.Matches(section).Select(m => int.Parse(m.Groups[1].Value)).ToList();
}
