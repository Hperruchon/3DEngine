using System.Globalization;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Core.Wiring;
using Design.Geometry.Manifold;
using Design.Tests.Electric;
using Design.Tests.Geometry;

namespace Design.Tests.Wiring;

// ADR-0834 items 5 to 7 (row S5.14, TASK-1670): a wire of 1.7 mm between two plugs that look at each other, 100 mm apart. The scene is at y = 500, away from the small body that holds the points.
public sealed class WireClearanceTests
{
    private const string Pins = "a plus number=1, b minus number=2, c none number=3";
    private const string Plug = "j a b c plugX=0 plugY=0 plugZ=0 plugOut=+x plugUp=+z plugLength=10 plugWidth=9.8 plugHeight=5.7";
    private const string Straight = "0 0 0|100 0 0";

    internal sealed record Bench(WiringProject Project, AssetBytes Assets, Guid Wire, Guid Zero)
    {
        public Guid First { get; private init; }

        public static async Task<Bench> Of(string plug = Plug, string state = "published", string diameter = "outerDiameter 1.7 mm", string? cable = null)
        {
            var assets = new AssetBytes();
            WiringProject project = new(new(DesignHosting.CreateDefault(new ManifoldGeometryBackend(), assets: assets)));
            var shape = $"\"shape\":[{{\"form\":\"box\",\"x\":\"-5\",\"y\":\"0\",\"z\":\"0\",\"sizeX\":\"10\",\"sizeY\":\"20\",\"sizeZ\":\"10\",\"state\":\"{state}\",\"source\":\"test\"}}],";
            var sheet = await project.Sheet(WiringProject.Text("card", Pins, connectors: plug, state: state, more: shape).Replace("\"removable\":\"true\"", "\"removable\":true", StringComparison.Ordinal));
            List<Guid> cards = [];
            foreach (var x in new[] { 0, 100 })
            {
                var card = await project.Applied(new AddComponentCommand { ComponentName = $"Card {x}", SheetId = sheet }, "componentId");
                var body = await Moved(project, await project.Applied(new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 10 }, "bodyId"), -5, 0, 0);
                if (x > 0)
                    body = await project.Applied(new RotateCommand { BodyId = body, Qw = 0, Qx = 0, Qy = 0, Qz = 1 }, "bodyId");
                await project.Applied(new SetComponentBodyCommand { ComponentId = card, BodyId = await Moved(project, body, x, 500, 0) });
                cards.Add(card);
            }

            var carrier = await project.Sheet(WiringProject.Text(cable is null ? "wire" : "cable", values: diameter));
            var wire = cable is null ? await project.Wire(cards[0], "a", cards[1], "a", carrier) : await project.Applied(
                new ConnectPlugsCommand { ComponentA = cards[0], ConnectorA = "j", ComponentB = cards[1], ConnectorB = "j", CableSheetId = carrier, PinMap = "1-1", LengthMillimetres = cable == "" ? null : cable }, "cableId");
            return new(project, assets, wire, await project.Applied(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }, "bodyId")) { First = cards[0] };
        }

        public static Task<Guid> Moved(WiringProject project, Guid body, double x, double y, double z) => project.Applied(new TranslateCommand { BodyId = body, Dx = x, Dy = y, Dz = z }, "bodyId");

        public async Task<Guid> Box(double[] low, double[] high, double turn = 0)
        {
            var body = await Project.Applied(new CreateBoxCommand { SizeX = high[0] - low[0], SizeY = high[1] - low[1], SizeZ = high[2] - low[2] }, "bodyId");
            if (turn != 0)
                body = await Project.Applied(new RotateCommand { BodyId = body, Qw = Math.Cos(turn / 2), Qx = 0, Qy = 0, Qz = Math.Sin(turn / 2) }, "bodyId");
            return await Moved(Project, body, (low[0] + high[0]) / 2, 500 + ((low[1] + high[1]) / 2), (low[2] + high[2]) / 2);
        }

        // A wall across the wire at x = 50, with a round hole around it.
        public async Task Hole(double diameter)
        {
            var pin = await Moved(Project, await Project.Applied(new CreateCylinderCommand { Radius = diameter / 2, Height = 40 }, "bodyId"), 0, 0, 0.5);
            pin = await Moved(Project, await Project.Applied(new RotateCommand { BodyId = pin, Qw = Math.Sqrt(0.5), Qx = 0, Qy = Math.Sqrt(0.5), Qz = 0 }, "bodyId"), 50, 500, 0);
            await Project.Applied(new SubtractCommand { MinuendBodyId = await Box([48, -60, -60], [52, 60, 60]), SubtrahendBodyId = pin }, "bodyId");
        }

        // A box of 10 mm as an STL file, whole or with one triangle that is absent.
        public async Task Mesh(bool isClosed, float x, float y)
        {
            int[][] corners = [[0, 2, 3], [0, 3, 1], [4, 5, 7], [4, 7, 6], [0, 1, 5], [0, 5, 4], [2, 6, 7], [2, 7, 3], [0, 4, 6], [0, 6, 2], [1, 3, 7], [1, 7, 5]];
            using MemoryStream file = new();
            using BinaryWriter writer = new(file);
            writer.Write(new byte[80]);
            writer.Write(isClosed ? 12 : 11);
            foreach (var triangle in corners.Skip(isClosed ? 0 : 1))
            {
                writer.Write(new byte[12]);
                foreach (var corner in triangle)
                    Array.ForEach([x + (corner % 2 * 10), 500 + y + (corner / 2 % 2 * 10), (corner / 4 * 10) - 5], writer.Write);
                writer.Write((short)0);
            }

            await Project.Applied(new ImportStlCommand { Asset = Assets.Add(file.ToArray()) }, "bodyId");
        }

        public async Task<WirePathCheckInfo> Ask(string points = Straight, string? radius = null)
        {
            var text = string.Join('|', points.Split('|').Select(point => point.Split(' ').Select(number => double.Parse(number, CultureInfo.InvariantCulture)).ToArray())
                .Select(point => FormattableString.Invariant($"{Zero}:{point[0]}:{point[1] + 500}:{point[2]}:false")));
            var path = await Project.Applied(new SetWirePathCommand { ConnectionIds = $"{Wire}", Points = text, BendRadius = radius }, "wirePathId");
            return (await Project.Session.Query<WirePathCheckInfo>(new CheckWirePathQuery { WirePathId = path })).Result!;
        }
    }

    [NativeManifoldFact]
    public async Task Case_34_Has_Its_Free_Distances()
    {
        var bench = await Bench.Of();
        await bench.Box([20, 1.5, -40], [80, 5, 40]);
        var straight = (await bench.Ask()).FreeDistance!.Value;

        // The middle of the arc is the nearest point of its straight parts to a small wall across the corner at (30, 0).
        bench = await Bench.Of();
        var middle = 12.5 / Math.Sqrt(2);
        await bench.Box([19 + middle, 8 - middle, -9], [21 + middle, 12 - middle, 9], -Math.PI / 4);
        var arc = (await bench.Ask("0 0 0|30 0 0|30 60 0", "10")).FreeDistance!.Value;
        var parts = WireLine.Of([(0, 0, 0), (30, 0, 0), (30, 60, 0)], 10).Line!.Stretches().Single(part => part.IsArc).Points;
        Assert.Equal(9, parts.Count);
        ElectricCase.Check("ELE-34", new()
        {
            ["straight wire: free distance"] = straight,
            ["arc: largest distance between the arc and its straight parts"] = parts.Zip(parts.Skip(1), (a, b) => 10 - WireLine.Far(WireLine.Between(a, b, 0.5), (20, 10, 0))).Max(),
            ["arc: free distance, when the straight parts are 1.5 mm from the wall"] = arc,
        });
    }

    public static TheoryData<string, string> Words() => new()
    {
        { "free", "good" },
        { "wall", "refused blocked" },
        { "hole 12", "good" }, // Case 29: the plug of 11.34 mm passes.
        { "hole 10", "depends plug-near" },
        { "hole 10 removable", "depends wire-then-plug" },
        { "edge", "depends sharp-edge" },
        { "beside", "good" }, // The plug goes round the block, and the wire moves to it from the side.
        { "round", "depends near" },
        { "mesh", "refused blocked" },
        { "mesh beside", "good" },
        { "open mesh", "not-verified body-unread plug-near" },
        { "open mesh beside", "depends plug-near" },
        { "supposed", "depends" },
        { "no diameter", "not-verified diameter-unknown" },
        { "no place", "depends end-unknown" },
        { "out of the plug", "depends not-at-plug" },
        { "turned back", "good" },
        { "bend", "depends bend-tight" },
        { "own body", "depends own-shape bend-tight" },
        { "tip", "depends sharp-edge" },
        { "one slope", "good" }, // Three points on one sloped line: the turn is only a rounding.
        { "small turn", "good" },
        { "cable 50", "depends cable-short" },
        { "cable", "depends cable-short" },
        { "cable 100", "good" },
    };

    [NativeManifoldTheory]
    [MemberData(nameof(Words))]
    public async Task Each_Scene_Has_Its_Word(string scene, string expected)
    {
        var bench = scene switch
        {
            "hole 10 removable" => await Bench.Of(Plug + " removable=true"),
            "supposed" => await Bench.Of(state: "supposed"),
            "no diameter" => await Bench.Of(diameter: "bendRadius 10 mm"),
            "no place" => await Bench.Of(Plug.Replace(" plugLength=10", "", StringComparison.Ordinal)),
            "cable" or "cable 50" or "cable 100" => await Bench.Of(cable: scene[5..].Trim()),
            _ => await Bench.Of(),
        };
        await (scene switch
        {
            "wall" => bench.Box([48, -60, -60], [52, 60, 60]),
            "hole 12" => bench.Hole(12),
            "hole 10" or "hole 10 removable" => bench.Hole(10),
            "edge" => bench.Box([48, 1.5, -60], [52, 60, 60]),
            "beside" => bench.Box([40, 5, -60], [60, 60, 60]),
            "round" => Round(bench),
            "tip" => Tip(bench),
            "small turn" => bench.Box([40, 6, -5], [60, 9, 5]),
            "mesh" => bench.Mesh(true, 45, -5),
            "mesh beside" => bench.Mesh(true, 45, 15),
            "open mesh" => bench.Mesh(false, 45, 2),
            "open mesh beside" => bench.Mesh(false, 45, 6),
            _ => Task.CompletedTask,
        });
        var answer = await (scene switch
        {
            "out of the plug" => bench.Ask("12 0 0|100 0 0"),
            "turned back" => bench.Ask("100 0 0|0 0 0"),
            "bend" => bench.Ask("0 0 0|40 0 0|40 40 0|60 40 0|60 0 0|100 0 0", "5"),
            "own body" => bench.Ask("0 0 0|40 0 0|40 0 40|-5 0 40|-5 0 -40|50 0 -40|50 0 0|100 0 0", "5"),
            "one slope" => bench.Ask("0 0 0|15 0 0|33.3 6.1 0|51.6 12.2 0|85 0 0|100 0 0", "17"),
            "small turn" => bench.Ask("0 0 0|33.3 0.000003 0|100 0 0"),
            _ => bench.Ask(),
        });
        Assert.Equal(expected, string.Join(' ', answer.Findings.Select(finding => finding.Reason).Prepend(answer.Verdict)));
        Assert.Equal(scene is "supposed" or "no diameter" or "no place", answer.Inputs.Count > 0);

        // The tip is 0.15 mm from the wire.
        static async Task Tip(Bench bench)
            => await Bench.Moved(bench.Project, await bench.Project.Applied(new CreateConeCommand { Radius = 3, Height = 20 }, "bodyId"), 50, 500, -11);

        // The flat faces of a cylinder are inside its true face, and the wire is between the two.
        static async Task Round(Bench bench)
            => await Bench.Moved(bench.Project, await bench.Project.Applied(new CreateCylinderCommand { Radius = 20, Height = 40 }, "bodyId"), 50, 520.8501, 0);
    }

    // The judge: points on the true arc with sine and cosine, and the distance to a turned box in the frame of the box. It uses no solid.
    [NativeManifoldFact]
    public async Task Random_Boxes_Have_The_Distance_Of_The_True_Arc()
    {
        Random random = new(514);
        var bench = await Bench.Of();
        List<(double X, double Y, double Z)> line = [];
        for (var i = 0; i <= 4000; i++)
        {
            var (part, turn) = (i / 4000.0, i / 4000.0 * Math.PI / 2);
            line.AddRange([(30 * part, 0, 0), (30 + (20 * Math.Sin(turn)), 20 - (20 * Math.Cos(turn)), 0), (50, 20 + (60 * part), 0)]);
        }

        Dictionary<Guid, double> free = [];
        for (var i = 0; i < 60; i++)
        {
            var on = line[random.Next(line.Count)];
            double[] middle = [Math.Max(on.X, 15) + random.Next(-9, 10), on.Y + random.Next(-9, 10), random.Next(-9, 10)], half = [.. Enumerable.Range(0, 3).Select(_ => random.Next(1, 8) + 0.3)];
            var turn = random.NextDouble() * 3;
            var (cos, sin) = (Math.Cos(turn), Math.Sin(turn));
            double Far((double X, double Y, double Z) point)
            {
                var (x, y) = (point.X - middle[0], point.Y - middle[1]);
                double[] beside = [Math.Abs((x * cos) + (y * sin)) - half[0], Math.Abs((y * cos) - (x * sin)) - half[1], Math.Abs(point.Z - middle[2]) - half[2]];
                return Math.Sqrt(beside.Sum(way => Math.Max(0, way) * Math.Max(0, way)));
            }

            free.Add(await bench.Box([.. middle.Zip(half, (a, b) => a - b)], [.. middle.Zip(half, (a, b) => a + b)], turn), line.Min(Far) - 0.85);
        }

        var answer = await bench.Ask("0 0 0|50 0 0|50 80 0", "20");
        List<Guid> Of(string reason) => [.. answer.Findings.Where(finding => finding.Reason == reason).SelectMany(finding => finding.BodyIds)];
        // Two times the margin of 0.0964 mm, and the step of the points.
        foreach (var (body, distance) in free)
            Assert.True(Of("blocked").Contains(body) ? distance < 0 : distance >= 0 ? distance > 0.2 != Of("near").Contains(body) || distance <= 0.2 : distance > -0.2 && Of("near").Contains(body), $"{distance}, {answer}");
        Assert.True(free.Values.Count(distance => distance > 0.2) > 10 && free.Values.Count(distance => distance < 0) > 10, string.Join(" ", free.Values));
        // With no body in the way, the free distance is never more than the true one.
        foreach (var body in free.Where(pair => pair.Value < 0.2).Select(pair => pair.Key))
            await bench.Project.Applied(new RemoveBodyCommand { BodyId = body });
        Assert.InRange((await bench.Ask("0 0 0|50 0 0|50 80 0", "20.0")).FreeDistance!.Value - free.Values.Where(distance => distance >= 0.2).Min(), -0.2, 1e-6);
    }
}
