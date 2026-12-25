using System.Text.RegularExpressions;
using Xunit;

namespace Design.Tests.Governance;

// The gate for the numbers of the charter. A citation that names no objective and no promise is a
// statement about the repository that did not come from the repository.
//
// ADR-0288 (TASK-0638): the charter of 2026-12-22 has ten promises and no objective. The old
// numbers stay valid, because hundreds of passages cite them: 21 objectives and 16 anti-objectives.
// The table of their new places left the repository (ADR-0614; docs/INDEX.md, "The old documents").
// A new text cites a promise, so the gate checks the number of each cited promise, in English and in French.
public class ObjectiveReferenceGateTests
{
    private const int ObjectiveCount = 21;

    private const int AntiObjectiveCount = 16;

    private const int PromiseCount = 10;

    // A promise of the charter: "1. **One truth for each project.** ...".
    private static readonly Regex Promise = new(@"^(\d+)\. \*\*[^*]+\*\*", RegexOptions.Compiled | RegexOptions.Multiline);

    // "Objective 11" and "objective 11", but not "anti-objective 11". A citation in the
    // plural gives each of its numbers: "Objectives 9 and 11", "objectives 5, 12",
    // "Objectives 17 to 20".
    private static readonly Regex ObjectiveCitation = new(
        @"(?<![Aa]nti-)\b[Oo]bjectives? (\d+(?:(?:, | and | or | to )\d+\b)*)\b", RegexOptions.Compiled);

    private static readonly Regex PromiseCitation = new(
        @"\b[Pp]rom(?:is|ess)es? (\d+(?:(?:, | and | or | to | et | ou | à )\d+\b)*)\b", RegexOptions.Compiled);

    private static readonly Regex Number = new(@"\d+", RegexOptions.Compiled);

    private static readonly Regex AntiObjectiveCitation = new(
        @"\b[Aa]nti-objective (\d+)\b", RegexOptions.Compiled);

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
        var problems = Citations(ObjectiveCitation, Enumerable.Range(1, ObjectiveCount).ToHashSet(), "objective");

        Assert.True(
            problems.Count == 0,
            $"A document cites an objective that no charter held. There were {ObjectiveCount}. Correct the number, "
            + "or cite a promise of docs/CHARTER.md.\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void Each_Cited_Anti_Objective_Exists()
    {
        var problems = Citations(AntiObjectiveCitation, Enumerable.Range(1, AntiObjectiveCount).ToHashSet(), "anti-objective");

        Assert.True(
            problems.Count == 0,
            $"A document cites an anti-objective that no charter held. There were {AntiObjectiveCount}.\n  "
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

    // Each document that a person or an agent reads for a decision.
    private static IEnumerable<string> Documents()
    {
        yield return RepositoryFiles.Path("CLAUDE.md");

        foreach (var root in new[] { "docs", "tasks" })
        {
            foreach (var file in Directory.EnumerateFiles(RepositoryFiles.Path(root), "*.md", SearchOption.AllDirectories))
                yield return file;
        }
    }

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
