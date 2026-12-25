using System.Globalization;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;

namespace Design.Tests.Scenarios;

// ADR-0244 item 1 (phase P28, TASK-0557): a scenario is the builder of a Document and its criteria as data. The builder sends
// commands through a DocumentSession and gives the handle of each body that a criterion names, by its name in the scenario.
// The harness builds the Document, checks each criterion and gives one outcome for each criterion. It does not assert, so a
// test asserts that each outcome passed and the program eng/scenario-run prints each outcome (item 3).
internal sealed record ScenarioContext(DocumentSession Session, AssetBytes Assets, string? RobotFiles);

// Item 1: NeedsRobotFiles is true for a scenario whose builder reads the STL files of the owner, which are not in the
// repository: the setting ENGINE_ROBOT_FILES names their folder, as for the probe of the robot parts.
internal sealed record Scenario(
    string Name,
    string Row,
    Func<ScenarioContext, Task<IReadOnlyDictionary<string, Guid>>> Build,
    IReadOnlyList<Criterion> Criteria,
    bool NeedsRobotFiles = false);

// Item 2: the kinds of criteria. Each kind is a record of data, and the harness holds the one check of each kind.
internal abstract record Criterion
{
    public abstract string Text { get; }

    // A length in mm for a person to read: at most three decimals, with a point in each culture. A check uses the exact number.
    public static string Mm(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    public static string Mm(Aabb box) => $"({Mm(box.MinX)}, {Mm(box.MinY)}, {Mm(box.MinZ)}) to ({Mm(box.MaxX)}, {Mm(box.MaxY)}, {Mm(box.MaxZ)})";
}

// The builder gives exactly these names, and the Document holds exactly their bodies. With DocumentNames, the name of each body
// in the Document is its name in the scenario.
internal sealed record BodiesAre(IReadOnlyList<string> Names, bool DocumentNames) : Criterion
{
    public override string Text => $"{Names.Count} bodies{(DocumentNames ? " with these names in the Document" : "")}";
}

// The box of the body is this box: exactly with a tolerance of 0, or each bound to the tolerance in mm (a curved body gives the
// box of its facets).
internal sealed record BoxIs(string Body, Aabb Box, double Tolerance = 0) : Criterion
{
    public override string Text => $"the box of {Body} is {Mm(Box)}{(Tolerance > 0 ? $", within {Mm(Tolerance)} mm" : "")}";
}

// An envelope: the lowest point of the box of the body is at Z or above.
internal sealed record LowestAt(string Body, double Z) : Criterion
{
    public override string Text => $"{Body} is not under z {Mm(Z)}";
}

// The pair check (CheckInterference) of two bodies gives this class, the pair is intended or not, and it is no fault.
internal sealed record PairIs(string A, string B, PairClass Class, bool Intended) : Criterion
{
    public override string Text => $"{A} and {B} are {Class.ToString().ToLowerInvariant()}{(Intended ? ", intended" : "")}";
}

// The Document holds this count of joints.
internal sealed record JointCountIs(int Count) : Criterion
{
    public override string Text => $"{Count} joints";
}

// The check of the Document as it is (CheckPoses with one empty pose) finds no fault: each pair that overlaps
// is one of the intended pairs. Margin is in mm.
internal sealed record NoFault(IReadOnlyList<(string A, string B)> Intended, double Margin) : Criterion
{
    public override string Text => $"no fault in the Document as it is, with {Intended.Count} intended pairs";
}

// The word of CheckFits for the Document, then each one of its lines and no other line: the function, the word, the reason and the total gap in mm,
// each one null when the line does not hold it.
internal sealed record FitsAre(string Verdict, IReadOnlyList<(string? Function, string Verdict, string? Reason, double? Gap)> Lines) : Criterion
{
    public override string Text => $"the gaps are {Verdict}: {Shown(Lines)}";

    public static string Shown(IEnumerable<(string? Function, string Verdict, string? Reason, double? Gap)> lines) => string.Join("; ", lines.Select(line =>
        $"{line.Function ?? "no function"} {line.Verdict}{(line.Reason is { } reason ? $" ({reason})" : "")}{(line.Gap is { } gap ? $" {Mm(gap)} mm" : "")}"));
}

// A save and an open give the same body records (handle, kind, name, visibility), the same boxes and the same version.
internal sealed record SaveAndOpen : Criterion
{
    public override string Text => "a save and an open give the same bodies";
}

internal sealed record ScenarioOutcome(string Criterion, bool Passed, string Detail);

internal static class ScenarioHarness
{
    // The setting that names the folder of the robot files of the owner, as for the probe of the robot parts.
    public const string RobotFilesSetting = "ENGINE_ROBOT_FILES";

    // The criterion of an outcome that is not a criterion of the scenario: the builder failed.
    public const string BuildText = "the builder sends its commands";

    // Builds the Document of the scenario in a new session on a new backend, and gives one outcome for each criterion, in the
    // order of the scenario. When the builder fails, the only outcome is the failure of BuildText. The folder takes the file of
    // the criterion SaveAndOpen.
    public static async Task<IReadOnlyList<ScenarioOutcome>> Run(Scenario scenario, Func<IGeometryBackend> backends, string folder, string? robotFiles)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(backends);
        var path = Path.Combine(folder, scenario.Name + DocumentFile.Extension);
        var backend = backends();
        var assets = new AssetBytes();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend, assets: assets));
        try
        {
            if (scenario.Criteria.OfType<SaveAndOpen>().Any())
                DocumentFile.Create(session, path);
            IReadOnlyDictionary<string, Guid> bodies;
            try
            {
                bodies = await scenario.Build(new ScenarioContext(session, assets, robotFiles));
            }
            catch (Exception failure)
            {
                return [new ScenarioOutcome(BuildText, false, failure.Message)];
            }

            var outcomes = new List<ScenarioOutcome>(scenario.Criteria.Count);
            foreach (var criterion in scenario.Criteria)
            {
                if (criterion is SaveAndOpen)
                    continue;
                outcomes.Add(await Checked(criterion, () => Check(session, bodies, criterion)));
            }

            if (scenario.Criteria.OfType<SaveAndOpen>().FirstOrDefault() is { } save)
            {
                var before = await Bodies(session);
                session.Close();
                outcomes.Add(await Checked(save, () => Reopened(backends, path, before)));
            }

            return outcomes;
        }
        finally
        {
            session.Close();
            (backend as IDisposable)?.Dispose();
        }
    }

    private static async Task<ScenarioOutcome> Checked(Criterion criterion, Func<Task<(bool Passed, string Detail)>> check)
    {
        try
        {
            var (passed, detail) = await check();
            return new ScenarioOutcome(criterion.Text, passed, detail);
        }
        catch (Exception failure)
        {
            return new ScenarioOutcome(criterion.Text, false, failure.Message);
        }
    }

    private static Guid Of(IReadOnlyDictionary<string, Guid> bodies, string name)
        => bodies.TryGetValue(name, out var id) ? id : throw new InvalidOperationException($"The builder gives no body named '{name}'.");

    private static async Task<Aabb> Box(DocumentSession session, Guid body)
    {
        var result = await session.Query<object>(new GetBoundingBoxQuery { BodyId = body });
        return result.Result is Aabb box ? box : throw new InvalidOperationException($"{result.Error?.Code} {result.Error?.Message}");
    }

    private static bool Near(Aabb a, Aabb b, double tolerance)
        => Math.Abs(a.MinX - b.MinX) <= tolerance && Math.Abs(a.MinY - b.MinY) <= tolerance && Math.Abs(a.MinZ - b.MinZ) <= tolerance
           && Math.Abs(a.MaxX - b.MaxX) <= tolerance && Math.Abs(a.MaxY - b.MaxY) <= tolerance && Math.Abs(a.MaxZ - b.MaxZ) <= tolerance;

    private static async Task<(bool Passed, string Detail)> Check(DocumentSession session, IReadOnlyDictionary<string, Guid> bodies, Criterion criterion)
    {
        switch (criterion)
        {
            case BodiesAre expected:
            {
                var live = await session.Read((document, _) => document.Bodies.Select(body => (body.Handle.Id, body.Name)).ToList());
                var names = bodies.Keys.Order(StringComparer.Ordinal).ToList();
                if (!names.SequenceEqual(expected.Names.Order(StringComparer.Ordinal), StringComparer.Ordinal))
                    return (false, $"the builder gives the names {string.Join(", ", names)}");
                if (!live.Select(body => body.Id).ToHashSet().SetEquals(bodies.Values) || live.Count != bodies.Count)
                    return (false, $"the Document holds {live.Count} bodies, and the builder gives {bodies.Count}");
                var byId = bodies.ToDictionary(pair => pair.Value, pair => pair.Key);
                var renamed = live.Where(body => expected.DocumentNames && body.Name != byId[body.Id]).Select(body => $"{byId[body.Id]} has the name '{body.Name}'").ToList();
                return (renamed.Count == 0, string.Join("; ", renamed));
            }

            case BoxIs expected:
            {
                var box = await Box(session, Of(bodies, expected.Body));
                var passed = expected.Tolerance > 0 ? Near(expected.Box, box, expected.Tolerance) : expected.Box == box;
                return (passed, $"the box is {Criterion.Mm(box)}");
            }

            case LowestAt expected:
            {
                var box = await Box(session, Of(bodies, expected.Body));
                return (box.MinZ >= expected.Z, $"the lowest z is {Criterion.Mm(box.MinZ)}");
            }

            case PairIs expected:
            {
                var (a, b) = (Of(bodies, expected.A), Of(bodies, expected.B));
                var result = await session.Query<InterferenceInfo>(new CheckInterferenceQuery
                {
                    BodyIds = $"{a},{b}",
                    IntendedPairs = expected.Intended ? $"{a}:{b}" : null,
                });
                if (result.Error is not null)
                    return (false, $"{result.Error.Code} {result.Error.Message}");
                if (result.Result!.Pairs is not [var pair])
                    return (false, $"the check gives {result.Result.Pairs.Count} pairs");
                var passed = pair.Class == expected.Class && pair.Intended == expected.Intended && !pair.Fault;
                return (passed, $"the class is {pair.Class} with a gap of {Criterion.Mm(pair.Gap)} mm, intended {pair.Intended}, fault {pair.Fault}");
            }

            case JointCountIs expected:
            {
                var count = await session.Read((document, _) => document.Joints.Count);
                return (count == expected.Count, $"the Document holds {count} joints");
            }

            case NoFault expected:
            {
                var pairs = string.Join(",", expected.Intended.Select(pair => $"{Of(bodies, pair.A)}:{Of(bodies, pair.B)}"));
                var result = await session.Query<PosesInfo>(new CheckPosesQuery
                {
                    Poses = "",
                    IntendedPairs = pairs.Length == 0 ? null : pairs,
                    Margin = expected.Margin,
                });
                if (result.Error is not null)
                    return (false, $"{result.Error.Code} {result.Error.Message}");
                var pose = result.Result!.Poses.Single();
                var byId = bodies.ToDictionary(pair => pair.Value, pair => pair.Key);
                string Name(Guid id) => byId.TryGetValue(id, out var name) ? name : id.ToString();
                var faults = pose.Faults.Select(pair => $"{Name(pair.BodyIdA)} x {Name(pair.BodyIdB)}").ToList();
                return (pose.State == "checked" && faults.Count == 0, $"state {pose.State}, {pose.Checked} pairs checked, faults [{string.Join(", ", faults)}]");
            }

            case FitsAre expected:
            {
                var result = await session.Query<FitsCheckInfo>(new CheckFitsQuery());
                if (result.Error is not null)
                    return (false, $"{result.Error.Code} {result.Error.Message}");
                var lines = result.Result!.Lines.Select(line => (line.Function, line.Verdict, line.Reason, Gap: line.TotalGap)).ToList();
                var passed = result.Result.Verdict == expected.Verdict && lines.Count == expected.Lines.Count
                    && lines.Zip(expected.Lines).All(pair => (pair.First.Function, pair.First.Verdict, pair.First.Reason) == (pair.Second.Function, pair.Second.Verdict, pair.Second.Reason)
                        && (pair.First.Gap is { } gap && pair.Second.Gap is { } wanted ? Math.Abs(gap - wanted) <= 1e-9 : pair.First.Gap is null && pair.Second.Gap is null));
                return (passed, $"the check gives {result.Result.Verdict}: {FitsAre.Shown(lines)}");
            }

            default:
                throw new InvalidOperationException($"The harness has no check of the criterion {criterion.GetType().Name}.");
        }
    }

    // A save and an open compare the body records, the box of each body by its handle, and the version.
    internal sealed record Snapshot(List<BodyRecord> Records, SortedDictionary<Guid, Aabb> Boxes, long Version);

    private static async Task<Snapshot> Bodies(DocumentSession session)
    {
        var records = await session.Read((document, _) => document.Bodies.OrderBy(body => body.Handle.Id).ToList());
        var boxes = new SortedDictionary<Guid, Aabb>();
        foreach (var record in records)
            boxes.Add(record.Handle.Id, await Box(session, record.Handle.Id));
        return new Snapshot(records, boxes, await session.Read((document, _) => document.Version));
    }

    // Each difference of the snapshot after the open from the snapshot before the save, and the warnings of the open.
    internal static List<string> Differences(Snapshot before, Snapshot after, int warnings)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        var differences = new List<string>();
        if (warnings > 0)
            differences.Add($"{warnings} warnings at the open");
        if (after.Version != before.Version)
            differences.Add($"the version is {after.Version}, and it was {before.Version}");
        if (!after.Records.SequenceEqual(before.Records))
            differences.Add("the body records are not the same");
        if (!after.Boxes.SequenceEqual(before.Boxes))
            differences.Add("the boxes are not the same");
        return differences;
    }

    private static async Task<(bool Passed, string Detail)> Reopened(Func<IGeometryBackend> backends, string path, Snapshot before)
    {
        var backend = backends();
        var opened = new DocumentSession(DesignHosting.CreateDefault(backend));
        try
        {
            var warnings = await DocumentFile.Open(opened, path);
            var after = await Bodies(opened);
            var differences = Differences(before, after, warnings.Count);
            return (differences.Count == 0, differences.Count == 0 ? $"{after.Records.Count} bodies, version {after.Version}" : string.Join("; ", differences));
        }
        finally
        {
            opened.Close();
            (backend as IDisposable)?.Dispose();
        }
    }
}
