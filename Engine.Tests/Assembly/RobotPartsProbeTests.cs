using System.Diagnostics;
using System.Globalization;
using System.Text;
using Engine.Contracts;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Commands;
using Engine.Core.Hosting;
using Engine.Core.Import;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Kernel;
using Xunit.Abstractions;

namespace Engine.Tests.Assembly;

// Row P0.209 (TASK-0514, ADR-0207 item 2): a [Fact] that runs only when the setting ENGINE_ROBOT_FILES names a folder of the
// robot files of the owner. The files stay outside the repository, so the test skips in continuous integration and on each
// computer without the folder. A skip is not evidence: the numbers of a run go into the ledger entry of its task (ADR-0207 item 2).
public sealed class RobotFilesFactAttribute : FactAttribute
{
    public const string Setting = Scenarios.ScenarioHarness.RobotFilesSetting;

    public RobotFilesFactAttribute()
    {
        Skip = SkipReason(Environment.GetEnvironmentVariable(Setting), Directory.Exists, ManifoldGeometryBackend.IsNativeAvailable());
    }

    internal static string? SkipReason(string? folder, Func<string, bool> exists, bool nativeAvailable)
        => string.IsNullOrEmpty(folder) || !exists(folder)
            ? $"The setting {Setting} names no folder of robot files (ADR-0207 item 2)."
            : nativeAvailable ? null : "Native manifoldc is not available on this computer.";
}

public class RobotFilesFactAttributeTests
{
    // The probe runs only with a folder and the native backend. With no setting, a setting of a folder that does not exist, or
    // no native library, it skips with a reason.
    [Fact]
    public void The_Probe_Runs_Only_With_A_Folder_Of_Robot_Files_And_The_Native_Backend()
    {
        Assert.Null(RobotFilesFactAttribute.SkipReason("robots", _ => true, true));
        Assert.Contains("names no folder", RobotFilesFactAttribute.SkipReason(null, _ => true, true));
        Assert.Contains("names no folder", RobotFilesFactAttribute.SkipReason("", _ => true, true));
        Assert.Contains("names no folder", RobotFilesFactAttribute.SkipReason("robots", _ => false, true));
        Assert.Contains("manifoldc", RobotFilesFactAttribute.SkipReason("robots", _ => true, false));
    }
}

// Row P0.209 (TASK-0514, ADR-0207 items 2, 3 and 5): the measure of the STL files of the two robots of the owner. Each folder
// under the folder of the setting is one robot. For each file the probe gives the triangles, the box and the origin of the
// file, the count of the shells, and the result of the pair check of the file with a small box far from it: closed, refused
// with E-MESH-UNSUPPORTED, or refused with E-CHECK-WORK-LIMIT, with its time and the bytes that it allocated. The far box makes
// the check build the exact solid of the file and give the gap with little work. For each robot the probe then gives the work
// of each pair of files at the position of the files, and the result of one check of all its files. The parts stay at the
// position of the files, so a pair of the probe is not a pair of the assembled robot.
//
// The test asserts only that each file reads and imports and that each refusal has one of the two codes of the check. Each
// number goes into the report, which the setting ENGINE_ROBOT_REPORT can name as a file.
public sealed class RobotPartsProbeTests(ITestOutputHelper output)
{
    public const string ReportSetting = "ENGINE_ROBOT_REPORT";

    [RobotFilesFact]
    public async Task Each_Robot_File_And_Each_Pair_Gives_Its_Measure()
    {
        var root = Environment.GetEnvironmentVariable(RobotFilesFactAttribute.Setting)!;
        var report = new StringBuilder();
        report.AppendLine(CultureInfo.InvariantCulture, $"The work limit of one check is {CheckInterferenceQueryHandler.WorkLimit} tests, and the piece limit is {CheckInterferenceQueryHandler.PieceLimit}.");
        // Each folder under the folder of the setting is one robot; a folder of files with no robot folder measures nothing.
        var robots = Directory.GetDirectories(root).Order(StringComparer.Ordinal).ToList();
        Assert.NotEmpty(robots);
        foreach (var robot in robots)
            await Measure(robot, report);

        output.WriteLine(report.ToString());
        if (Environment.GetEnvironmentVariable(ReportSetting) is { Length: > 0 } file)
            await File.WriteAllTextAsync(file, report.ToString());
    }

    private static async Task Measure(string robot, StringBuilder report)
    {
        var files = Directory.GetFiles(robot, "*.stl", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToList();
        Assert.NotEmpty(files);

        using var backend = new ManifoldGeometryBackend();
        var assets = new AssetBytes();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend, assets: assets));
        try
        {
            var far = await Applied(session, new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 });
            far = await Applied(session, new TranslateCommand { BodyId = far, Dx = 100_000, Dy = 100_000, Dz = 100_000 });

            report.AppendLine().AppendLine(CultureInfo.InvariantCulture, $"## {Path.GetFileName(robot)}").AppendLine();
            report.AppendLine("| File | Bytes | Triangles | Shells | Box low (mm) | Box high (mm) | Origin in box | Check with a far box | Work | Time (ms) | Allocated (MB) |");
            report.AppendLine("|---|---:|---:|---:|---|---|---|---|---:|---:|---:|");
            var parts = new List<(string Name, Guid Id)>();
            long triangles = 0;
            foreach (var file in files)
            {
                var bytes = await File.ReadAllBytesAsync(file);
                var (floats, fault) = StlReader.Read(bytes);
                Assert.True(floats is not null, $"{file}: {fault?.Code} {fault?.Message}");
                var name = Path.GetFileName(file);
                var id = await Applied(session, new ImportStlCommand { Asset = assets.Add(bytes), BodyName = name });
                parts.Add((name, id));
                triangles += floats!.Length / 9;

                var (low, high) = Box(floats);
                var origin = low.All(v => v <= 0) && high.All(v => v >= 0);
                var (result, work, time, bytesUsed) = await Timed(session, $"{id},{far}");
                if (result.StartsWith(DiagnosticCodes.MeshUnsupported, StringComparison.Ordinal))
                    result += $"; the kernel: {KernelCause(floats)}";
                report.AppendLine(CultureInfo.InvariantCulture,
                    $"| {name} | {bytes.Length} | {floats.Length / 9} | {Shells(floats)} | {Point(low)} | {Point(high)} | {(origin ? "yes" : "no")} | {result} | {work} | {time} | {bytesUsed} |");
            }

            report.AppendLine().AppendLine(CultureInfo.InvariantCulture, $"Triangles of the robot: {triangles}.").AppendLine();
            report.AppendLine("| Pair at the position of the files | Result | Work | Time (ms) | Allocated (MB) |");
            report.AppendLine("|---|---|---:|---:|---:|");
            for (var i = 0; i < parts.Count; i++)
            {
                for (var j = i + 1; j < parts.Count; j++)
                {
                    var (result, work, time, bytesUsed) = await Timed(session, $"{parts[i].Id},{parts[j].Id}");
                    report.AppendLine(CultureInfo.InvariantCulture, $"| {parts[i].Name} × {parts[j].Name} | {result} | {work} | {time} | {bytesUsed} |");
                }
            }

            var full = await Timed(session, string.Join(",", parts.Select(part => part.Id)));
            report.AppendLine().AppendLine(CultureInfo.InvariantCulture,
                $"One check of the {parts.Count} files: {full.Result}, work {full.Work}, {full.Time} ms, {full.Allocated} MB allocated.");
        }
        finally
        {
            session.Close();
        }
    }

    private static async Task<Guid> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : throw new InvalidOperationException("No output bodyId.");
    }

    // One check with its result, its work, its time and the bytes that the process allocated meanwhile. A refusal must have the
    // code of an open mesh or of the bound of work (ADR-0206 items 3 and 4).
    // The message of the count of pieces cites item 4, and the message of the count of tests cites item 3.
    private static async Task<(string Result, string Work, long Time, string Allocated)> Timed(DocumentSession session, string bodyIds)
    {
        var allocated = GC.GetTotalAllocatedBytes(precise: true);
        var clock = Stopwatch.StartNew();
        var answer = await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = bodyIds });
        var time = clock.ElapsedMilliseconds;
        var used = ((GC.GetTotalAllocatedBytes(precise: true) - allocated) / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture);
        if (answer.Error is { } error)
        {
            Assert.True(error.Code is DiagnosticCodes.MeshUnsupported or DiagnosticCodes.CheckWorkLimit, $"{error.Code} {error.Message}");
            var reason = error.Code == DiagnosticCodes.CheckWorkLimit && error.Message.Contains("(ADR-0206 item 4)", StringComparison.Ordinal)
                ? "piece limit"
                : error.Code == DiagnosticCodes.CheckWorkLimit ? "work limit" : "open mesh";
            return ($"{error.Code} ({reason})", "-", time, used);
        }

        var classes = answer.Result!.Pairs.GroupBy(pair => pair.Class).OrderBy(group => group.Key)
            .Select(group => $"{group.Count()} {group.Key.ToString().ToLowerInvariant()}");
        return (string.Join(", ", classes), answer.Result.Work.ToString(CultureInfo.InvariantCulture), time, used);
    }

    // The check gives one code for each cause of an open mesh (ADR-0182 item 4). This gives the cause in the kernel for the
    // triangles of the file as they are, with no point joined: the message of the exception of KernelSolid.Mesh, or the result of
    // the volume and of the test of the B-rep. The check reads the triangles of the backend, so this is a lead to the cause.
    private static string KernelCause(float[] floats)
    {
        var vertices = new Vector3R[floats.Length / 3];
        for (var i = 0; i < vertices.Length; i++)
            vertices[i] = Vector3R.FromDoubles(floats[3 * i], floats[(3 * i) + 1], floats[(3 * i) + 2]);
        try
        {
            var solid = KernelSolid.Mesh(Guid.Empty, "mesh", vertices, Enumerable.Range(0, vertices.Length).ToArray());
            return solid.Volume().Sign <= 0 ? "the volume is not above zero" : Brep.Of(solid).Valid ? "a valid solid" : "the B-rep is not valid";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ex.Message;
        }
    }

    private static (float[] Low, float[] High) Box(float[] floats)
    {
        float[] low = [float.MaxValue, float.MaxValue, float.MaxValue], high = [float.MinValue, float.MinValue, float.MinValue];
        for (var i = 0; i < floats.Length; i++)
        {
            low[i % 3] = Math.Min(low[i % 3], floats[i]);
            high[i % 3] = Math.Max(high[i % 3], floats[i]);
        }

        return (low, high);
    }

    private static string Point(float[] p) => string.Create(CultureInfo.InvariantCulture, $"({p[0]:0.##}, {p[1]:0.##}, {p[2]:0.##})");

    // The count of the shells of the file: two triangles with a common edge of two equal points are in one shell. This count is
    // independent of the code of the check, which joins its shells in the same way (ADR-0182 item 7).
    private static int Shells(float[] floats)
    {
        var count = floats.Length / 9;
        var parent = Enumerable.Range(0, count).ToArray();
        int Root(int t)
        {
            while (parent[t] != t)
                t = parent[t] = parent[parent[t]];
            return t;
        }

        var points = new Dictionary<(float, float, float), int>();
        int PointOf(int t, int k)
        {
            var key = (floats[(9 * t) + (3 * k)] + 0f, floats[(9 * t) + (3 * k) + 1] + 0f, floats[(9 * t) + (3 * k) + 2] + 0f);
            if (!points.TryGetValue(key, out var index))
                points[key] = index = points.Count;
            return index;
        }

        var edges = new Dictionary<(int, int), int>();
        for (var t = 0; t < count; t++)
        {
            for (var k = 0; k < 3; k++)
            {
                var (p, q) = (PointOf(t, k), PointOf(t, (k + 1) % 3));
                var edge = p < q ? (p, q) : (q, p);
                if (edges.TryGetValue(edge, out var other))
                    parent[Root(t)] = Root(other);
                else
                    edges[edge] = t;
            }
        }

        return Enumerable.Range(0, count).Select(Root).Distinct().Count();
    }
}
