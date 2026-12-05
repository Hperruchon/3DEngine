using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Engine.Api.Http;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Export;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Engine.Tests.Export;

// ADR-0211 (phase P22a, TASK-0518): the URDF export of the joints of a part. ADR-0211 names this file in enforced-by. The scene
// is a chain on a turned and moved root: a pivot with limits, a slider with limits, a pivot with no limits and a fixed joint to a
// body with the role context, plus a body that no joint holds. The forward kinematics of the file, read as a simulator reads
// it, must give the place of the engine within 1e-6 m at ten sets of joint values.
public sealed class UrdfExportTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("3de-urdf-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static DocumentSession NewSession(IGeometryBackend? backend = null)
        => new(EngineHosting.CreateDefault(backend ?? new InProcessMeshBackend()));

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

    private sealed record Scene(Guid Root, Guid Arm, Guid Carriage, Guid Wheel, Guid Cap, Guid Servo, Guid Free, Guid Pivot, Guid Slider, Guid Spin);

    // The values of the joints when the file is made. They are not zero, so the value 0 of the file is not the value 0 of the
    // engine (item 4).
    private static readonly double PivotAt = Math.Atan2(0.8, 0.6);
    private const double SliderAt = 3;
    private static readonly double SpinAt = Math.Atan2(0.96, -0.28);

    private static async Task<Scene> Build(DocumentSession session)
    {
        var root = await Box(session, 40, 30, 10);
        await Applied(session, new PlaceBodyCommand { BodyId = root, Qw = 1, Qx = 0.3, Qy = -0.2, Qz = 0.5, Dx = 5, Dy = -3, Dz = 2 });
        var arm = await Box(session, 20, 10, 6);
        var carriage = await Box(session, 8, 8, 8);
        var wheel = await Box(session, 6, 6, 6);
        var cap = await Box(session, 4, 4, 4);
        var servo = await Box(session, 3, 3, 3);
        var free = await Box(session, 5, 5, 5);
        await Applied(session, new SetBodyRoleCommand { BodyId = servo, Role = BodyRecord.Context });
        var pivot = Output(await Applied(session, Joint(JointRecord.Pivot, root, "+x", arm, "-z") with { Cos = 0.6, Sin = 0.8, LowerCos = 0, LowerSin = -1, UpperCos = 0, UpperSin = 1 }), "jointId");
        var slider = Output(await Applied(session, Joint(JointRecord.Slider, arm, "+z", carriage, "-z") with { Distance = SliderAt, LowerDistance = 0, UpperDistance = 10 }), "jointId");
        var spin = Output(await Applied(session, Joint(JointRecord.Pivot, carriage, "+x", wheel, "-x") with { Cos = -0.28, Sin = 0.96 }), "jointId");
        await Applied(session, Joint(JointRecord.Fixed, wheel, "+z", cap, "-z"));
        await Applied(session, Joint(JointRecord.Fixed, cap, "+y", servo, "-y"));
        return new Scene(root, arm, carriage, wheel, cap, servo, free, pivot, slider, spin);
    }

    private static async Task<UrdfExport.UrdfFile> Export(DocumentSession session)
    {
        var (file, error) = await session.Read((document, _) => UrdfExport.Write(document));
        Assert.True(error is null, error?.Message);
        return file!;
    }

    // Items 3 to 5: one link for each held body and its root, the base link, the type, the axis and the limits of each joint, and a
    // mesh for each link to print only.
    [Fact]
    public async Task The_File_Has_A_Link_For_Each_Held_Body_And_A_Joint_For_Each_Tight_Joint()
    {
        var session = NewSession();
        var scene = await Build(session);
        var file = await Export(session);
        var robot = XDocument.Parse(Encoding.UTF8.GetString(file.Content)).Root!;

        Assert.Equal("robot", robot.Name.LocalName);
        Assert.Equal(
            [UrdfExport.Base, .. new[] { scene.Root, scene.Arm, scene.Carriage, scene.Wheel, scene.Cap, scene.Servo }.Select(id => id.ToString("D"))],
            robot.Elements("link").Select(link => (string)link.Attribute("name")!));
        Assert.Equal([scene.Root, scene.Arm, scene.Carriage, scene.Wheel, scene.Cap], file.Meshes);
        Assert.Empty(robot.Elements("link").Single(link => (string)link.Attribute("name")! == scene.Servo.ToString("D")).Elements());

        var joints = robot.Elements("joint").ToDictionary(joint => (string)joint.Attribute("name")!);
        Assert.Equal("fixed", (string)joints[$"{UrdfExport.Base}-{scene.Root:D}"].Attribute("type")!);
        Assert.Equal("revolute", (string)joints[scene.Pivot.ToString("D")].Attribute("type")!);
        Assert.Equal("prismatic", (string)joints[scene.Slider.ToString("D")].Attribute("type")!);
        Assert.Equal("continuous", (string)joints[scene.Spin.ToString("D")].Attribute("type")!);
        Assert.Equal(6, joints.Count);
        Assert.Equal("0 0 1", (string)joints[scene.Spin.ToString("D")].Element("axis")!.Attribute("xyz")!);

        // Item 4: the limits go from the value of the joint in the Document, so the value 0 of the file is in them.
        var pivot = joints[scene.Pivot.ToString("D")].Element("limit")!;
        Assert.Equal((-Math.PI / 2) - PivotAt, (double)pivot.Attribute("lower")!, 14);
        Assert.Equal((Math.PI / 2) - PivotAt, (double)pivot.Attribute("upper")!, 14);
        var slider = joints[scene.Slider.ToString("D")].Element("limit")!;
        Assert.Equal(["-0.003", "0.007", "0", "0"], new[] { "lower", "upper", "effort", "velocity" }.Select(name => (string)slider.Attribute(name)!));

        var mesh = robot.Elements("link").ElementAt(1).Element("collision")!.Element("geometry")!.Element("mesh")!;
        Assert.Equal($"meshes/{scene.Root:D}.stl", (string)mesh.Attribute("filename")!);
        Assert.Equal("0.001 0.001 0.001", (string)mesh.Attribute("scale")!);
        Assert.Equal("meshes/", (string)robot.Element("mujoco")!.Element("compiler")!.Attribute("meshdir")!);
    }

    // The acceptance of P22a: at ten sets of joint values, the place of each point of each mesh in the file, after the forward
    // kinematics of the file, is the place that the engine gives the same point after SetJointValue, within 1e-6 m. The file is
    // made at values that are not zero, so a value of the file is the value of the engine less the value at the export.
    [Fact]
    public async Task The_Kinematics_Of_The_File_Give_The_Places_Of_The_Engine_At_Ten_Joint_Values()
    {
        var session = NewSession();
        var scene = await Build(session);
        var file = await Export(session);
        var robot = XDocument.Parse(Encoding.UTF8.GetString(file.Content)).Root!;
        var before = await Placements(session);
        double[][] local = [[0, 0, 0], [10, 0, 0], [0, 10, 0], [0, 0, 10], [-7, 3, 5]];

        var worst = 0.0;
        for (var step = 0; step < 10; step++)
        {
            var turn = -1.4 + (step * 2.8 / 9);
            var distance = step * 10.0 / 9;
            var spin = (step * 0.7) - 3;
            await Applied(session, new SetJointValueCommand { JointId = scene.Pivot, Cos = Math.Cos(turn), Sin = Math.Sin(turn) });
            await Applied(session, new SetJointValueCommand { JointId = scene.Slider, Distance = distance });
            await Applied(session, new SetJointValueCommand { JointId = scene.Spin, Cos = Math.Cos(spin), Sin = Math.Sin(spin) });
            var values = new Dictionary<string, double>
            {
                [scene.Pivot.ToString("D")] = turn - PivotAt,
                [scene.Slider.ToString("D")] = (distance - SliderAt) / 1000,
                [scene.Spin.ToString("D")] = spin - SpinAt,
            };
            var after = await Placements(session);
            foreach (var body in file.Meshes)
            {
                var link = World(robot, body.ToString("D"), values);
                var visual = Origin(robot.Elements("link").Single(item => (string)item.Attribute("name")! == body.ToString("D")).Element("visual")!.Element("origin"));
                foreach (var p in local)
                {
                    var now = Engine.Core.Placements.Apply(before[body], p[0], p[1], p[2]);
                    var simulated = link.Apply(visual.Apply([now.X / 1000, now.Y / 1000, now.Z / 1000]));
                    var engine = Engine.Core.Placements.Apply(after[body], p[0], p[1], p[2]);
                    worst = Math.Max(worst, Math.Max(Math.Abs(simulated[0] - (engine.X / 1000)), Math.Max(Math.Abs(simulated[1] - (engine.Y / 1000)), Math.Abs(simulated[2] - (engine.Z / 1000)))));
                }
            }
        }

        Assert.True(worst < 1e-6, $"The largest distance is {worst} m.");
    }

    // ADR-0207 item 9: the same scene gives the same bytes on each platform of the pipeline. The identifiers change in each run,
    // so the hash takes them in the order of their first place in the file.
    [Fact]
    public async Task The_File_Has_The_Same_Bytes_On_Each_Platform()
    {
        var session = NewSession();
        await Build(session);
        var text = Encoding.UTF8.GetString((await Export(session)).Content);
        var names = new Dictionary<string, string>();
        var stable = Regex.Replace(text, "[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}", match =>
            names.TryGetValue(match.Value, out var name) ? name : names[match.Value] = $"id{names.Count}");
        Assert.DoesNotContain("\r", stable);
        Assert.DoesNotContain("E", Regex.Replace(stable, "<!--.*?-->", ""));
        Assert.Equal("AF3E1BA11BFB802D3CD3E84F5CA3FAACC63B82AB2B6E60555BB619A5BF56C4D5", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(stable))));
    }

    // Items 3 and 4: a Document with no tight joint, and a slider with no limits, give E-EXPORT-URDF-INVALID; a loose joint holds
    // nothing, so its child is not a link.
    [Fact]
    public async Task No_Joint_And_A_Slider_With_No_Limits_Are_Refused_And_A_Loose_Joint_Is_Not_Written()
    {
        var session = NewSession();
        var parent = await Box(session, 10, 10, 10);
        var child = await Box(session, 4, 4, 4);
        var other = await Box(session, 4, 4, 4);
        Assert.Equal(DiagnosticCodes.ExportUrdfInvalid, (await session.Read((document, _) => UrdfExport.Write(document))).Error?.Code);

        var loose = Output(await Applied(session, Joint(JointRecord.Fixed, parent, "+z", other, "-z")), "jointId");
        await Applied(session, new SetJointStateCommand { JointId = loose, State = JointRecord.Loose });
        Assert.Equal(DiagnosticCodes.ExportUrdfInvalid, (await session.Read((document, _) => UrdfExport.Write(document))).Error?.Code);

        await Applied(session, Joint(JointRecord.Slider, parent, "+x", child, "-z") with { Distance = 1 });
        var (file, error) = await session.Read((document, _) => UrdfExport.Write(document));
        Assert.Null(file);
        Assert.Equal(DiagnosticCodes.ExportUrdfInvalid, error?.Code);
        Assert.Contains("no limits", error!.Message, StringComparison.Ordinal);
    }

    // Item 4: the limits of a pivot are the counterclockwise turns from the lower value to the value and from the value to the
    // upper value, as the engine reads them. A range past π keeps its order. Two limits on one direction with other lengths are
    // nearly a whole turn in the exact order of the engine, and the turn in doubles is zero, so the turn back must be exact.
    [Fact]
    public async Task The_Limits_Of_A_Pivot_Go_Counterclockwise_Through_The_Value()
    {
        var session = NewSession();
        var parent = await Box(session, 10, 10, 10);
        var child = await Box(session, 4, 4, 4);
        var other = await Box(session, 4, 4, 4);
        var wrapped = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "+z", child, "-z") with { Cos = -1, Sin = 0, LowerCos = 0, LowerSin = 1, UpperCos = 0, UpperSin = -1 }), "jointId");
        var (lc, ls) = (-0.3095515172307253, 0.9508826731937836);
        var whole = Output(await Applied(session, Joint(JointRecord.Pivot, parent, "+x", other, "-z") with { Cos = lc, Sin = ls, LowerCos = lc, LowerSin = ls, UpperCos = -0.928654551692176, UpperSin = 2.852648019581351 }), "jointId");
        var robot = XDocument.Parse(Encoding.UTF8.GetString((await Export(session)).Content)).Root!;
        XElement Limit(Guid joint) => robot.Elements("joint").Single(item => (string)item.Attribute("name")! == joint.ToString("D")).Element("limit")!;

        Assert.Equal(-Math.PI / 2, (double)Limit(wrapped).Attribute("lower")!, 15);
        Assert.Equal(Math.PI / 2, (double)Limit(wrapped).Attribute("upper")!, 15);
        Assert.Equal("0", (string)Limit(whole).Attribute("lower")!);
        Assert.True((double)Limit(whole).Attribute("upper")! > 6.28, (string)Limit(whole).Attribute("upper")!);
    }

    // Item 2: the number is the shortest decimal text of the double, with the point moved, and with no exponent.
    [Theory]
    [InlineData(12.5, 3, "0.0125")]
    [InlineData(-0.0, 3, "0")]
    [InlineData(123456789, 3, "123456.789")]
    [InlineData(1e-5, 3, "0.00000001")]
    [InlineData(-2.5e21, 3, "-2500000000000000000")]
    [InlineData(1000, 3, "1")]
    [InlineData(0.1, 0, "0.1")]
    [InlineData(-1.5707963267948966, 0, "-1.5707963267948966")]
    public void A_Number_Is_A_Plain_Decimal_Text(double value, int shift, string text)
        => Assert.Equal(text, UrdfExport.Number(value, shift));

    // Item 4: the roll, the pitch and the yaw give the turn back, also near a quarter turn about y, where the yaw goes into the roll.
    [Fact]
    public void The_Angles_Give_The_Turn_Back()
    {
        var random = new Random(518);
        var worst = 0.0;
        for (var i = 0; i < 2000; i++)
        {
            var (w, x, y, z) = i switch
            {
                0 => (1.0, 0.0, 1.0, 0.0),
                1 => (1.0, 0.0, -1.0, 0.0),
                2 => (1.0, 1.0, 1.0, 1.0),
                3 => (Math.Sqrt(0.5), 1e-9, Math.Sqrt(0.5), 3e-9),
                _ => (random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5),
            };
            var r = Rotation.FromQuaternion(w, x, y, z)!.Value;
            var (roll, pitch, yaw) = UrdfExport.Angles(r);
            var back = Pose.FromRpy(roll, pitch, yaw);
            double[] expected = [r.Xx, r.Yx, r.Zx, r.Xy, r.Yy, r.Zy, r.Xz, r.Yz, r.Zz];
            worst = Math.Max(worst, expected.Zip(back.R, (a, b) => Math.Abs(a - b)).Max());
            Assert.InRange(roll, -Math.PI, Math.PI);
            Assert.InRange(yaw, -Math.PI, Math.PI);
            Assert.InRange(pitch, -Math.PI / 2, Math.PI / 2);
        }

        Assert.True(worst < 1e-7, $"The largest error is {worst}.");
    }

    // Item 6: GET /export/urdf gives the file, and 422 with the code for a Document with no joint.
    [Fact]
    public async Task The_Route_Gives_The_File()
    {
        var host = new EngineHost(new InProcessMeshBackend());
        await using var app = await StartSurface(host);
        using var http = new HttpClient();
        var route = app.Urls.First() + "/export/urdf";

        using (var none = await http.GetAsync(route))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, none.StatusCode);
            Assert.Equal(DiagnosticCodes.ExportUrdfInvalid, JsonDocument.Parse(await none.Content.ReadAsStringAsync()).RootElement.GetProperty("error").GetProperty("code").GetString());
        }

        await Build(host.Session);
        using var one = await http.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, one.StatusCode);
        Assert.Equal("application/xml", one.Content.Headers.ContentType?.MediaType);
        Assert.Equal((await Export(host.Session)).Content, await one.Content.ReadAsByteArrayAsync());
    }

    // Item 6 (the answer 1 of the owner): engine export urdf writes robot.urdf and the mesh of each link to print in meshes.
    [NativeManifoldFact]
    public async Task The_Command_Line_Writes_The_File_And_The_Meshes()
    {
        var document = Path.Combine(_folder, "arm" + DocumentFile.Extension);
        Scene scene;
        byte[] expected;
        using (var backend = new ManifoldGeometryBackend())
        {
            var session = NewSession(backend);
            DocumentFile.Create(session, document);
            scene = await Build(session);
            expected = (await Export(session)).Content;
            session.Close();
        }

        var folder = Path.Combine(_folder, "robot");
        var stdout = new StringWriter();
        var exit = global::Engine.Cli.Cli.Run(["export", "urdf", document, folder], stdout, new StringWriter());

        Assert.Equal(0, exit);
        var output = JsonDocument.Parse(stdout.ToString()).RootElement;
        Assert.Equal("robot.urdf", output.GetProperty("urdf").GetString());
        Assert.Empty(output.GetProperty("refused").EnumerateArray());
        Assert.Equal(expected, File.ReadAllBytes(Path.Combine(folder, "robot.urdf")));
        Assert.Equal(
            new[] { scene.Root, scene.Arm, scene.Carriage, scene.Wheel, scene.Cap }.Select(id => $"{id:D}.stl").Order(StringComparer.Ordinal),
            Directory.GetFiles(Path.Combine(folder, "meshes")).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.Equal(84 + (50 * 12), File.ReadAllBytes(Path.Combine(folder, "meshes", $"{scene.Wheel:D}.stl")).Length);
    }

    // Item 6: a mesh that the check of the print export refuses gives its reason, the exit code 1, and no file, because a URDF file
    // that names a mesh that is not there does not load. A root beyond the range of a float gives that refusal.
    [NativeManifoldFact]
    public async Task The_Command_Line_Writes_No_File_When_A_Mesh_Is_Refused()
    {
        var document = Path.Combine(_folder, "far" + DocumentFile.Extension);
        Guid far;
        using (var backend = new ManifoldGeometryBackend())
        {
            var session = NewSession(backend);
            DocumentFile.Create(session, document);
            far = await Box(session, 10, 10, 10);
            var child = await Box(session, 4, 4, 4);
            await Applied(session, Joint(JointRecord.Fixed, far, "+z", child, "-z"));
            await Applied(session, new PlaceBodyCommand { BodyId = far, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 1e39, Dy = 0, Dz = 0 });
            session.Close();
        }

        var folder = Path.Combine(_folder, "far");
        var stdout = new StringWriter();
        var exit = global::Engine.Cli.Cli.Run(["export", "urdf", document, folder], stdout, new StringWriter());

        Assert.Equal(1, exit);
        var output = JsonDocument.Parse(stdout.ToString()).RootElement;
        Assert.Equal(JsonValueKind.Null, output.GetProperty("urdf").ValueKind);
        Assert.Empty(output.GetProperty("files").EnumerateArray());
        Assert.Contains(output.GetProperty("refused").EnumerateArray(), item => item.GetProperty("body").GetGuid() == far && item.GetProperty("code").GetString() == DiagnosticCodes.ExportRange);
        Assert.False(Directory.Exists(folder));
    }

    private static Task<Dictionary<Guid, BodyPlacement>> Placements(DocumentSession session)
        => session.Read((document, _) => document.Bodies.ToDictionary(body => body.Handle.Id, Engine.Core.Placements.Of));

    // The place of the link in the frame of the base, as a simulator computes it: the origin of each joint, then its motion.
    private static Pose World(XElement robot, string link, IReadOnlyDictionary<string, double> values)
    {
        if (link == UrdfExport.Base)
            return Pose.Identity;
        var joint = robot.Elements("joint").Single(item => (string)item.Element("child")!.Attribute("link")! == link);
        var parent = World(robot, (string)joint.Element("parent")!.Attribute("link")!, values);
        var at = parent.Then(Origin(joint.Element("origin")));
        var value = values.GetValueOrDefault((string)joint.Attribute("name")!);
        return (string)joint.Attribute("type")! switch
        {
            "revolute" or "continuous" => at.Then(Pose.FromRpy(0, 0, value)),
            "prismatic" => at.Then(new Pose([1, 0, 0, 0, 1, 0, 0, 0, 1], [0, 0, value])),
            _ => at,
        };
    }

    private static Pose Origin(XElement? origin)
    {
        static double[] Numbers(XElement element, string name)
            => [.. ((string)element.Attribute(name)!).Split(' ').Select(text => double.Parse(text, CultureInfo.InvariantCulture))];
        if (origin is null)
            return Pose.Identity;
        var (xyz, rpy) = (Numbers(origin, "xyz"), Numbers(origin, "rpy"));
        return Pose.FromRpy(rpy[0], rpy[1], rpy[2]) with { T = xyz };
    }

    // A turn as a matrix by rows, and an offset. The test computes the angles with the functions of Math, as a simulator does.
    private sealed record Pose(double[] R, double[] T)
    {
        public static readonly Pose Identity = new([1, 0, 0, 0, 1, 0, 0, 0, 1], [0, 0, 0]);

        // Rz(yaw) · Ry(pitch) · Rx(roll), the convention of URDF.
        public static Pose FromRpy(double roll, double pitch, double yaw)
        {
            var (cr, sr, cp, sp, cy, sy) = (Math.Cos(roll), Math.Sin(roll), Math.Cos(pitch), Math.Sin(pitch), Math.Cos(yaw), Math.Sin(yaw));
            return new Pose(
                [cy * cp, (cy * sp * sr) - (sy * cr), (cy * sp * cr) + (sy * sr),
                 sy * cp, (sy * sp * sr) + (cy * cr), (sy * sp * cr) - (cy * sr),
                 -sp, cp * sr, cp * cr],
                [0, 0, 0]);
        }

        public double[] Apply(double[] p)
            => [(R[0] * p[0]) + (R[1] * p[1]) + (R[2] * p[2]) + T[0], (R[3] * p[0]) + (R[4] * p[1]) + (R[5] * p[2]) + T[1], (R[6] * p[0]) + (R[7] * p[1]) + (R[8] * p[2]) + T[2]];

        public Pose Then(Pose inner)
        {
            var r = new double[9];
            for (var i = 0; i < 3; i++)
            {
                for (var j = 0; j < 3; j++)
                    r[(3 * i) + j] = (R[3 * i] * inner.R[j]) + (R[(3 * i) + 1] * inner.R[3 + j]) + (R[(3 * i) + 2] * inner.R[6 + j]);
            }

            return new Pose(r, Apply(inner.T));
        }
    }

    private static async Task<WebApplication> StartSurface(EngineHost host)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.AddEngineSurface(_ => host);
        var app = builder.Build();
        app.MapEngineSurface();
        await app.StartAsync();
        return app;
    }
}
