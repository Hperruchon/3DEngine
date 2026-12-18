using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Engine.Api.Http;
using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Commands;
using Engine.Core.Export;
using Engine.Core.Proposing;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Engine.Tests.Assembly;

// The tests of the arrangement with no file: they run each time, in continuous integration too.
public sealed class SixpackArrangementTests
{
    private static JointRecord Pivot(double[] parent, double[] child, double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return new JointRecord(Guid.Empty, JointRecord.Pivot, Guid.Empty, Connector(parent), Guid.Empty, Connector(child), new JointValue(Math.Cos(radians), Math.Sin(radians), 0), null);
    }

    private static JointRecord Fixed(double[] parent, DatumFrame child)
        => new(Guid.Empty, JointRecord.Fixed, Guid.Empty, Connector(parent), Guid.Empty, new JointConnector(null, null, child), new JointValue(1, 0, 0), null);

    private static JointConnector Connector(double[] p)
        => new(null, null, JointTree.MeshFrame((p[0], p[1], p[2]), (p[3], p[4], p[5]), (p[6], p[7], p[8]))!);

    private static void Near((double X, double Y, double Z) expected, (double X, double Y, double Z) actual, double close = 1e-9)
        => Assert.True(
            Math.Abs(actual.X - expected.X) < close && Math.Abs(actual.Y - expected.Y) < close && Math.Abs(actual.Z - expected.Z) < close,
            $"Expected {expected}, got {actual}.");

    private static (BodyPlacement Bracket, BodyPlacement Leg) Chain(Sixpack.Leg leg, double hip, double knee)
    {
        var bracket = JointTree.Child(BodyPlacement.Identity, Pivot(Sixpack.HipOnBody(leg), Sixpack.HipOnBracket, hip));
        return (bracket, JointTree.Child(bracket, Pivot(Sixpack.KneeOnBracket(), Sixpack.KneeOnLeg, knee)));
    }

    // ADR-0216 item 1: the joints at zero put each part where the confirmed picture has it. The shafts of the front legs are on
    // the pins of the caps, the boss of the bracket is on the horn, the knee axis is 34 mm below the horn, and the blade points
    // out and 60 degrees down.
    [Fact]
    public void The_Joints_At_Zero_Give_The_Confirmed_Arrangement()
    {
        Assert.True(Math.Abs(Sixpack.Of(0).Shaft.X - 53.184) < 0.01 && Math.Abs(Sixpack.Of(0).Shaft.Z - 31.336) < 0.01, $"{Sixpack.Of(0).Shaft}");
        for (var index = 0; index < 6; index++)
        {
            var leg = Sixpack.Of(index);
            var (bracket, part) = Chain(leg, 0, 0);
            Near((leg.Shaft.X, Sixpack.HornY, leg.Shaft.Z), Placements.Apply(bracket, 34, 15.25, 0));
            Near((0, 1, 0), Placements.Direction(bracket, 1, 0, 0));
            Near((leg.Out.X, 0, leg.Out.Z), Placements.Direction(bracket, 0, 0, 1));
            var knee = (leg.Shaft.X, Sixpack.HornY - 34, leg.Shaft.Z);
            Near(knee, Placements.Apply(bracket, 0, 15.25, 0));
            Near(Placements.Apply(bracket, 0, 31, 0), Placements.Apply(part, 0, 13.5, 0));
            Near(Placements.Direction(bracket, 0, 1, 0), Placements.Direction(part, 0, 1, 0));
            var blade = Placements.Direction(part, -1, 0, 0);
            Near((leg.Out.X * 0.5, -Math.Sqrt(3) / 2, leg.Out.Z * 0.5), blade);
        }
    }

    // ADR-0216 item 3: a lift raises the foot of each leg, and a positive step of the firmware moves the foot of each leg to the
    // front (+x) with no change of its height. The foot of a front leg is about 30 mm from its shaft on a diagonal, so a step of
    // 40 degrees moves it about 15 mm along x.
    [Fact]
    public void A_Lift_Raises_The_Foot_And_A_Step_Moves_It_To_The_Front()
    {
        for (var index = 0; index < 6; index++)
        {
            var leg = Sixpack.Of(index);
            var (x, y, z) = Sixpack.Foot;
            var rest = Placements.Apply(Chain(leg, 0, 0).Leg, x, y, z);
            var lifted = Placements.Apply(Chain(leg, 0, Sixpack.Lift).Leg, x, y, z);
            var stepped = Placements.Apply(Chain(leg, Sixpack.HipAngle(index, Sixpack.StepLength), 0).Leg, x, y, z);
            Assert.True(lifted.Y > rest.Y + 20, $"leg {index}: {rest} -> {lifted}");
            Assert.True(Math.Abs(stepped.Y - rest.Y) < 1e-9, $"leg {index}: {rest} -> {stepped}");
            Assert.True(stepped.X > rest.X + 10, $"leg {index}: {rest} -> {stepped}");
        }
    }

    // ADR-0216 item 2: the fixed joint of each servo box puts the box in its pocket: the hip box has its bottom on the hip notch at
    // y -5.8 and its middle on the middle of the tab holes; the knee box fills the pocket of LegOuterPart from y -16.
    [Fact]
    public void Each_Servo_Box_Is_In_Its_Pocket()
    {
        var face = JointTree.FaceFrame(new DatumPoint(0, -Sixpack.ServoHeight / 2, 0), new DatumAxis(0, -1, 0));
        var leg = Sixpack.Of(5);
        var hip = JointTree.Child(BodyPlacement.Identity, Fixed(Sixpack.HipServoOnBody(leg), face));
        Near((leg.Middle.X, -5.8 + (Sixpack.ServoHeight / 2), leg.Middle.Z), Placements.Apply(hip, 0, 0, 0));
        Near((leg.Along.X, 0, leg.Along.Z), Placements.Direction(hip, 1, 0, 0));
        Near((0, 1, 0), Placements.Direction(hip, 0, 1, 0));

        var knee = JointTree.Child(BodyPlacement.Identity, Fixed(Sixpack.KneeServoOnLeg, face));
        Near((-5.15, -16 + (Sixpack.ServoHeight / 2), 0.25), Placements.Apply(knee, 0, 0, 0));
        Near((1, 0, 0), Placements.Direction(knee, 1, 0, 0));
        Near((0, 0, 1), Placements.Direction(knee, 0, 0, 1));
    }

    // ADR-0216 item 3: the walk has five poses; in each step one tripod moves, a tripod has the two end legs of one side and the
    // middle leg of the other side, and legs 2 and 3 are the middle legs.
    [Fact]
    public void The_Walk_Is_The_Tripod_Walk_Of_The_Firmware()
    {
        var walk = Sixpack.Walk();
        Assert.Equal(5, walk.Count);
        Assert.All(walk[0].Step.Concat(walk[0].Lift), value => Assert.Equal(0, value));
        Assert.Equal([40, 0, 0, 40, 40, 0], walk[1].Step);
        Assert.Equal([-40, 0, 0, -40, -40, 0], walk[1].Lift);
        Assert.Equal([0, -40, -40, 0, 0, -40], walk[2].Step);
        Assert.Equal([0, 0, 0, 0, 0, 0], walk[2].Lift);
        Assert.Equal([0, 40, 40, 0, 0, 40], walk[3].Step);
        Assert.Equal([0, -40, -40, 0, 0, -40], walk[3].Lift);
        Assert.Equal([-40, 0, 0, -40, -40, 0], walk[4].Step);
        Assert.Equal(["middle +z", "middle -z"], new[] { 2, 3 }.Select(leg => Sixpack.Hips[leg].Name));
        Assert.Equal([true, false, true, false, true, false], Enumerable.Range(0, 6).Select(leg => Sixpack.Of(leg).Shaft.Z > 0));
        foreach (var tripod in new[] { Sixpack.FirstTripod, Sixpack.SecondTripod })
        {
            var sides = tripod.Select(leg => Sixpack.Of(leg).Shaft.Z > 0).ToList();
            var middle = tripod.Single(leg => Sixpack.Hips[leg].Name.StartsWith("middle", StringComparison.Ordinal));
            Assert.Equal(2, sides.Count(side => side != (Sixpack.Of(middle).Shaft.Z > 0)));
        }
    }
}

// The scenario with the files of the owner (ADR-0207 item 2): it skips when the setting ENGINE_ROBOT_FILES names no folder with
// the folder SIXpack. The build uses commands only; the check, the proposal and the export use the routes of the surface; the
// test accepts each proposal as the person does in the window. When the setting ENGINE_ROBOT_EXPORT names a folder, the test
// writes the URDF file and its meshes there, for a run of MuJoCo by the owner (ADR-0216 item 6).
public sealed class SixpackScenarioTests(ITestOutputHelper output)
{
    public const string ExportSetting = "ENGINE_ROBOT_EXPORT";

    // ADR-0244 item 4 (phase P28, TASK-0557): the builder is SixpackCase.Build; the tests of the fork call it here.
    internal static Task<SixpackCase.Robot> Build(DocumentSession session, AssetBytes assets, string folder) => SixpackCase.Build(session, assets, folder);

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    // The joint that holds a body, from the Document.
    private static async Task<JointRecord> Holder(DocumentSession session, Guid child)
        => await session.Read((document, _) => document.Joints.Single(joint => joint.ChildBodyId == child));

    private static (double Cos, double Sin) Unit(double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return (Math.Cos(radians), Math.Sin(radians));
    }

    private static string Value(Guid joint, double degrees)
    {
        var (cos, sin) = Unit(degrees);
        return $"{joint}:{Number(cos)}:{Number(sin)}";
    }

    // ADR-0216 item 3: the text of the poses of the walk for CheckPoses. The hip of leg k takes the angle of the step channel of
    // the firmware with the sign of its side, and the knee the angle of the lift channel.
    private static async Task<string> Poses(DocumentSession session, SixpackCase.Robot robot)
        => await Poses(session, robot, Sixpack.Walk().Select(pose => (pose.Step, pose.Lift)));

    private static async Task<string> Poses(DocumentSession session, SixpackCase.Robot robot, IEnumerable<(double[] Step, double[] Lift)> poses)
    {
        var (hips, knees) = (new Guid[6], new Guid[6]);
        for (var leg = 0; leg < 6; leg++)
            (hips[leg], knees[leg]) = ((await Holder(session, robot.Brackets[leg])).Id, (await Holder(session, robot.Legs[leg])).Id);
        return string.Join("|", poses.Select(pose => string.Join(",", Enumerable.Range(0, 6).SelectMany(leg =>
            new[] { Value(hips[leg], Sixpack.HipAngle(leg, pose.Step[leg])), Value(knees[leg], pose.Lift[leg]) }))));
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response, string what)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{what} gave {response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    private static async Task<JsonElement> Post(HttpClient http, string route, string json, string what)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(route, content);
        return await Json(response, what);
    }

    // ADR-0216 item 5: one command of the proposal: the joint again with the same connectors and value, and the limits of the
    // walk. The envelope is the one of POST /commands.
    private static string Envelope(string name, string parameters)
        => $"{{\"name\":\"{name}\",\"schemaVersion\":1,\"commandId\":\"{Guid.NewGuid()}\",\"parameters\":{{{parameters}}}}}";

    private static string WithLimits(JointRecord joint, double lower, double upper)
    {
        static string Side(string prefix, DatumFrame frame)
        {
            var (o, n, u) = (frame.Origin, frame.Normal, frame.U);
            return $"\"{prefix}Mesh\":\"frame\",\"{prefix}X1\":{Number(o.X)},\"{prefix}Y1\":{Number(o.Y)},\"{prefix}Z1\":{Number(o.Z)},"
                + $"\"{prefix}X2\":{Number(n.X)},\"{prefix}Y2\":{Number(n.Y)},\"{prefix}Z2\":{Number(n.Z)},"
                + $"\"{prefix}X3\":{Number(o.X + u.X)},\"{prefix}Y3\":{Number(o.Y + u.Y)},\"{prefix}Z3\":{Number(o.Z + u.Z)}";
        }

        var (low, high) = (Unit(lower), Unit(upper));
        return Envelope("AddJoint", $"\"kind\":\"pivot\",\"parentBodyId\":\"{joint.ParentBodyId}\",{Side("parent", joint.Parent.Frame)},"
            + $"\"childBodyId\":\"{joint.ChildBodyId}\",{Side("child", joint.Child.Frame)},"
            + $"\"cos\":{Number(joint.Value.Cos)},\"sin\":{Number(joint.Value.Sin)},"
            + $"\"lowerCos\":{Number(low.Cos)},\"lowerSin\":{Number(low.Sin)},\"upperCos\":{Number(high.Cos)},\"upperSin\":{Number(high.Sin)}");
    }

    // ADR-0216 item 5: the agent proposes the limits of the walk for six joints, the person reads the preview and accepts it, as
    // the window does with the version of the preview that it showed.
    private async Task Propose(HttpClient http, EngineHost host, string summary, IReadOnlyList<JointRecord> joints, double lower, double upper)
    {
        var commands = joints.SelectMany(joint => new[] { Envelope("RemoveJoint", $"\"jointId\":\"{joint.Id}\""), WithLimits(joint, lower, upper) });
        var posted = await Post(http, "/proposals", $"{{\"summary\":\"{summary}\",\"commands\":[{string.Join(",", commands)}]}}", $"The post of '{summary}'");
        var id = posted.GetProperty("id").GetGuid();
        using var response = await http.GetAsync($"/proposals/{id}/preview");
        var preview = await Json(response, $"The preview of '{summary}'");
        var faults = preview.GetProperty("checks").EnumerateArray().Count(pair => pair.GetProperty("after") is { ValueKind: JsonValueKind.Object } after
            && after.GetProperty("check") is { ValueKind: JsonValueKind.Object } check && check.GetProperty("fault").GetBoolean());
        output.WriteLine($"{summary}: preview {preview.GetProperty("checks").GetArrayLength()} changed pairs, {faults} faults");
        Assert.Equal(0, faults);
        var accepted = await host.Proposals.Accept(id, preview.GetProperty("documentVersion").GetInt64());
        Assert.True(accepted?.State == ProposalStates.Accepted, $"The accept of '{summary}' gave {accepted?.State}.");
    }

    [RobotFilesFact]
    public async Task The_Sixpack_From_Start_To_End()
    {
        var folder = Path.Combine(Environment.GetEnvironmentVariable(RobotFilesFactAttribute.Setting)!, "SIXpack");
        Assert.True(Directory.Exists(folder), $"No folder {folder}.");
        var assets = new AssetBytes();
        using var host = new EngineHost(new ManifoldGeometryBackend(), assets: assets, forks: () => new ManifoldGeometryBackend());
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(new DocumentFolder(Path.Combine(Path.GetTempPath(), "3de-sixpack-" + Guid.NewGuid().ToString("N"))));
        builder.AddEngineSurface(host);
        await using var app = builder.Build();
        app.MapEngineSurface();
        await app.StartAsync();
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()), Timeout = TimeSpan.FromMinutes(20) };

        // Items 1 and 2: the build, with commands only.
        var clock = Stopwatch.StartNew();
        var robot = await SixpackCase.Build(host.Session, assets, folder);
        output.WriteLine($"build: {clock.ElapsedMilliseconds} ms, {await host.Session.Read((document, _) => document.Version)} entries in the log");
        var names = SixpackCase.Named(robot).ToDictionary(pair => pair.Value, pair => pair.Key);
        string Pair(JsonElement pair) => $"{names[pair.GetProperty("bodyIdA").GetGuid()]} x {names[pair.GetProperty("bodyIdB").GetGuid()]}";

        // Items 3 and 4: the walk with CheckPoses. The lid sits in the body, and each cap wraps its front hip servo, whose box is an
        // estimate: these contacts are intended.
        var poses = await Poses(host.Session, robot);
        var intended = $"{robot.Body}:{robot.Others[0]},{robot.Others[1]}:{robot.HipServos[0]},{robot.Others[2]}:{robot.HipServos[1]}";
        clock.Restart();
        var answer = await Post(http, "/queries",
            $"{{\"name\":\"CheckPoses\",\"schemaVersion\":1,\"parameters\":{{\"poses\":\"{poses}\",\"intendedPairs\":\"{intended}\",\"margin\":5}}}}", "CheckPoses");
        output.WriteLine($"CheckPoses of {Sixpack.Walk().Count} poses, margin 5 mm: {clock.ElapsedMilliseconds} ms");
        var walk = answer.GetProperty("result").GetProperty("poses").EnumerateArray().ToList();
        Assert.Equal(Sixpack.Walk().Count, walk.Count);
        foreach (var pose in walk)
        {
            var closest = pose.GetProperty("closest");
            output.WriteLine($"   {Sixpack.Walk()[pose.GetProperty("index").GetInt32()].Name}: {pose.GetProperty("state").GetString()}, work {pose.GetProperty("work").GetInt64()}, "
                + $"clear {pose.GetProperty("clear").GetInt32()}, intended {pose.GetProperty("intended").GetInt32()}, checked {pose.GetProperty("checked").GetInt32()}, "
                + $"faults [{string.Join(", ", pose.GetProperty("faults").EnumerateArray().Select(Pair))}], "
                + $"closest {Pair(closest)} {closest.GetProperty("gap").GetDouble():0.00} mm");
            foreach (var near in pose.GetProperty("near").EnumerateArray())
                output.WriteLine($"      near {Pair(near)} {near.GetProperty("gap").GetDouble():0.00} mm");
        }

        Assert.All(walk, pose => Assert.Equal("checked", pose.GetProperty("state").GetString()));
        Assert.All(walk, pose => Assert.Equal(0, pose.GetProperty("faults").GetArrayLength()));

        // Item 4: a pose is not the path. The closest pair of the walk is the bracket of leg 0 and the leg of leg 2 at step 3, where
        // leg 2 swings to the front. The swing of leg 2, lifted, from -40 to 40 degrees in steps of 5 degrees, with the other joints
        // as at step 3, checks that pair along the path, with bodyIds for the two bodies only.
        var closestOfWalk = walk.Select(pose => pose.GetProperty("closest")).MinBy(pair => pair.GetProperty("gap").GetDouble());
        Assert.Equal("U0 x Leg2", Pair(closestOfWalk));
        var swing = Enumerable.Range(0, 17).Select(k => -Sixpack.StepLength + (5.0 * k)).ToList();
        var step3 = Sixpack.Walk()[3];
        var swingPoses = await Poses(host.Session, robot, swing.Select(angle => ((double[])[.. step3.Step.Select((value, leg) => leg == 2 ? angle : value)], step3.Lift)));
        clock.Restart();
        var path = await Post(http, "/queries",
            $"{{\"name\":\"CheckPoses\",\"schemaVersion\":1,\"parameters\":{{\"poses\":\"{swingPoses}\",\"bodyIds\":\"{robot.Brackets[0]},{robot.Legs[2]}\",\"margin\":5}}}}", "CheckPoses of the swing");
        var gaps = path.GetProperty("result").GetProperty("poses").EnumerateArray()
            .Select(pose => pose.GetProperty("faults").GetArrayLength() > 0 ? 0 : pose.GetProperty("closest") is { ValueKind: JsonValueKind.Object } pair ? pair.GetProperty("gap").GetDouble() : double.PositiveInfinity).ToList();
        output.WriteLine($"swing of leg 2 ({clock.ElapsedMilliseconds} ms): {string.Join(", ", swing.Zip(gaps, (angle, gap) => $"{angle:0} deg {(double.IsPositiveInfinity(gap) ? "clear" : $"{gap:0.00} mm")}"))}");
        Assert.All(path.GetProperty("result").GetProperty("poses").EnumerateArray(), pose => Assert.Equal(0, pose.GetProperty("faults").GetArrayLength()));

        // Item 5: the change. The walk is free at each pose, so the agent records the travel that the check covered as the limits
        // of the twelve joints: each hip from -40 to 40 degrees, each knee from -40 to 0 degrees. A proposal holds at most 16
        // commands, so the hips and the knees are two proposals.
        var hipJoints = new List<JointRecord>();
        var kneeJoints = new List<JointRecord>();
        for (var leg = 0; leg < 6; leg++)
        {
            hipJoints.Add(await Holder(host.Session, robot.Brackets[leg]));
            kneeJoints.Add(await Holder(host.Session, robot.Legs[leg]));
        }

        await Propose(http, host, "The limits of the walk for the six hips", hipJoints, -Sixpack.StepLength, Sixpack.StepLength);
        await Propose(http, host, "The limits of the walk for the six knees", kneeJoints, Sixpack.Lift, 0);
        for (var leg = 0; leg < 6; leg++)
        {
            Assert.NotNull((await Holder(host.Session, robot.Brackets[leg])).Limits);
            Assert.NotNull((await Holder(host.Session, robot.Legs[leg])).Limits);
        }

        // The poses of the walk are inside the new limits: CheckPoses reads each value against the limits of its joint before it
        // checks a pair, so a query of two bodies of the body only reads the values.
        var inside = await Post(http, "/queries",
            $"{{\"name\":\"CheckPoses\",\"schemaVersion\":1,\"parameters\":{{\"poses\":\"{await Poses(host.Session, robot)}\",\"bodyIds\":\"{robot.Body},{robot.Others[0]}\",\"intendedPairs\":\"{robot.Body}:{robot.Others[0]}\"}}}}", "CheckPoses in the limits");
        Assert.Equal(Sixpack.Walk().Count, inside.GetProperty("result").GetProperty("poses").GetArrayLength());

        // Item 6: the URDF file, with the twelve joints as revolute joints with their limits, and the mesh of each link.
        using var urdf = await http.GetAsync("/export/urdf");
        var text = await urdf.Content.ReadAsStringAsync();
        Assert.True(urdf.IsSuccessStatusCode, $"GET /export/urdf gave {urdf.StatusCode}: {text}");
        Assert.Equal(12, text.Split("type=\"revolute\"").Length - 1);
        Assert.Equal(0, text.Split("type=\"continuous\"").Length - 1);
        Assert.Equal(12, text.Split("<limit lower=\"-0.6981").Length - 1);
        var meshes = text.Split("filename=\"").Skip(1).Select(part => part[..part.IndexOf('"', StringComparison.Ordinal)]).Distinct().ToList();
        output.WriteLine($"URDF: {text.Length} characters, {meshes.Count} meshes");
        var target = Environment.GetEnvironmentVariable(ExportSetting);
        if (!string.IsNullOrEmpty(target))
        {
            Directory.CreateDirectory(Path.Combine(target, UrdfExport.MeshFolder));
            await File.WriteAllTextAsync(Path.Combine(target, UrdfExport.FileName), text);
        }

        foreach (var mesh in meshes)
        {
            var id = Guid.Parse(Path.GetFileNameWithoutExtension(mesh));
            using var stl = await http.GetAsync($"/export/stl?bodyId={id}");
            var bytes = await stl.Content.ReadAsByteArrayAsync();
            Assert.True(stl.IsSuccessStatusCode, $"GET /export/stl?bodyId={id} gave {stl.StatusCode}.");
            if (!string.IsNullOrEmpty(target))
                await File.WriteAllBytesAsync(Path.Combine(target, UrdfExport.MeshFolder, Path.GetFileName(mesh)), bytes);
        }

        output.WriteLine($"total: {clock.ElapsedMilliseconds} ms{(string.IsNullOrEmpty(target) ? "" : $", written to {target}")}");
    }
}
