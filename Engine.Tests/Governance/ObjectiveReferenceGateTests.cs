using System.Text.RegularExpressions;
using Xunit;

namespace Engine.Tests.Governance;

// The gate for the numbers of the charter. CLAUDE.md cited "Objective 11"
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
//
// ADR-0288 (TASK-0638): the charter of 2026-12-22 has ten promises and no objective. The old
// numbers stay valid, because hundreds of passages cite them. docs/charter-numbers.md gives the
// new place of each one, and this gate reads the numbers there. A new text cites a promise, so the gate also checks the
// number of each cited promise, in English and in French, and a line of the list "Next" can cite a promise.
public class ObjectiveReferenceGateTests
{
    private const int ObjectiveCount = 21;

    private const int AntiObjectiveCount = 16;

    private const int PromiseCount = 10;

    private const string ObjectivesHeading = "## The objectives";

    private const string AntiObjectivesHeading = "## The anti-objectives";

    // A row of a table of docs/charter-numbers.md: the old number, the old text, the new place and the state, none empty. The
    // state starts with "Kept", or with "Changed" or "Left" and its date.
    private static readonly Regex Row = new(
        @"^\| (\d+) \| [^|\s][^|]* \| [^|\s][^|]* \| (?:Kept|(?:Changed|Left) \d{4}-\d{2}-\d{2})\b[^|]* \|$", RegexOptions.Compiled | RegexOptions.Multiline);

    // A promise of the charter: "1. **One truth for each project.** ...".
    private static readonly Regex Promise = new(@"^(\d+)\. \*\*[^*]+\*\*", RegexOptions.Compiled | RegexOptions.Multiline);

    // "Objective 11" and "objective 11", but not "anti-objective 11". A citation in the
    // plural gives each of its numbers: "Objectives 9 and 11", "objectives 5, 12",
    // "Objectives 17 to 20".
    private static readonly Regex ObjectiveCitation = new(
        @"(?<![Aa]nti-)\b[Oo]bjectives? (\d+(?:(?:, | and | or | to )\d+\b)*)\b", RegexOptions.Compiled);

    // "Promise 5", "promises 5, 8 and 9" and, in the pages for the owner, "les promesses 5, 8 et 9".
    private static readonly Regex PromiseCitation = new(
        @"\b[Pp]rom(?:is|ess)es? (\d+(?:(?:, | and | or | to | et | ou | à )\d+\b)*)\b", RegexOptions.Compiled);

    private static readonly Regex Number = new(@"\d+", RegexOptions.Compiled);

    // An item of a list: "- R47 — ..." or "1. K33 — ...". A line with an indent continues it.
    private static readonly Regex ListItem = new(@"^(- |\d+\. )", RegexOptions.Compiled);

    private static readonly Regex AntiObjectiveCitation = new(
        @"\b[Aa]nti-objective (\d+)\b", RegexOptions.Compiled);

    [Fact]
    public void The_Table_Gives_The_New_Place_Of_Each_Old_Number_In_Order()
    {
        InOrder(OldNumbers(ObjectivesHeading), ObjectiveCount, $"docs/charter-numbers.md, section \"{ObjectivesHeading[3..]}\", a full row");
        InOrder(OldNumbers(AntiObjectivesHeading), AntiObjectiveCount, $"docs/charter-numbers.md, section \"{AntiObjectivesHeading[3..]}\", a full row");
    }

    // ADR-0288 item 1: the English text and the French text that the owner validated each hold the ten promises, each with a
    // title. A person compares the words of the two texts; a test cannot.
    [Theory]
    [InlineData("## Ten promises", "docs/CHARTER.md")]
    [InlineData("## Dix promesses", "docs/fr/charte.md")]
    public void The_Charter_Holds_Its_Ten_Promises_In_Order(string heading, string path)
    {
        var numbers = Numbers(Promise, Section(RepositoryFiles.Read(path.Split('/')), heading, path));

        InOrder(numbers, PromiseCount, $"{path}, section \"{heading[3..]}\", a promise with a title");
    }

    [Fact]
    public void Each_Cited_Objective_Exists()
    {
        var known = OldNumbers(ObjectivesHeading).ToHashSet();
        var problems = Citations(ObjectiveCitation, known, "objective");

        Assert.True(
            problems.Count == 0,
            "A document cites an objective that docs/charter-numbers.md does not hold. Correct the number, "
            + "or cite a promise of docs/CHARTER.md.\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void Each_Cited_Anti_Objective_Exists()
    {
        var known = OldNumbers(AntiObjectivesHeading).ToHashSet();
        var problems = Citations(AntiObjectiveCitation, known, "anti-objective");

        Assert.True(
            problems.Count == 0,
            "A document cites an anti-objective that docs/charter-numbers.md does not hold.\n  "
            + string.Join("\n  ", problems));
    }

    [Fact]
    public void Each_Cited_Promise_Exists()
    {
        var problems = Citations(PromiseCitation, Enumerable.Range(1, PromiseCount).ToHashSet(), "promise");

        Assert.True(
            problems.Count == 0,
            $"A document cites a promise that docs/CHARTER.md does not hold. The charter has {PromiseCount} promises.\n  "
            + string.Join("\n  ", problems));
    }

    // Row P0.219 (G12 item 9 A of 2026-12-06): each pending row of the order cites its
    // objectives. A row of track 0 says "Track 0" in place of an objective. Since ADR-0288 item 3
    // a row can cite a promise of the charter in place of an old objective.
    [Fact]
    public void Each_Line_Of_The_List_Next_Cites_A_Promise_Or_An_Objective()
    {
        var problems = NextItems()
            .Where(item => !PromiseCitation.IsMatch(item) && !ObjectiveCitation.IsMatch(item) && !item.Contains("Track 0", StringComparison.Ordinal))
            .Select(item => item.Length > 80 ? item[..80] + "..." : item)
            .ToList();

        Assert.True(
            problems.Count == 0,
            "docs/roadmap.md, section \"Order\", list \"Next\": each line must cite a promise of docs/CHARTER.md or an objective of "
            + "docs/charter-numbers.md, or say \"Track 0\".\n  " + string.Join("\n  ", problems));
    }

    // Finding T218 of the codebase review of 2026-12-18 (b) (TASK-0600): the test above joins the lines of an item, but
    // Each_Cited_Objective_Exists reads one line at a time. A citation "Objective" at the end of a line and its number on the next
    // line met the rule of the test above, and no test checked the number. This test checks each number of each joined item,
    // also the number of a promise (ADR-0288).
    [Fact]
    public void Each_Objective_That_The_List_Next_Cites_Exists()
    {
        var problems = NextItems()
            .SelectMany(item => Unknown(item, ObjectiveCitation, OldNumbers(ObjectivesHeading).ToHashSet(), "objective")
                .Concat(Unknown(item, PromiseCitation, Enumerable.Range(1, PromiseCount).ToHashSet(), "promise")))
            .ToList();

        Assert.True(
            problems.Count == 0,
            "docs/roadmap.md, section \"Order\", list \"Next\": an item cites an objective that docs/charter-numbers.md does not hold, or "
            + "a promise that docs/CHARTER.md does not hold.\n  " + string.Join("\n  ", problems));
    }

    private static IEnumerable<string> Unknown(string item, Regex citation, HashSet<int> known, string kind)
        => citation.Matches(item)
            .SelectMany(match => Number.Matches(match.Groups[1].Value).Select(digits => int.Parse(digits.Value)))
            .Where(number => !known.Contains(number))
            .Select(number => $"{kind} {number} in \"{(item.Length > 60 ? item[..60] + "..." : item)}\"");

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

    private static List<int> OldNumbers(string heading)
        => Numbers(Row, Section(RepositoryFiles.Read("docs", "charter-numbers.md"), heading, "docs/charter-numbers.md"));

    private static void InOrder(List<int> numbers, int count, string what)
        => Assert.True(
            numbers.SequenceEqual(Enumerable.Range(1, count)),
            $"{what} must exist for each number from 1 to {count}, in order. Found: {string.Join(", ", numbers)}");

    // The text from a level-2 heading to the next level-2 heading.
    private static string Section(string text, string headingStart, string file)
    {
        var lines = text.Replace("\r", string.Empty).Split('\n');
        var start = Array.FindIndex(lines, l => l.StartsWith(headingStart, StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no heading that starts with \"{headingStart}\".");

        var end = Array.FindIndex(lines, start + 1, l => l.StartsWith("## ", StringComparison.Ordinal));
        return string.Join("\n", lines[(start + 1)..(end < 0 ? lines.Length : end)]);
    }

    private static List<int> Numbers(Regex item, string section)
        => item.Matches(section).Select(m => int.Parse(m.Groups[1].Value)).ToList();
}
