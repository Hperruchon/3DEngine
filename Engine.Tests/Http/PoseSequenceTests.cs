using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Engine.Api.Http;
using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Engine.Tests.Http;

// Row K28, step 1 (ADR-0207 item 6, TASK-0519): a sequence of poses on the preview of a proposal, with no new engine code. For
// each pose an agent posts one proposal of SetJointValue commands, reads the pair checks of its preview, and withdraws it, as
// docs/guides/agent-loop.md says. The scene has a root, four legs of a hip and a knee, and a slider whose child goes into the
// root at one pose. The test measures one pose and 20 poses and writes the times; the guide records them. The check is of
// each pose, and not of the path between two poses.
public sealed class PoseSequenceTests(ITestOutputHelper output)
{
    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<Guid> Box(DocumentSession session, double x, double y, double z)
        => Output(await Applied(session, new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z }), "bodyId");

    private static AddJointCommand Joint(string kind, Guid parent, string parentFace, Guid child, string childFace) => new()
    {
        Kind = kind,
        ParentBodyId = parent,
        ParentFeatureId = parent,
        ParentElement = parentFace,
        ChildBodyId = child,
        ChildFeatureId = child,
        ChildElement = childFace,
    };

    // The scene: a root of 100 x 60 x 10 mm; on each side face a hip pivot to a thigh, and on the end face of each thigh a knee
    // pivot to a shin; on the top face a slider to a probe of 10 mm; and an obstacle of 10 mm that no joint holds, from 30 to 40 mm
    // above the centre of the root. The probe stays apart from the obstacle at the start.
    private sealed record Scene(Guid Root, Guid Probe, Guid Obstacle, Guid[] Hips, Guid[] Knees, Guid Slider, (Guid, Guid)[] Joined);

    private static async Task<Scene> Build(DocumentSession session)
    {
        var root = await Box(session, 100, 60, 10);
        var (hips, knees, joined) = (new List<Guid>(), new List<Guid>(), new List<(Guid, Guid)>());
        foreach (var face in new[] { "+x", "-x", "+y", "-y" })
        {
            var thigh = await Box(session, 8, 8, 30);
            var shin = await Box(session, 6, 6, 40);
            hips.Add(Output(await Applied(session, Joint(JointRecord.Pivot, root, face, thigh, "-z") with { Cos = 1, Sin = 0 }), "jointId"));
            knees.Add(Output(await Applied(session, Joint(JointRecord.Pivot, thigh, "+z", shin, "-z") with { Cos = 1, Sin = 0 }), "jointId"));
            joined.AddRange([Ordered(root, thigh), Ordered(thigh, shin)]);
        }

        var probe = await Box(session, 10, 10, 10);
        var slider = Output(await Applied(session, Joint(JointRecord.Slider, root, "+z", probe, "-z") with { Distance = 5, LowerDistance = 0, UpperDistance = 30 }), "jointId");
        var obstacle = await Box(session, 10, 10, 10);
        await Applied(session, new PlaceBodyCommand { BodyId = obstacle, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 35 });
        joined.Add(Ordered(root, probe));
        return new Scene(root, probe, obstacle, [.. hips], [.. knees], slider, [.. joined]);
    }

    // The envelope of one SetJointValue. The client turns the degrees of a gait table into a cosine and a sine (determinism rule
    // 2), so the command records those numbers and no angle.
    private static string Turn(Guid joint, double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return $"{{\"name\":\"SetJointValue\",\"schemaVersion\":1,\"commandId\":\"{Guid.NewGuid()}\",\"parameters\":{{\"jointId\":\"{joint}\",\"cos\":{Number(Math.Cos(radians))},\"sin\":{Number(Math.Sin(radians))}}}}}";
    }

    private static string Slide(Guid joint, double distance)
        => $"{{\"name\":\"SetJointValue\",\"schemaVersion\":1,\"commandId\":\"{Guid.NewGuid()}\",\"parameters\":{{\"jointId\":\"{joint}\",\"distance\":{Number(distance)}}}}}";

    // The two bodies of a pair in one order.
    private static (Guid, Guid) Ordered(Guid a, Guid b) => a.CompareTo(b) < 0 ? (a, b) : (b, a);

    // A pair that overlaps after the commands and that no joint joins. A joint joins its two bodies at a contact. Until row K33 the
    // rounding of the placements gave that contact at a turned pose a class of touching, of overlapping with a volume near 1e-13,
    // or of apart with a gap near 1e-15 (register R-0093). ADR-0225 (TASK-0537): the contact is touching at each pose.
    private static bool Fault(JsonElement pair)
        => pair.GetProperty("after") is { ValueKind: JsonValueKind.Object } after
            && after.GetProperty("state").GetString() == "overlapping"
            && after.GetProperty("check").GetProperty("fault").GetBoolean();

    // One pose as an agent sends it: the post, the preview, the withdraw. It gives the pairs that overlap with a fault after the
    // commands, and the checks of the preview for a message.
    private static async Task<(List<(Guid A, Guid B)> Overlaps, string Checks, List<(Guid, Guid)> Changed)> Pose(HttpClient http, int index, IEnumerable<string> envelopes)
    {
        var json = $"{{\"summary\":\"pose {index}\",\"commands\":[{string.Join(",", envelopes)}]}}";
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var posted = await http.PostAsync("/proposals", content);
        var text = await posted.Content.ReadAsStringAsync();
        Assert.True(posted.StatusCode == HttpStatusCode.Created, $"The post of pose {index} gave {posted.StatusCode}: {text}");
        var id = JsonDocument.Parse(text).RootElement.GetProperty("id").GetGuid();

        using var preview = await http.GetAsync($"/proposals/{id}/preview");
        var body = JsonDocument.Parse(await preview.Content.ReadAsStringAsync()).RootElement;
        Assert.True(preview.StatusCode == HttpStatusCode.OK, $"The preview of pose {index} gave {preview.StatusCode}: {body}");
        Assert.Equal("ready", body.GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("failedIndex").ValueKind);
        var overlaps = body.GetProperty("checks").EnumerateArray()
            .Where(Fault)
            .Select(pair => (pair.GetProperty("bodyIdA").GetGuid(), pair.GetProperty("bodyIdB").GetGuid()))
            .ToList();

        using var withdrawn = await http.DeleteAsync($"/proposals/{id}");
        Assert.True(withdrawn.IsSuccessStatusCode, $"The withdraw of pose {index} gave {withdrawn.StatusCode}.");
        var changed = body.GetProperty("checks").EnumerateArray()
            .Select(pair => Ordered(pair.GetProperty("bodyIdA").GetGuid(), pair.GetProperty("bodyIdB").GetGuid()))
            .ToList();
        return (overlaps, body.GetProperty("checks").ToString(), changed);
    }

    // The gait: each hip swings by ±25 degrees and each knee bends by 0 to 40 degrees, in a cycle of 20 poses; at pose 7 the
    // probe slides up into the obstacle (from 27 to 37 mm), and at each other pose it stays from 10 to 20 mm.
    private static IEnumerable<string> Gait(Scene scene, int step)
    {
        var phase = step * 2 * Math.PI / 20;
        for (var leg = 0; leg < 4; leg++)
        {
            var shift = leg % 2 == 0 ? 0 : Math.PI;
            yield return Turn(scene.Hips[leg], 25 * Math.Sin(phase + shift));
            yield return Turn(scene.Knees[leg], 20 + (20 * Math.Cos(phase + shift)));
        }

        yield return Slide(scene.Slider, step == 7 ? 22 : 5);
    }

    [Trait(OneSystem.Trait, OneSystem.Linux)]
    [Fact]
    public async Task Twenty_Poses_Through_The_Preview_Give_The_Overlap_Of_One_Pose_And_Change_Nothing()
    {
        using var host = new EngineHost(new InProcessMeshBackend(), forks: () => new InProcessMeshBackend());
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(new DocumentFolder(Path.Combine(Path.GetTempPath(), "3de-poses-" + Guid.NewGuid().ToString("N"))));
        builder.AddEngineSurface(host);
        await using var app = builder.Build();
        app.MapEngineSurface();
        await app.StartAsync();
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()), Timeout = TimeSpan.FromSeconds(120) };

        var scene = await Build(host.Session);
        var version = await host.Session.Read((document, _) => document.Version);

        var first = Stopwatch.StartNew();
        var (none, start, _) = await Pose(http, 0, Gait(scene, 0));
        first.Stop();
        Assert.True(none.Count == 0, start);

        var all = Stopwatch.StartNew();
        var found = new List<int>();
        var probe = (new[] { scene.Obstacle, scene.Probe }.Min(), new[] { scene.Obstacle, scene.Probe }.Max());
        for (var step = 0; step < 20; step++)
        {
            var (overlaps, checks, changed) = await Pose(http, step, Gait(scene, step));

            // ADR-0225 items 2 and 3: the state of a joined contact does not change at a turned pose.
            Assert.True(!changed.Intersect(scene.Joined).Any(), $"pose {step}: a joined pair changes its state: {checks}");
            if (overlaps.Count > 0)
            {
                Assert.True(overlaps.SequenceEqual([probe]), $"pose {step}: {checks}");
                found.Add(step);
            }
        }

        all.Stop();
        Assert.Equal([7], found);
        Assert.Equal(version, await host.Session.Read((document, _) => document.Version));
        output.WriteLine($"one pose: {first.ElapsedMilliseconds} ms; 20 poses: {all.ElapsedMilliseconds} ms; {version} entries in the log; 9 commands for each pose");
    }
}
