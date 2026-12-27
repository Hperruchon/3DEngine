using System.Globalization;
using System.Text.RegularExpressions;
using Xunit;

namespace Design.Tests.Governance;

// The gate for each ADR rule in docs/templates.md. Register entry R-0006
// recorded the defect that made this gate necessary: ADR-0011 contradicted the
// deployment default in ADR-0004 and the index recorded nothing, and ADR-0012
// carried an in-file amendment that the index did not mention.
//
// An ADR with no enforcement decays without a signal, and a hand-maintained index drifts.
public class AdrGateTests
{
    // The set agrees with docs/templates.md, section "Field rules", and with the
    // legend in docs/adr/README.md. Superseded was absent until TASK-0021, and
    // A_Status_Agrees_With_Its_Supersession_And_Amendment_Fields already required
    // that value, therefore the first superseded record would have failed one test
    // whichever document was right.
    private static readonly string[] ValidStatuses =
        ["Accepted", "Amended", "Superseded", "Proposed", "Withdrawn", "Rejected"];

    private sealed record Adr(
        string File,
        string Id,
        string Title,
        string Status,
        string Date,
        IReadOnlyList<string> Supersedes,
        IReadOnlyList<string> SupersededBy,
        IReadOnlyList<string> Amends,
        IReadOnlyList<string> AmendedBy,
        string EnforcedBy);

    // A withdrawn or superseded record leaves the repository (ADR-0293). Its number stays in one line of docs/adr/README.md,
    // so that nobody uses it again (docs/templates.md, section 1, rule 4). Until ADR-0293 the file moved to an archive.
    private static readonly Regex RemovedLine = new(@"^Removed numbers: (?<ids>\d{4}(?:, \d{4})*)\.$", RegexOptions.Compiled | RegexOptions.Multiline);

    // The count of ADRs with no enforcement, at the moment this gate was built.
    // The gate fails when the count grows. It does not fail on the present count,
    // because two records describe work that is deliberately not built.
    private const int UnenforcedBudget = 28;

    [Fact]
    public void Every_Adr_Has_Front_Matter_With_Each_Required_Field()
    {
        var problems = new List<string>();

        foreach (var file in AdrFiles())
        {
            var fields = RepositoryFiles.ReadFrontMatter(File.ReadAllText(file));
            var name = Path.GetFileName(file);

            if (fields is null)
            {
                problems.Add($"{name}: no front matter");
                continue;
            }

            foreach (var required in new[] { "id", "title", "status", "date", "enforced-by" })
            {
                if (!fields.ContainsKey(required) || fields[required].Length == 0)
                    problems.Add($"{name}: field '{required}' is absent or empty");
            }

            // ADR-0823: the list of files left. A new one comes from an old habit, or from a merge of an old branch.
            if (fields.ContainsKey("affects"))
                problems.Add($"{name}: the field 'affects' left (ADR-0823). Remove it");
        }

        Assert.True(problems.Count == 0, string.Join("\n  ", problems));
    }

    [Fact]
    public void Every_Status_Comes_From_The_Closed_Set()
    {
        var problems = Parse()
            .Where(a => !ValidStatuses.Contains(a.Status))
            .Select(a => $"{a.Id}: status '{a.Status}' is not one of {string.Join(", ", ValidStatuses)}")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n  ", problems));
    }

    [Fact]
    public void Each_Identifier_Matches_Its_File_Name_And_Is_Unique()
    {
        var problems = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var adr in Parse())
        {
            var fromName = Path.GetFileName(adr.File)[..4];
            if (adr.Id != fromName)
                problems.Add($"{Path.GetFileName(adr.File)}: front matter says id {adr.Id}");

            if (!seen.Add(adr.Id))
                problems.Add($"{adr.Id}: the identifier is used more than once");
        }

        Assert.True(problems.Count == 0, string.Join("\n  ", problems));
    }

    // Register entry R-0052 (TASK-0187). On 2026-11-05 TASK-0186 planned
    // docs/adr/0059-unit-kind-in-the-command-schema.md in its write set, and K4c
    // committed docs/adr/0059-references-by-the-identity-of-a-face.md 12 minutes
    // later. The merge was clean and each gate passed, because the fact above reads
    // only the files that exist. So the plan of a task that is not Done holds its
    // number too, and a merge of two plans of one number fails.
    [Fact]
    public void No_Open_Task_Plans_An_Adr_Number_That_Another_Record_Has()
    {
        var plans = RepositoryFiles.Tasks().Select(t => new PlannedAdrs(t.Id, t.Status, t.Create));

        var problems = PlannedNumberProblems(plans, AdrFiles().Select(f => Path.GetFileName(f)), RemovedNumbers()).ToArray();

        Assert.True(problems.Length == 0, "Give each planned ADR a free number (register entry R-0052):\n  "
            + string.Join("\n  ", problems));
    }

    // The numbers of the records that left. A README with no such line, or with two, fails here.
    private static string[] RemovedNumbers()
        => Assert.Single(RemovedLine.Matches(RepositoryFiles.Read("docs", "adr", "README.md").Replace("\r", string.Empty)))
            .Groups["ids"].Value.Split(", ");

    internal sealed record PlannedAdrs(string Task, string Status, IReadOnlyList<string> Create);

    private static readonly Regex PlannedAdr = new(@"^docs/adr/(?<name>(?<id>\d{4})-[^/]+\.md)$");

    // A planned ADR is a path under create: of a task that is not Done, in docs/adr/.
    // Its number is free when no record that left had it, and when no file in
    // docs/adr/ and no earlier plan has it with another name. An Active task that made its record has the file of its
    // own name, and that is no problem. A Done task is history.
    internal static IEnumerable<string> PlannedNumberProblems(IEnumerable<PlannedAdrs> plans, IEnumerable<string> fileNames, IReadOnlyCollection<string> removed)
    {
        var files = fileNames
            .GroupBy(n => n[..4], StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
        var planned = new Dictionary<string, (string Task, string Name)>(StringComparer.Ordinal);

        foreach (var plan in plans.Where(p => p.Status != "Done"))
        {
            foreach (var path in plan.Create)
            {
                var match = PlannedAdr.Match(path.Replace('\\', '/'));
                if (!match.Success)
                    continue;

                var id = match.Groups["id"].Value;
                var name = match.Groups["name"].Value;
                if (files.TryGetValue(id, out var existing) && !existing.Contains(name, StringComparer.Ordinal))
                    yield return $"{plan.Task} plans {path}, and the number {id} is the file {string.Join(", ", existing)}";

                if (removed.Contains(id))
                    yield return $"{plan.Task} plans {path}, and the number {id} belongs to a record that left";

                if (planned.TryGetValue(id, out var other) && other.Name != name)
                    yield return $"{plan.Task} plans {path}, and {other.Task} plans docs/adr/{other.Name} with the same number";
                else
                    planned.TryAdd(id, (plan.Task, name));
            }
        }
    }

    [Theory]
    [InlineData("an existing file", "and the number 0059 is the file 0059-references-by-the-identity-of-a-face.md")]
    [InlineData("a removed number", "and the number 0003 belongs to a record that left")]
    [InlineData("two open tasks", "and TASK-0186 plans docs/adr/0060-unit-kind.md with the same number")]
    [InlineData("its own file", null)]
    [InlineData("a done task", null)]
    [InlineData("a path that is no record", null)]
    public void Each_Form_Of_Register_Entry_R0052_Is_A_Problem(string form, string? expected)
    {
        string[] files = ["0059-references-by-the-identity-of-a-face.md"];
        PlannedAdrs[] plans = form switch
        {
            "an existing file" => [new("TASK-0186", "Ready", ["docs/adr/0059-unit-kind.md"])],
            "a removed number" => [new("TASK-0186", "Ready", ["docs/adr/0003-a-new-record.md"])],
            "two open tasks" =>
            [
                new("TASK-0186", "Ready", ["docs/adr/0060-unit-kind.md"]),
                new("TASK-0187", "Active", ["docs/adr/0060-another-record.md"]),
            ],
            "its own file" => [new("TASK-0185", "Active", ["docs/adr/0059-references-by-the-identity-of-a-face.md"])],
            "a done task" => [new("TASK-0186", "Done", ["docs/adr/0059-unit-kind.md"])],
            "a path that is no record" => [new("TASK-0186", "Ready", ["docs/adr/archive/0059-x.md", "docs/0059-x.md"])],
            _ => throw new ArgumentOutOfRangeException(nameof(form)),
        };

        var problems = PlannedNumberProblems(plans, files, ["0003", "0011"]).ToArray();

        if (expected is null)
            Assert.Empty(problems);
        else
            Assert.Contains(problems, p => p.EndsWith(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void Each_Supersession_And_Each_Amendment_Is_Reciprocal()
    {
        // This check is the one that would have caught register entry R-0006.
        var byId = Parse().ToDictionary(a => a.Id, StringComparer.Ordinal);
        var problems = new List<string>();

        foreach (var adr in byId.Values)
        {
            Check(adr.Id, adr.Supersedes, "supersedes", target => target.SupersededBy, "superseded-by");
            Check(adr.Id, adr.SupersededBy, "superseded-by", target => target.Supersedes, "supersedes");
            Check(adr.Id, adr.Amends, "amends", target => target.AmendedBy, "amended-by");
            Check(adr.Id, adr.AmendedBy, "amended-by", target => target.Amends, "amends");
        }

        void Check(
            string from,
            IReadOnlyList<string> targets,
            string field,
            Func<Adr, IReadOnlyList<string>> reciprocal,
            string reciprocalField)
        {
            foreach (var to in targets)
            {
                if (!byId.TryGetValue(to, out var target))
                {
                    problems.Add($"{from}: {field} names {to}, which is not in docs/adr/");
                    continue;
                }

                if (!reciprocal(target).Contains(from))
                    problems.Add($"{from}: {field} names {to}, but {to} does not list {from} in {reciprocalField}");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n  ", problems));
    }

    [Fact]
    public void A_Status_Agrees_With_Its_Supersession_And_Amendment_Fields()
    {
        var problems = new List<string>();

        foreach (var adr in Parse())
        {
            if (adr.SupersededBy.Count > 0 && adr.Status != "Superseded")
                problems.Add($"{adr.Id}: superseded-by is set, therefore the status must be Superseded");

            if (adr.AmendedBy.Count > 0 && adr.Status is not ("Amended" or "Superseded"))
                problems.Add($"{adr.Id}: amended-by is set, therefore the status must be Amended");

            if (adr.Status == "Amended" && adr.AmendedBy.Count == 0)
                problems.Add($"{adr.Id}: the status is Amended, therefore amended-by must name an ADR");
        }

        Assert.True(problems.Count == 0, string.Join("\n  ", problems));
    }

    // A record that is not in force cannot be enforced. A proposal describes work
    // that nobody built, and a withdrawn or rejected record describes work that
    // nobody will build. The budget counts a record in force only. Without this
    // distinction a proposal would consume the budget of an accepted decision.
    private static readonly string[] NotInForce = ["Proposed", "Withdrawn", "Rejected"];

    [Fact]
    public void The_Count_Of_Unenforced_Adrs_Does_Not_Grow()
    {
        var unenforced = Parse()
            .Where(a => !NotInForce.Contains(a.Status))
            .Where(a => a.EnforcedBy.StartsWith("UNENFORCED", StringComparison.Ordinal))
            .Select(a => a.Id)
            .ToArray();

        Assert.True(
            unenforced.Length <= UnenforcedBudget,
            $"The count of unenforced ADRs is {unenforced.Length} and the budget is {UnenforcedBudget}. "
            + "An ADR in force with no enforcement decays without a signal. Give it a test, or lower "
            + "the budget "
            + $"when you enforce one. Unenforced: {string.Join(", ", unenforced)}");
    }

    [Fact]
    public void The_Index_Lists_Each_Adr_With_Its_Status()
    {
        // docs/templates.md says that a generated index is the correct end state.
        // A tool does not exist yet, therefore this test verifies agreement. The
        // protection is the same: drift fails the build.
        var rows = IndexRows();
        var problems = new List<string>();

        foreach (var adr in Parse())
        {
            var row = rows
                .FirstOrDefault(l => l.StartsWith($"| [{adr.Id}]", StringComparison.Ordinal));

            if (row is null)
            {
                problems.Add($"{adr.Id}: the index has no row");
                continue;
            }

            if (!row.Contains($"| {adr.Status} |", StringComparison.Ordinal))
                problems.Add($"{adr.Id}: the index row does not give the status {adr.Status}");

            // Finding T7 of the codebase review of 2026-09-30 (R-0031, TASK-0320): the columns
            // "Amends" and "Amended by" give the fields amends and amended-by in their order, or
            // "—" for an empty list. Until TASK-0320 the gate compared the status only, and a row
            // with an empty column "Amended by" passed.
            var cells = row.Split('|', StringSplitOptions.TrimEntries);
            if (cells.Length != 8)
                problems.Add($"{adr.Id}: the index row has {cells.Length - 2} cells; the index has six columns");
            else if (cells[^3] != AmendColumn(adr.Amends) || cells[^2] != AmendColumn(adr.AmendedBy))
                problems.Add($"{adr.Id}: the index row gives Amends '{cells[^3]}' and Amended by '{cells[^2]}', and the front matter gives '{AmendColumn(adr.Amends)}' and '{AmendColumn(adr.AmendedBy)}'");
        }

        foreach (var id in rows.Select(RowId))
        {
            if (Parse().All(a => a.Id != id))
                problems.Add($"the index has a row for {id}, which has no file");
        }

        // A record or a row with the number of a record that left.
        problems.AddRange(RemovedNumbers()
            .Where(id => Parse().Any(a => a.Id == id) || rows.Any(row => RowId(row) == id))
            .Select(id => $"{id}: the number is in \"Removed numbers\", and a record or a row of the index has it"));

        Assert.True(problems.Count == 0, string.Join("\n  ", problems));
    }

    // docs/templates.md, section 1, rule 4: a record that no decision needs
    // leaves docs/adr/, so that each record a reader opens there is in force or
    // proposed. Until TASK-0040 the rule was text only, and ADR-0003 stayed in
    // docs/adr/ with the status Withdrawn.
    [Fact]
    public void No_Record_In_The_Adr_Directory_Is_Withdrawn_Or_Superseded()
    {
        var problems = Parse()
            .Where(a => a.Status is "Withdrawn" or "Superseded")
            .Select(a => $"{a.Id}: the status is {a.Status}; delete the file and its row, and add "
                + "the number to the line \"Removed numbers\" of docs/adr/README.md")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n  ", problems));
    }

    // The rows of the index in docs/adr/README.md.
    private static string[] IndexRows()
        => RepositoryFiles.Read("docs", "adr", "README.md").Replace("\r", string.Empty).Split('\n')
            .Where(line => line.StartsWith("| [0", StringComparison.Ordinal))
            .ToArray();

    private static string RowId(string row) => Regex.Match(row, @"\[(\d{4})\]").Groups[1].Value;

    // The text of the column "Amends" or "Amended by" for a list of the front matter (T7).
    private static string AmendColumn(IReadOnlyList<string> ids) => ids.Count == 0 ? "—" : string.Join(", ", ids);

    private static IEnumerable<string> AdrFiles()
        => Directory.EnumerateFiles(RepositoryFiles.Path("docs", "adr"), "0*.md").OrderBy(f => f);

    private static List<Adr> Parse()
    {
        var records = new List<Adr>();

        foreach (var file in AdrFiles())
        {
            var fields = RepositoryFiles.ReadFrontMatter(File.ReadAllText(file));
            if (fields is null)
                continue;

            records.Add(new Adr(
                file,
                Get("id"),
                Get("title"),
                Get("status"),
                Get("date"),
                RepositoryFiles.ParseInlineList(Get("supersedes")),
                RepositoryFiles.ParseInlineList(Get("superseded-by")),
                RepositoryFiles.ParseInlineList(Get("amends")),
                RepositoryFiles.ParseInlineList(Get("amended-by")),
                Get("enforced-by")));

            string Get(string key) => fields.TryGetValue(key, out var value) ? value : string.Empty;
        }

        return records;
    }
}
