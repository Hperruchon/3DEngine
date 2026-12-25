namespace Design.Tests.Governance;

// The gate for three task fields in docs/templates.md. The field governed-by
// must equal the set of ADRs in force whose affects patterns intersect the
// write set of the task, so that an absent ADR is an error and not an
// assumption. The field depends-on must name a task that exists. The field
// status must come from the set, and the identifier must match the file name;
// until TASK-0043 a status such as "ready" turned two checks off (codebase
// review of 2026-09-30, finding T5).
//
// Only a Ready or Active task is checked for governed-by. A closed task is a
// record. The rules review of 2026-09-25 found nine closed tasks that differ
// from the rule, because ADR-0018 to ADR-0021 arrived after those tasks closed.
public class TaskGovernanceGateTests
{
    private static readonly string[] NotInForce = ["Proposed", "Withdrawn", "Rejected"];

    private static readonly string[] OpenStatuses = ["Ready", "Active"];

    private static readonly string[] Statuses = ["Ready", "Active", "Done", "Deferred"];

    private sealed record Adr(string Id, IReadOnlyList<string> Affects);

    [Fact]
    public void Each_Task_Has_A_Status_From_The_Set_And_An_Identifier_That_Matches_Its_File_Name()
    {
        var problems = new List<string>();

        foreach (var task in RepositoryFiles.Tasks())
        {
            var name = Path.GetFileName(task.File);

            if (!Statuses.Contains(task.Status))
                problems.Add($"{name}: status '{task.Status}' is not one of {string.Join(", ", Statuses)}");

            if (task.Id != name[..9])
                problems.Add($"{name}: front matter says {task.Id}");
        }

        Assert.True(
            problems.Count == 0,
            "docs/templates.md, section 2: a task has one of four statuses, and its identifier is in "
            + "its file name. A value outside the set would turn the other checks off.\n  "
            + string.Join("\n  ", problems));
    }

    [Fact]
    public void Each_Open_Task_Lists_Exactly_The_Adrs_Whose_Affects_Intersect_Its_Write_Set()
    {
        var problems = GovernedByProblems(task => OpenStatuses.Contains(task.Status));

        Assert.True(
            problems.Count == 0,
            "governed-by must equal the ADRs in force whose affects intersect writes. See docs/templates.md, "
            + "section 2. Correct the field, the write set, or the affects field of the ADR.\n  "
            + string.Join("\n  ", problems));
    }

    // The work of the gate for each task that the filter keeps. TASK-0461: PathPatternWorkTests also gives the newest tasks of
    // each status, because when no task is open the gate gives no pattern to PathPattern, and an empty count is not evidence.
    //
    // Finding T199 of the codebase review of 2026-11-25 (TASK-0473): when texts is not null, the gate adds each text that it can
    // give to PathPattern, from the same objects and with no second read of a file: each pattern of the field affects of an ADR
    // in force and each path that a kept task writes. PatternsIntersect asks for the expression of both texts of a pair.
    internal static List<string> GovernedByProblems(Func<WriteSetCheck.TaskRecord, bool> keep, HashSet<string>? texts = null)
    {
        var adrs = AdrsInForce();
        var problems = new List<string>();
        texts?.UnionWith(adrs.SelectMany(adr => adr.Affects));

        foreach (var task in RepositoryFiles.Tasks().Where(keep))
        {
            var written = task.Written.ToArray();
            texts?.UnionWith(written);
            var expected = adrs
                .Where(a => a.Affects.Any(pattern => written.Any(path => RepositoryFiles.PatternsIntersect(pattern, path))))
                .Select(a => a.Id)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray();

            var declared = RepositoryFiles.ParseInlineList(task.Fields.GetValueOrDefault("governed-by"))
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray();

            var missing = expected.Except(declared, StringComparer.Ordinal).ToArray();
            var extra = declared.Except(expected, StringComparer.Ordinal).ToArray();

            if (missing.Length > 0)
                problems.Add($"{task.Id}: governed-by lacks {string.Join(", ", missing)}, whose affects intersect the write set");

            if (extra.Length > 0)
                problems.Add($"{task.Id}: governed-by names {string.Join(", ", extra)}, which affect no path in the write set or are not in force");
        }

        return problems;
    }

    // ADR-0293: a cleaning removes old Done tasks, so a closed task can depend on a task that left. A closed task is a record.
    [Fact]
    public void Each_Depends_On_Of_An_Open_Task_Names_A_Task_That_Exists()
    {
        var tasks = RepositoryFiles.Tasks();
        var known = tasks.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);

        var problems = tasks
            .Where(t => t.Status != "Done")
            .SelectMany(t => RepositoryFiles.ParseInlineList(t.Fields.GetValueOrDefault("depends-on"))
                .Where(id => !known.Contains($"TASK-{id}"))
                .Select(id => $"{t.Id}: depends-on names {id}, which is not a task file. Do not name a task that left: it is Done"))
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n  ", problems));
    }

    private static List<Adr> AdrsInForce()
    {
        var adrs = new List<Adr>();

        foreach (var file in Directory.EnumerateFiles(RepositoryFiles.Path("docs", "adr"), "0*.md"))
        {
            var fields = RepositoryFiles.ReadFrontMatter(File.ReadAllText(file));
            if (fields is null || NotInForce.Contains(fields.GetValueOrDefault("status", string.Empty)))
                continue;

            // Finding T5 of the codebase review of 2026-09-30 (R-0031, TASK-0320): one reader for the patterns of each form.
            var affects = RepositoryFiles.AffectsPatterns(fields.GetValueOrDefault("affects"), Path.GetFileName(file));

            adrs.Add(new Adr(fields.GetValueOrDefault("id", Path.GetFileName(file)[..4]), affects));
        }

        return adrs;
    }
}
