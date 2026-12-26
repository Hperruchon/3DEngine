namespace Design.Tests.Governance;

// The gate for three task fields in docs/templates.md. The field governed-by
// names only ADRs in force. The field depends-on must name a task that exists.
// The field status must come from the set, and the identifier must match the file
// name; until TASK-0043 a status such as "ready" turned two checks off (codebase
// review of 2026-09-30, finding T5).
//
// Until ADR-0823 each ADR listed its files, and governed-by was equal to the ADRs
// whose files met the write set of the task.
//
// Only a Ready or Active task is checked for governed-by. A closed task is a
// record.
public class TaskGovernanceGateTests
{
    private static readonly string[] NotInForce = ["Proposed", "Withdrawn", "Rejected"];

    private static readonly string[] OpenStatuses = ["Ready", "Active"];

    private static readonly string[] Statuses = ["Ready", "Active", "Done", "Deferred"];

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
    public void Each_Open_Task_Names_Only_Adrs_In_Force()
    {
        var inForce = AdrsInForce();

        var problems = RepositoryFiles.Tasks()
            .Where(task => OpenStatuses.Contains(task.Status))
            .SelectMany(task => RepositoryFiles.ParseInlineList(task.Fields.GetValueOrDefault("governed-by"))
                .Where(id => !inForce.Contains(id))
                .Select(id => $"{task.Id}: governed-by names {id}, which is not an ADR in force"))
            .ToArray();

        Assert.True(problems.Length == 0, "docs/templates.md, section 2.\n  " + string.Join("\n  ", problems));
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

    private static HashSet<string> AdrsInForce()
    {
        var adrs = new HashSet<string>(StringComparer.Ordinal);

        foreach (var file in Directory.EnumerateFiles(RepositoryFiles.Path("docs", "adr"), "0*.md"))
        {
            var fields = RepositoryFiles.ReadFrontMatter(File.ReadAllText(file));
            if (fields is not null && !NotInForce.Contains(fields.GetValueOrDefault("status", string.Empty)))
                adrs.Add(fields.GetValueOrDefault("id", Path.GetFileName(file)[..4]));
        }

        return adrs;
    }
}
