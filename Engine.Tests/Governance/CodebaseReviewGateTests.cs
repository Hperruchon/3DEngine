using System.Globalization;
using System.Text.RegularExpressions;
using Xunit;

namespace Engine.Tests.Governance;

// The gate for the periodic codebase review. The owner decided on 2026-09-23:
// "we will need to do it periodically so that we can keep track of how the code
// base evolve". A review that nobody schedules is a review that nobody does, so
// the schedule is a test, in the same way as the limit of the register.
//
// The period counts milestones and not days. Objective 12 says that time is
// irregular, and a calendar rule would fail after a break in which the code did
// not change. A milestone is a ledger entry in docs/CURRENT-STATE.md.
//
// docs/templates.md, section 7, gives the form that this gate reads.
public class CodebaseReviewGateTests
{
    // A suffix after the date, for example 2026-10-13-b, permits a second review on
    // one day. Until TASK-0073 the name held a date only, and a second review on one
    // day needed a false date (finding T53 of the review of 2026-10-13).
    private static readonly Regex ReviewName = new(
        @"^(\d{4}-\d{2}-\d{2})(?:-[a-z0-9]+)?-codebase-review\.md$", RegexOptions.Compiled);

    private static readonly Regex LedgerHeading = new(
        @"^## v(\d+)\.(\d+)\b", RegexOptions.Compiled | RegexOptions.Multiline);

    private static readonly Regex FindingHeading = new(
        @"^#### ([A-Z]\d+) ·", RegexOptions.Compiled | RegexOptions.Multiline);

    // Each review repeats these measures, so that two reviews compare.
    private static readonly string[] RequiredMeasures =
    [
        "Projects in the solution",
        "Production source lines",
        "Test source lines",
        "Tests",
        "Gate classes",
        "Build warnings (clean build)",
        "Open register entries",
        "ADRs",
        "Findings: critical",
        "Findings: high",
        "Findings: medium",
        "Findings: low",
    ];

    private sealed record Review(string File, string Name, DateOnly Date, Dictionary<string, string> Fields, string Text);

    [Fact]
    public void At_Least_One_Review_Exists()
    {
        Assert.True(Reviews().Count > 0, "docs/reviews/ holds no codebase review. See docs/templates.md, section 7.");
    }

    [Fact]
    public void Each_Review_Declares_Its_Date_Commit_Ledger_And_Previous_Review()
    {
        var problems = new List<string>();
        var versions = LedgerVersions(RepositoryFiles.Read("docs", "CURRENT-STATE.md"));

        foreach (var review in Reviews())
        {
            if (review.Fields.TryGetValue("ledger", out var declared) && LedgerRefusal(declared, versions) is { } refusal)
                problems.Add($"{review.Name}: {refusal}");

            foreach (var key in new[] { "date", "commit", "ledger", "previous" })
            {
                if (!review.Fields.TryGetValue(key, out var value) || value.Length == 0)
                    problems.Add($"{review.Name}: the front matter has no '{key}'");
            }

            if (review.Fields.TryGetValue("date", out var date) && date != review.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                problems.Add($"{review.Name}: the name gives {review.Date:yyyy-MM-dd} and the field 'date' gives {date}");

            if (review.Fields.TryGetValue("commit", out var commit) && !Regex.IsMatch(commit, "^[0-9a-f]{7,40}$"))
                problems.Add($"{review.Name}: 'commit' must be a commit hash, not '{commit}'");

            if (review.Fields.TryGetValue("ledger", out var ledger) && ParseVersion(ledger) is null)
                problems.Add($"{review.Name}: 'ledger' must be a ledger version such as v0.28, not '{ledger}'");
        }

        Assert.True(problems.Count == 0, string.Join("\n  ", problems));
    }

    [Fact]
    public void Each_Review_Gives_Each_Required_Measure()
    {
        var problems = new List<string>();

        foreach (var review in Reviews())
        {
            var measures = Section(review.Text, "## Measures");
            if (measures is null)
            {
                problems.Add($"{review.Name}: no section \"## Measures\"");
                continue;
            }

            foreach (var measure in MissingMeasures(review.Fields.GetValueOrDefault("ledger", string.Empty), measures))
                problems.Add($"{review.Name}: the measures table has no row \"{measure}\" with a value");
        }

        Assert.True(
            problems.Count == 0,
            "Each review repeats the same measures, so that the next review can compare. See "
            + "docs/templates.md, section 7.\n  " + string.Join("\n  ", problems));
    }

    // Finding T78 of the second codebase review of 2026-10-28 (TASK-0098): no codebase review
    // repeated the measures of the rules review, which docs/templates.md, section 6, rule 5
    // asks for. The owner chose A on 2026-10-28: a review after TASK-0098 (ledger v0.104 and
    // later) gives three rows with the method of docs/reviews/2026-09-25-rules-review.md,
    // section 1.
    private static readonly string[] RuleMeasures =
    [
        "Lines in the rule files",
        "Sentences with \"must\"",
        "Sentences with \"do not\"",
    ];

    private static readonly (int Major, int Minor) RuleMeasuresFrom = (0, 104);

    private static IEnumerable<string> MissingMeasures(string ledger, string measures)
    {
        var required = ParseVersion(ledger) is { } version && version.CompareTo(RuleMeasuresFrom) >= 0
            ? RequiredMeasures.Concat(RuleMeasures)
            : RequiredMeasures;
        return required.Where(measure => !HasValue(measures, measure));
    }

    // Finding T7 of the codebase review of 2026-09-30 and of the review of 2026-10-04 (R-0031, TASK-0451):
    // a row with the name of a measure and an empty value passed, because the gate looked for the name only.
    // A row of a measure must now give a value in its second column.
    private static bool HasValue(string measures, string measure)
    {
        var name = $"| {measure} |";
        return measures.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n')
            .Select(line => line.IndexOf(name, StringComparison.Ordinal) is var at and >= 0 ? line[(at + name.Length)..] : null)
            .Any(rest => rest is not null && rest.Split('|')[0].Trim().Length > 0);
    }

    [Theory]
    [InlineData("| Tests | 3,174 | `dotnet test`. |", true)]
    [InlineData("| Tests |  | `dotnet test`. |", false)]
    [InlineData("| Tests || `dotnet test`. |", false)]
    [InlineData("| Tests |", false)]
    [InlineData("| Gate classes | 21 | A count. |", false)]
    public void A_Measure_Row_With_An_Empty_Value_Is_Missing(string row, bool given)
    {
        Assert.Equal(given, HasValue($"| Measure | Value | Method |\n|---|---|---|\n{row}\n", "Tests"));
    }

    [Theory]
    [InlineData("v0.103", 0)]
    [InlineData("v0.104", 3)]
    [InlineData("v0.120", 3)]
    public void A_Review_After_TASK_0098_Gives_The_Measures_Of_The_Rules(string ledger, int missing)
    {
        var measures = string.Concat(RequiredMeasures.Select(measure => $"| {measure} | 1 | A count. |\n"));

        Assert.Equal(missing, MissingMeasures(ledger, measures).Count());
        Assert.Empty(MissingMeasures(ledger, measures + string.Concat(RuleMeasures.Select(measure => $"| {measure} | 1 | A count. |\n"))));
    }

    [Fact]
    public void Each_Review_Gives_The_State_Of_Each_Finding_Of_The_Previous_Review()
    {
        var problems = PreviousReviewProblems(Reviews());

        Assert.True(
            problems.Count == 0,
            "A review must say what happened to each finding of the review before it: fixed, open, or "
            + "worse.\n  " + string.Join("\n  ", problems));
    }

    // Finding T53 of the codebase review of 2026-10-13: a second review on one day
    // needed a false date. Each review below passed or failed the gate of main
    // against the rule (TASK-0073).
    [Theory]
    [InlineData("2026-10-13-b-codebase-review.md", "v0.72", true)]
    [InlineData("2026-10-13-b-codebase-review.md", "v0.71", false)]
    [InlineData("2026-10-12-codebase-review.md", "v0.72", false)]
    public void A_Second_Review_On_One_Day_Is_Read_And_Ordered_By_Its_Ledger(string name, string ledger, bool accepted)
    {
        var folder = Directory.CreateTempSubdirectory("reviews-").FullName;
        try
        {
            File.WriteAllText(
                Path.Combine(folder, "2026-10-13-codebase-review.md"),
                "---\ndate: 2026-10-13\ncommit: afc1d92\nledger: v0.71\nprevious: none\n---\n\n#### T1 · Low · A finding\n");
            File.WriteAllText(
                Path.Combine(folder, name),
                $"---\ndate: {name[..10]}\ncommit: afc1d92\nledger: {ledger}\nprevious: 2026-10-13-codebase-review.md\n---\n\n"
                + "## Findings of the previous review\n\n- **T1** — Open.\n");

            var reviews = Reviews(folder);
            var problems = PreviousReviewProblems(reviews);

            Assert.Equal(2, reviews.Count);
            Assert.True(accepted == (problems.Count == 0), string.Join("\n  ", problems));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static List<string> PreviousReviewProblems(List<Review> reviews)
    {
        var byName = reviews.ToDictionary(r => r.Name, StringComparer.Ordinal);
        var problems = new List<string>();

        // Finding T7 of the codebase review of 2026-09-30 (R-0031, TASK-0320): 'previous: none'
        // skipped this check for each review. Only the first review, by date and then by ledger
        // version, has no previous review. Until TASK-0320 a later review with 'none' passed.
        var first = reviews
            .OrderBy(r => r.Date)
            .ThenBy(r => ParseVersion(r.Fields.GetValueOrDefault("ledger", string.Empty)) ?? (0, 0))
            .ThenBy(r => r.Name, StringComparer.Ordinal)
            .FirstOrDefault();

        foreach (var review in reviews)
        {
            var previousName = review.Fields.GetValueOrDefault("previous", "none");
            if (previousName == "none")
            {
                if (!ReferenceEquals(review, first))
                    problems.Add($"{review.Name}: 'previous' is none, and only the first review {first?.Name} has no previous review");
                continue;
            }

            if (!byName.TryGetValue(previousName, out var previous))
            {
                problems.Add($"{review.Name}: 'previous' names {previousName}, which is not in docs/reviews/");
                continue;
            }

            // The order of two reviews is the order of the ledger versions that they
            // examine; the dates may be equal (T53).
            var (previousLedger, ledger) = (ParseVersion(previous.Fields.GetValueOrDefault("ledger", string.Empty)), ParseVersion(review.Fields.GetValueOrDefault("ledger", string.Empty)));
            if (previous.Date > review.Date || previousLedger is null || ledger is null || previousLedger.Value.CompareTo(ledger.Value) >= 0)
                problems.Add($"{review.Name}: the previous review {previousName} is not earlier");

            var states = Section(review.Text, "## Findings of the previous review");
            if (states is null)
            {
                problems.Add($"{review.Name}: no section \"## Findings of the previous review\"");
                continue;
            }

            foreach (Match finding in FindingHeading.Matches(previous.Text))
            {
                var id = finding.Groups[1].Value;
                if (!Regex.IsMatch(states, $@"\b{id}\b"))
                    problems.Add($"{review.Name}: gives no state for finding {id} of {previousName}");
            }
        }

        return problems;
    }

    // The decision of the owner of 2026-10-27 (TASK-0083): until TASK-0509 a review was due when more
    // than four product milestones, or more than twelve entries of any kind, followed the ledger
    // version of the last review. A product milestone is an entry whose task the row of a
    // phase of track R, K, P or V in docs/roadmap.md names. Until TASK-0098 the phase came
    // from the task file, and the row had to name the same task (finding T73).
    // Until TASK-0083 each entry counted, with a limit of six, and the review and the record
    // of the answers of the owner used two of the six.
    // The decision of the owner of 2026-12-04 (Q1 A, TASK-0509): a review is due when more than fifteen product
    // milestones follow it, or when the owner asks; the limit of twelve entries of any kind is gone. In 2026-11 the
    // limits of four and twelve gave 40 reviews, and the last 12 reviews found 2 high findings.
    private const int ProductMilestoneLimit = 15;

    [Fact]
    public void A_Review_Is_Not_Overdue()
    {
        var latest = Reviews().OrderBy(r => ParseVersion(r.Fields.GetValueOrDefault("ledger", string.Empty)) ?? (0, 0)).LastOrDefault();
        Assert.NotNull(latest);

        var reviewed = ParseVersion(latest!.Fields.GetValueOrDefault("ledger", string.Empty));
        Assert.True(reviewed is not null, $"{latest.Name}: 'ledger' is absent or not a version");

        var (product, entries) = MilestonesAfter(
            reviewed!.Value,
            RepositoryFiles.Read("docs", "CURRENT-STATE.md"),
            RepositoryFiles.Read("docs", "roadmap.md"));

        Assert.True(
            product <= ProductMilestoneLimit,
            $"A codebase review is due. The last review, {latest.Name}, examined "
            + $"v{reviewed.Value.Major}.{reviewed.Value.Minor:00}, and {product} product milestones and {entries} entries "
            + $"of any kind followed it. The limit is {ProductMilestoneLimit} product milestones. Write the next review "
            + "with the form in docs/templates.md, section 7.");
    }

    // The self-review of the decision of 2026-12-04 (Q1 A, TASK-0509): a task reviews its own diff before its merge, and
    // its block "Method" says so in a line "Self-review:". The rule binds each task that the ledger entry of TASK-0509 or
    // a later entry names. A task number does not mark the start: TASK-0510 merged before TASK-0509, under the old rule,
    // because parallel sessions take numbers in another order than they merge. Finding T214 of the codebase review of
    // 2026-12-18 (b) (TASK-0594): the rule reads each task that such an entry names, whatever its status. Until TASK-0594 it
    // read only a Done task, so a merged task left Active escaped it. A task that an entry names has its block "Method".
    private const string SelfReviewStart = "TASK-0509";

    // The tasks that the ledger entry of SelfReviewStart and each later entry name, or null when no entry names it.
    internal static HashSet<string>? TasksBoundBySelfReview(string ledger)
    {
        var headings = LedgerEntry.Matches(ledger).Select(entry => entry.Groups["rest"].Value).ToList();
        var start = headings.FindIndex(heading => heading.Contains(SelfReviewStart, StringComparison.Ordinal));
        return start < 0
            ? null
            : headings.Skip(start).SelectMany(heading => Regex.Matches(heading, @"TASK-\d{4}").Select(task => task.Value))
                .ToHashSet(StringComparer.Ordinal);
    }

    // \S does not match \r, so a line "Self-review:" with a Windows line end has no text.
    private static readonly Regex SelfReviewLine = new(@"^Self-review:[ \t]*\S", RegexOptions.Compiled | RegexOptions.Multiline);

    private static readonly Regex MethodBlock = new(@"^## Method[ \t]*\r?$(?<block>.*?)(?=^## |\z)", RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.Singleline);

    // True when the block "Method" of a task file, from its heading to the next heading of level 2, has the line.
    private static bool HasSelfReview(string text)
        => MethodBlock.Match(text) is { Success: true } method && SelfReviewLine.IsMatch(method.Groups["block"].Value);

    [Fact]
    public void Each_Task_From_The_Ledger_Entry_Of_TASK_0509_On_States_Its_Self_Review()
    {
        var bound = TasksBoundBySelfReview(RepositoryFiles.Read("docs", "CURRENT-STATE.md"));
        Assert.True(bound is not null, $"No ledger heading names {SelfReviewStart}, so the start of the rule of the self-review is lost.");

        var problems = RepositoryFiles.Tasks()
            .Where(task => bound!.Contains(task.Id))
            .Where(task => !HasSelfReview(File.ReadAllText(task.File)))
            .Select(task => $"{task.Id}: the block \"Method\" has no line \"Self-review:\"")
            .ToArray();

        Assert.True(
            problems.Length == 0,
            "docs/templates.md, section 2: a task reviews its own diff before its merge and says how in a line "
            + "\"Self-review:\" of its block \"Method\".\n  " + string.Join("\n  ", problems));
    }

    [Theory]
    [InlineData("## Method\nSelf-review: a review agent read the diff; it changed nothing.\n", true)]
    [InlineData("## Method\r\nWeakest: x\r\nSelf-review: a review agent read the diff.\r\n", true)]
    [InlineData("## Method\nSelf-review:\n", false)]
    [InlineData("## Method\nSelf-review:   \n", false)]
    [InlineData("## Method\r\nSelf-review:\r\n", false)]
    [InlineData("## Method\n  Self-review: indented\n", false)]
    [InlineData("## Method\nWeakest: no Self-review: here\n", false)]
    [InlineData("## Method\nWeakest: x\n\n## Progress\nSelf-review: in the wrong block\n", false)]
    public void A_Self_Review_Line_Starts_A_Line_Of_The_Block_Method_And_Has_Text(string text, bool accepted)
        => Assert.Equal(accepted, HasSelfReview(text));

    // A task of an earlier entry is free of the rule, also when its number is higher (TASK-0510 merged first), and a task
    // of a later entry is bound, also when its number is lower (TASK-0493).
    [Fact]
    public void The_Rule_Of_The_Self_Review_Binds_The_Tasks_Of_The_Ledger_Entry_Of_TASK_0509_And_Of_Each_Later_Entry()
    {
        var ledger = "# Ledger\n\n## v0.490 — R35 (R35, TASK-0505)\n\n## v0.491 — P0.207 (P0.207, TASK-0510)\n\n"
            + "## v0.492 — The rule (P0.208, TASK-0509)\n\n## v0.493 — K24 (K24, TASK-0493)\n";
        Assert.Equal(["TASK-0493", "TASK-0509"], TasksBoundBySelfReview(ledger)!.Order(StringComparer.Ordinal));
        Assert.Null(TasksBoundBySelfReview("# Ledger\n\n## v0.490 — R35 (R35, TASK-0505)\n"));
    }

    // The cases of the method of the decision of 2026-10-27. The ledger starts at the
    // reviewed version v0.10; TASK-0001 is governance, TASK-0002 is R7 and its row names
    // it, TASK-0003 is R8 and its row names another task, TASK-0004 is P0.33 (track 0).
    // Since TASK-0107 a heading that names a product phase counts (finding T84), and
    // UnnamedProductTasks refuses the row that does not name its task.
    [Theory]
    // TASK-0509: the limit is fifteen product milestones, and entries of track 0, of governance or with no task never
    // make a review due.
    [InlineData("seven governance entries", false)]
    [InlineData("fifteen product entries", false)]
    [InlineData("sixteen product entries", true)]
    [InlineData("forty track 0 entries", false)]
    [InlineData("sixteen product entries under governance headings", true)]
    [InlineData("sixteen entries of a phase whose row names another task", true)]
    [InlineData("forty entries with no task", false)]
    public void A_Review_Follows_The_Product_Milestones(string scenario, bool overdue)
    {
        var (count, heading) = scenario switch
        {
            "seven governance entries" => (7, "(governance, TASK-0001)"),
            "fifteen product entries" => (15, "(R7, TASK-0002)"),
            "sixteen product entries" => (16, "(R7, TASK-0002)"),
            "forty track 0 entries" => (40, "(P0.33, TASK-0004)"),
            "sixteen product entries under governance headings" => (16, "(governance, TASK-0002)"),
            "sixteen entries of a phase whose row names another task" => (16, "(R8, TASK-0003)"),
            "forty entries with no task" => (40, "(governance)"),
            _ => throw new ArgumentException(scenario),
        };

        var ledger = "# Ledger\n\n## v0.9 — Before\n\n## v0.10 — The review (governance, TASK-0001)\n"
            + string.Concat(Enumerable.Range(11, count).Select(minor => $"\n## v0.{minor} — An entry {heading}\n"));
        var (product, _) = MilestonesAfter((0, 10), ledger, Rows);

        Assert.Equal(overdue, product > ProductMilestoneLimit);
    }

    // A ledger heading and the task that it names, for example
    // "## v0.79 — A title (P0.30, TASK-0078)".
    private static readonly Regex LedgerEntry = new(
        @"^## v(\d+)\.(\d+)\b(?<rest>[^\n]*)$", RegexOptions.Compiled | RegexOptions.Multiline);

    // A phase of track R, K, P or V; a phase of track 0 starts with P0. A slice is a letter with an optional number
    // (R14e1, P8b1) or a point and a number (finding T147, TASK-0231).
    // ADR-0289 (TASK-0640): a row of the order of work counts too, for example B1.1 or S10.9. A row that ends in ".0" holds
    // the expected answers of its block, and it does not count.
    private static readonly Regex ProductPhase = new(
        @"^(?:(?:[RKV]\d+|P(?!0\.)\d+)(?:[a-z]\d*|\.\d+)?|[BS]\d+\.[1-9]\d*)$", RegexOptions.Compiled);

    internal static bool IsProductPhase(string phase) => ProductPhase.IsMatch(phase);

    // Finding T147 of the codebase review of 2026-11-06 (c) (TASK-0231): the expression read a letter after the number, and
    // not a letter and then a digit, so the gate counted none of P8b1, R14e1, R14e2, R14e3, R14f1 and R14f2.
    [Theory]
    [InlineData("R7", true)]
    [InlineData("K6b", true)]
    [InlineData("P8a", true)]
    [InlineData("P8b1", true)]
    [InlineData("R14e1", true)]
    [InlineData("R14f2", true)]
    [InlineData("V1a", true)]
    [InlineData("P0.85", false)]
    [InlineData("P0.91", false)]
    [InlineData("governance", false)]
    [InlineData("B1.1", true)]
    [InlineData("S10.9", true)]
    [InlineData("B11.22", true)]
    [InlineData("B1.0", false)]
    [InlineData("S7.0", false)]
    [InlineData("B1", false)]
    [InlineData("B1.01", false)]
    public void A_Product_Phase_Is_A_Track_A_Number_And_An_Optional_Slice(string phase, bool product)
        => Assert.Equal(product, IsProductPhase(phase));

    // The count of product milestones and the count of entries after the reviewed version.
    // Finding T73 of the second codebase review of 2026-10-28 (TASK-0098): the counter
    // skipped a repeated version, took the last task of a heading only, and took the phase
    // from the task file, which is not a gate file. It now counts each heading, and an entry
    // is a product milestone when the row of a product phase in docs/roadmap.md names one of
    // its tasks. HeadingProblems refuses a repeated version and a heading with two tasks, and
    // UnnamedProductTasks refuses a task file whose phase is not the phase of its row.
    private static (int Product, int Entries) MilestonesAfter((int Major, int Minor) reviewed, string ledger, string roadmap)
    {
        var (product, entries) = (0, 0);

        foreach (Match entry in LedgerEntry.Matches(ledger.Replace("\r", string.Empty, StringComparison.Ordinal)))
        {
            var version = (int.Parse(entry.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(entry.Groups[2].Value, CultureInfo.InvariantCulture));
            if (version.CompareTo(reviewed) <= 0)
                continue;

            entries++;
            if ((HeadingPhase(entry.Groups["rest"].Value) is { } phase && ProductPhase.IsMatch(phase))
                || Regex.Matches(entry.Groups["rest"].Value, @"TASK-(\d{4})").Any(task => ProductRowPhase(roadmap, task.Groups[1].Value) is not null))
                product++;
        }

        return (product, entries);
    }

    // Finding T84 of the codebase review of 2026-10-29 (TASK-0107): the phase of a heading, for
    // example K0a in "(K0a, TASK-0103)", or null. The counter took the phase from the roadmap
    // row only, so a task whose row and file lost the product phase was an entry only, while
    // its heading still named K0a.
    private static string? HeadingPhase(string rest)
        => Regex.Match(rest, @"\((?<phase>[^(),]+), TASK-\d{4}\)\s*$") is { Success: true } match ? match.Groups["phase"].Value.Trim() : null;

    // The product phase whose row in docs/roadmap.md names the task, or null.
    private static string? ProductRowPhase(string roadmap, string task)
        => roadmap.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n')
            .Where(row => row.StartsWith("| ", StringComparison.Ordinal) && row.Contains($"TASK-{task}", StringComparison.Ordinal))
            .Select(row => row[2..].Split(" |")[0])
            .FirstOrDefault(ProductPhase.IsMatch);

    // Finding T96 of the codebase review of 2026-10-30 (b) (TASK-0123): a line that Markdown shows
    // as a heading of a version, but with two spaces, a space before it, a tab, a "V" or another
    // level. LedgerEntry did not read it, so it hid a product milestone from the counter.
    private static readonly Regex NearLedgerEntry = new(
        @"^(?<line>[^\S\n]*#{1,6}[^\S\n]*[vV][^\S\n]*\d[^\n]*)$", RegexOptions.Compiled | RegexOptions.Multiline);

    // A line with no quote marker before it (T114).
    private static string Unquoted(string line) => Regex.Replace(line, @"^ {0,3}(?:>[^\S\n]?)+", string.Empty);

    // Finding T73: each ledger version is greater than the one before it, and each heading
    // after the reviewed version names one task.
    internal static IEnumerable<string> HeadingProblems((int Major, int Minor) reviewed, string ledger)
    {
        foreach (Match near in NearLedgerEntry.Matches(ledger.Replace("\r", string.Empty, StringComparison.Ordinal)))
        {
            if (!LedgerEntry.IsMatch(near.Groups["line"].Value))
                yield return $"\"{near.Groups["line"].Value}\" is a heading of a version that does not start with \"## v\"; the review counter reads that form only";
        }

        // Finding T106 of the codebase review of 2026-10-31 (TASK-0132): "## version", a setext
        // heading, a heading in a quote or a list, an HTML heading and a letter that looks like v
        // passed. The ledger has one title on its first line and the headings "## v" only, so each
        // other heading line is a problem.
        var lines = ledger.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            // Finding T135 of the codebase review of 2026-11-05 (TASK-0182): a "#" at an indent of four or more in a list
            // item, with no v, passed; CommonMark counts that indent from the content of the item. A "#" at any indent is
            // a heading problem, as the setext rule of T132 is at any indent.
            var heading = Regex.IsMatch(line, @"^\s*#") && !(index == 0 && line.StartsWith("# ", StringComparison.Ordinal)) && !LedgerEntry.IsMatch(line) && !NearLedgerEntry.IsMatch(line);
            // Finding T114 of the codebase review of 2026-10-31 (b) (TASK-0143): an ordered list marker
            // and a setext heading in a quote passed.
            var nested = Regex.IsMatch(line, @"^\s*(?:(?:[>*+-]|\d{1,9}[.)])\s*)+#");
            // Finding T138 of the codebase review of 2026-11-05 (b) (TASK-0192): an HTML heading inside another element, or
            // after a comment, passed, and CommonMark gives such a line as an HTML block, so GitHub shows a heading. A heading
            // element anywhere on a line is a problem.
            var html = Regex.IsMatch(line, @"<h[1-6](?:[\s>/]|$)", RegexOptions.IgnoreCase);
            var setext = index > 0 && Unquoted(lines[index - 1]).Trim().Length > 0 && Regex.IsMatch(Unquoted(line), @"^ {0,3}(?:=+|-+)\s*$");
            // Finding T122 of the codebase review of 2026-10-31 (c) (TASK-0150): inside a list item the
            // indent of an underline counts from the content of the item, so more than three spaces
            // passed. An underline at any indent after a line that holds a version is a problem.
            // Finding T125 of the codebase review of 2026-11-01 (TASK-0161): a list item of two lines with the version
            // on its first line, and a Greek nu, passed. The rule reads the paragraph back to its first line, and a
            // letter that is not ASCII before the digits counts as the v.
            // Finding T129 of the codebase review of 2026-11-03 (TASK-0170): a capital V, and a space before the digits,
            // passed; NearLedgerEntry takes both (T96).
            // Finding T132 of the second codebase review of 2026-11-03 (TASK-0177): "0.11", "Version 0.11" and "v.0.11"
            // passed, because the rule read the version of the paragraph. Each underline at any indent after a line
            // that is not blank is a problem now, as the rule at an indent of 0 to 3 is, with no condition on the text.
            setext |= index > 0 && Unquoted(lines[index - 1]).Trim().Length > 0 && Regex.IsMatch(Unquoted(line), @"^\s*(?:=+|-+)\s*$");
            if (heading || nested || html || setext)
                yield return $"line {index + 1} \"{line}\" is a heading that does not start with \"## v\"; the review counter reads that form only";
        }

        (int, int)? previous = null;
        foreach (Match entry in LedgerEntry.Matches(ledger.Replace("\r", string.Empty, StringComparison.Ordinal)))
        {
            var version = (int.Parse(entry.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(entry.Groups[2].Value, CultureInfo.InvariantCulture));
            if (previous is { } before && version.CompareTo(before) <= 0)
                yield return $"v{version.Item1}.{version.Item2:00} follows v{before.Item1}.{before.Item2:00}; each ledger version is greater than the one before it";
            previous = version;

            var tasks = Regex.Matches(entry.Groups["rest"].Value, @"TASK-\d{4}").Count;
            if (version.CompareTo(reviewed) > 0 && tasks != 1)
                yield return $"v{version.Item1}.{version.Item2:00} names {tasks} tasks in its heading; a heading after the last review names one";
            // Finding T93 of the codebase review of 2026-10-30 (TASK-0114): a third item in the
            // parenthesis or a point after it hid the phase from the counter.
            else if (version.CompareTo(reviewed) > 0 && HeadingPhase(entry.Groups["rest"].Value) is null)
                yield return $"v{version.Item1}.{version.Item2:00} does not end its heading with \"(<phase>, TASK-nnnn)\"; the review counter reads the phase there";
        }
    }

    [Fact]
    public void Each_Ledger_Version_Rises_And_Each_Heading_Names_One_Task()
    {
        var latest = Reviews().OrderBy(r => ParseVersion(r.Fields.GetValueOrDefault("ledger", string.Empty)) ?? (0, 0)).Last();
        var problems = HeadingProblems(ParseVersion(latest.Fields["ledger"])!.Value, RepositoryFiles.Read("docs", "CURRENT-STATE.md")).ToList();

        Assert.True(problems.Count == 0, "The review counter reads each heading of the ledger (finding T73):\n  " + string.Join("\n  ", problems));
    }

    // The three forms of finding T73. Each one passed the gate of main.
    private static readonly string Rows = "| R7 | The intent layer. TASK-0002. | 5–7 |\n| R8 | Name and visibility. TASK-0009. | 4–6 |\n| P0.33 | The review rule. TASK-0004. | 1 |\n";

    [Fact]
    public void A_Heading_That_Names_A_Second_Task_Last_Counts_Its_Product_Task_And_Is_A_Problem()
    {
        var ledger = "## v0.10 — The review (governance, TASK-0001)\n\n## v0.11 — An entry (R7, TASK-0002, TASK-0001)\n";

        Assert.Equal(1, MilestonesAfter((0, 10), ledger, Rows).Product);
        Assert.Contains(HeadingProblems((0, 10), ledger), problem => problem.Contains("names 2 tasks", StringComparison.Ordinal));
    }

    [Fact]
    public void A_Product_Task_With_Another_Phase_In_Its_File_Counts_And_Is_A_Problem()
    {
        var ledger = "## v0.10 — The review (governance, TASK-0001)\n\n## v0.11 — An entry (P0.99, TASK-0002)\n";
        var phases = new Dictionary<string, string> { ["0001"] = "governance", ["0002"] = "P0.99" };

        Assert.Equal(1, MilestonesAfter((0, 10), ledger, Rows).Product);
        Assert.Contains(UnnamedProductTasks((0, 10), ledger, id => phases.GetValueOrDefault(id), Rows), problem => problem.Contains("P0.99", StringComparison.Ordinal));
    }

    [Fact]
    public void A_Repeated_Version_Counts_Each_Heading_And_Is_A_Problem()
    {
        var ledger = "## v0.10 — The review (governance, TASK-0001)\n\n## v0.11 — An entry (R7, TASK-0002)\n\n## v0.11 — An entry (R7, TASK-0002)\n";

        Assert.Equal((2, 2), MilestonesAfter((0, 10), ledger, Rows));
        Assert.Contains(HeadingProblems((0, 10), ledger), problem => problem.Contains("follows v0.11", StringComparison.Ordinal));
    }

    // Finding T66 of the codebase review of 2026-10-28 (TASK-0089): the counter counts a
    // product task only when its roadmap row names it (D3 of TASK-0083), so a row with no
    // name of its task made a milestone an entry only, with no change to a gate file. The
    // rule of D3 stays, and a product task after the last review whose row does not name it
    // is a problem.
    internal static IEnumerable<string> UnnamedProductTasks(
        (int Major, int Minor) reviewed, string ledger, Func<string, string?> phaseOfTask, string roadmap)
    {
        roadmap = roadmap.Replace("\r", string.Empty, StringComparison.Ordinal);
        foreach (Match entry in LedgerEntry.Matches(ledger.Replace("\r", string.Empty, StringComparison.Ordinal)))
        {
            var version = (int.Parse(entry.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(entry.Groups[2].Value, CultureInfo.InvariantCulture));
            if (version.CompareTo(reviewed) <= 0)
                continue;

            foreach (Match match in Regex.Matches(entry.Groups["rest"].Value, @"TASK-(\d{4})"))
            {
                var task = match.Groups[1].Value;
                var phase = phaseOfTask(task);
                var rowPhase = ProductRowPhase(roadmap, task);
                if (phase is not null && ProductPhase.IsMatch(phase)
                    && !roadmap.Split('\n').Any(row => row.StartsWith($"| {phase} |", StringComparison.Ordinal) && row.Contains($"TASK-{task}", StringComparison.Ordinal)))
                    yield return $"v{version.Item1}.{version.Item2:00}: TASK-{task} has the product phase {phase}, and the row of {phase} in docs/roadmap.md does not name it, so the review counter does not count it";
                // Finding T73 (TASK-0098): a task file is not a gate file, so its phase must be
                // the phase of the product row that names it.
                else if (rowPhase is not null && phase != rowPhase)
                    yield return $"v{version.Item1}.{version.Item2:00}: the row of {rowPhase} in docs/roadmap.md names TASK-{task}, and its task file gives the phase {phase ?? "none"}";
                // Finding T84 (TASK-0107): the heading, the task file and the row give one phase.
                else if (HeadingPhase(entry.Groups["rest"].Value) is { } headingPhase && headingPhase != phase)
                    yield return $"v{version.Item1}.{version.Item2:00}: the heading gives the phase {headingPhase}, and the task file of TASK-{task} gives {phase ?? "none"}";
            }
        }
    }

    [Fact]
    public void Each_Product_Task_After_The_Last_Review_Is_Named_By_Its_Roadmap_Row()
    {
        var latest = Reviews().OrderBy(r => ParseVersion(r.Fields.GetValueOrDefault("ledger", string.Empty)) ?? (0, 0)).Last();
        var problems = UnnamedProductTasks(
            ParseVersion(latest.Fields["ledger"])!.Value,
            RepositoryFiles.Read("docs", "CURRENT-STATE.md"),
            PhaseOfTask,
            RepositoryFiles.Read("docs", "roadmap.md")).ToList();

        Assert.True(problems.Count == 0, "Name each product task in the row of its phase (finding T66):\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void A_Product_Task_Whose_Row_Names_Another_Task_Is_A_Problem()
    {
        var ledger = "## v0.10 — The review (governance, TASK-0001)\n\n## v0.11 — An entry (R8, TASK-0003)\n\n## v0.12 — An entry (R7, TASK-0002)\n";
        var phases = new Dictionary<string, string> { ["0001"] = "governance", ["0002"] = "R7", ["0003"] = "R8" };
        var roadmap = "| R7 | The intent layer. TASK-0002. | 5–7 |\n| R8 | Name and visibility. TASK-0009. | 4–6 |\n";

        var problems = UnnamedProductTasks((0, 10), ledger, id => phases.GetValueOrDefault(id), roadmap).ToList();

        Assert.Equal("TASK-0003", Regex.Match(Assert.Single(problems), @"TASK-\d{4}").Value);
    }

    // The form of finding T84: the heading of v0.105 still said K0a, and the task file and the
    // row of TASK-0103 lost the phase. Each one passed the gate of main.
    [Fact]
    public void A_Heading_That_Names_A_Product_Phase_Counts_And_Must_Agree_With_Its_Task()
    {
        var ledger = "## v0.10 — The review (governance, TASK-0001)\n"
            + string.Concat(Enumerable.Range(11, 5).Select(minor => $"\n## v0.{minor} — An entry (K0a, TASK-0003)\n"));
        var phases = new Dictionary<string, string> { ["0001"] = "governance", ["0003"] = "P0.41" };
        var roadmap = "| K0a | Extrude. ADR-0036. | 3–5 |\n| P0.41 | The output path. | 1 |\n";

        Assert.Equal((5, 5), MilestonesAfter((0, 10), ledger, roadmap));
        Assert.Contains(UnnamedProductTasks((0, 10), ledger, id => phases.GetValueOrDefault(id), roadmap), problem => problem.Contains("the heading gives the phase K0a", StringComparison.Ordinal));
        Assert.Empty(UnnamedProductTasks((0, 10), ledger.Replace("K0a", "P0.41", StringComparison.Ordinal), id => phases.GetValueOrDefault(id), roadmap));
    }

    // The forms of finding T93: a third item in the parenthesis, a point after it, and no space.
    [Theory]
    [InlineData("## v0.11 — An entry (K0b, TASK-0003, ADR-0037)")]
    [InlineData("## v0.11 — An entry (K0b, TASK-0003).")]
    [InlineData("## v0.11 — An entry (K0b,TASK-0003)")]
    public void A_Heading_That_Does_Not_End_With_The_Form_Is_A_Problem(string heading)
    {
        var ledger = "## v0.10 — The review (governance, TASK-0001)\n\n" + heading + "\n";

        Assert.Contains(HeadingProblems((0, 10), ledger), problem => problem.Contains("does not end its heading", StringComparison.Ordinal));
        Assert.Empty(HeadingProblems((0, 10), ledger.Replace(heading, "## v0.11 — An entry (K0b, TASK-0003)", StringComparison.Ordinal)));
    }

    // The forms of finding T96. The control is the heading of the exact form.
    [Theory]
    [InlineData("##  v0.11 — An entry (K0b, TASK-0003)")]
    [InlineData(" ## v0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("## V0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("##\tv0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("##\u00A0v0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("### v0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("#v0.11 — An entry (K0b, TASK-0003)")]
    // Finding T106 (TASK-0132): "version", a setext heading, a heading in a quote or a list, an HTML
    // heading, a Greek nu, a full-width v, and a bold version.
    [InlineData("## version 0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("v0.11 — An entry (K0b, TASK-0003)\n---")]
    [InlineData("> ## v0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("- ## v0.11 — An entry (K0b, TASK-0003)")]
    // Finding T114 (TASK-0143): an ordered list marker, and a setext heading in a quote.
    [InlineData("1. ## v0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("1) ## v0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("> v0.11 — An entry (K0b, TASK-0003)\n> ===")]
    // Finding T122 of the codebase review of 2026-10-31 (c) (TASK-0150): a setext heading inside a list
    // item, whose underline has more than three spaces before it.
    [InlineData("- v0.11 — An entry (K0b, TASK-0003)\n    ===")]
    [InlineData("10. v0.11 — An entry (K0b, TASK-0003)\n    ---")]
    [InlineData("> - v0.11 — An entry (K0b, TASK-0003)\n>     ===")]
    // Finding T125 of the codebase review of 2026-11-01 (TASK-0161): a list item of two lines with the version on its
    // first line, and a Greek nu in place of the v.
    [InlineData("- v0.11 — An entry (K0b,\n  TASK-0003)\n    ===")]
    [InlineData("- ν0.11 — An entry (K0b, TASK-0003)\n    ===")]
    // Finding T129 of the codebase review of 2026-11-03 (TASK-0170): a capital V and a space before the digits.
    [InlineData("- V0.11 — An entry (K0b, TASK-0003)\n    ===")]
    [InlineData("- v 0.11 — An entry (K0b, TASK-0003)\n    ===")]
    // Finding T132 of the second codebase review of 2026-11-03 (TASK-0177): no v before the digits, a word, and a point.
    [InlineData("- 0.11 — An entry (K0b, TASK-0003)\n    ===")]
    [InlineData("- Version 0.11 — An entry (K0b, TASK-0003)\n    ===")]
    [InlineData("- v.0.11 — An entry (K0b, TASK-0003)\n    ===")]
    [InlineData("> An entry (K0b, TASK-0003)\n>      ---")]
    // Finding T135 of the codebase review of 2026-11-05 (TASK-0182): an ATX heading with no v, at an indent of four or more
    // in a list item.
    [InlineData("- An entry\n    ## 0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("- An entry\n\n    ## Version 0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("10. An entry\n     ## 0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("<h2>v0.11 — An entry (K0b, TASK-0003)</h2>")]
    // Finding T138 of the codebase review of 2026-11-05 (b) (TASK-0192): an HTML heading inside another element.
    [InlineData("<div><h2>0.11 — An entry (K0b, TASK-0003)</h2></div>")]
    [InlineData("<!-- x --><h2>0.11 — An entry (K0b, TASK-0003)</h2>")]
    [InlineData("<details><summary><h2>0.11 — An entry (K0b, TASK-0003)</h2></summary></details>")]
    [InlineData("<div><H3 class=\"x\">0.11 — An entry (K0b, TASK-0003)</H3></div>")]
    [InlineData("## \u03BD0.11 — An entry (K0b, TASK-0003)")]
    [InlineData("## \uFF560.11 — An entry (K0b, TASK-0003)")]
    [InlineData("## **v0.11** — An entry (K0b, TASK-0003)")]
    public void A_Heading_Of_A_Near_Form_Is_A_Problem(string heading)
    {
        var ledger = "## v0.10 — The review (governance, TASK-0001)\n\n" + heading + "\n";

        Assert.Contains(HeadingProblems((0, 10), ledger), problem => problem.Contains("does not start with", StringComparison.Ordinal));
        Assert.Empty(HeadingProblems((0, 10), ledger.Replace(heading, "## v0.11 — An entry (K0b, TASK-0003)", StringComparison.Ordinal)));
    }

    // The field 'phase' of the task file tasks/TASK-<id>-*.md, or null.
    private static string? PhaseOfTask(string id)
    {
        var file = Directory.EnumerateFiles(RepositoryFiles.Path("tasks"), $"TASK-{id}-*.md").FirstOrDefault();
        return file is null ? null : RepositoryFiles.ReadFrontMatter(File.ReadAllText(file).Replace("\r", string.Empty, StringComparison.Ordinal))?.GetValueOrDefault("phase");
    }

    private static List<Review> Reviews() => Reviews(RepositoryFiles.Path("docs", "reviews"));

    private static List<Review> Reviews(string directory)
    {
        if (!Directory.Exists(directory))
            return [];

        var reviews = new List<Review>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").OrderBy(f => f, StringComparer.Ordinal))
        {
            var name = Path.GetFileName(file);
            var match = ReviewName.Match(name);
            if (!match.Success)
                continue;

            var text = File.ReadAllText(file).Replace("\r", string.Empty);
            var date = DateOnly.ParseExact(match.Groups[1].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var fields = RepositoryFiles.ReadFrontMatter(text) ?? new Dictionary<string, string>(StringComparer.Ordinal);
            reviews.Add(new Review(file, name, date, fields, text));
        }

        return reviews;
    }

    // Finding T61 of the codebase review of 2026-10-17: the gate took the declared
    // version of a review and did not check it, so a review that declared v0.99
    // silenced the rule of an overdue review. A declared version must have an entry in
    // the ledger (TASK-0078).
    [Theory]
    [InlineData("v0.2", true)]
    [InlineData("v0.3", false)]
    [InlineData("v0.99", false)]
    public void The_Ledger_Version_Of_A_Review_Must_Have_An_Entry(string declared, bool accepted)
    {
        var versions = LedgerVersions("# Ledger\n\n## v0.1 — The start\n\n## v0.2 — A review (TASK-0001)\n");

        Assert.Equal(accepted, LedgerRefusal(declared, versions) is null);
    }

    private static HashSet<(int Major, int Minor)> LedgerVersions(string ledger)
        => [.. LedgerHeading.Matches(ledger.Replace("\r", string.Empty, StringComparison.Ordinal))
            .Select(m => (int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)))];

    private static string? LedgerRefusal(string declared, IReadOnlySet<(int Major, int Minor)> versions)
        => ParseVersion(declared) is { } version && !versions.Contains(version)
            ? $"'ledger' gives {declared}, and docs/CURRENT-STATE.md has no entry with that version"
            : null;

    private static (int Major, int Minor)? ParseVersion(string text)
    {
        var match = Regex.Match(text, @"^v(\d+)\.(\d+)$");
        return match.Success ? (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value)) : null;
    }

    // The text from a level-2 heading to the next level-2 heading, or null.
    private static string? Section(string text, string heading)
    {
        var lines = text.Split('\n');
        var start = Array.FindIndex(lines, l => l.TrimEnd() == heading);
        if (start < 0)
            return null;

        var end = Array.FindIndex(lines, start + 1, l => l.StartsWith("## ", StringComparison.Ordinal));
        return string.Join("\n", lines[(start + 1)..(end < 0 ? lines.Length : end)]);
    }
}
