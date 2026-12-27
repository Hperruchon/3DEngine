using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Core.Wiring;
using Design.Electric;
using Design.Tests.Geometry;
using Design.Values;

namespace Design.Tests.Wiring;

// ADR-0414 (row S6.3, TASK-0833): the wire of a path through a joint. The axis is vertical, at (0, 0, 1000). The two bodies that hold the clamps are 300 mm below the wire, so only the walls are near.
public sealed class WireMotionTests
{
    private const string Known = "outerDiameter 1.7 mm, bendRadius 5 mm";

    internal sealed record Arm(WiringProject Project, Guid Path, Guid Joint, Guid Turning, SetWirePathCommand Drawn)
    {
        // The points are around the axis: the ones of the fixed body, a bar, and the ones of the body that turns. The angles are in degrees.
        public static async Task<Arm> Of(double[][] points, int fixedCount, double lower = 0, double upper = 60, string values = Known, string? radius = null, string kind = JointRecord.Pivot, bool isTurningFirst = false)
        {
            var project = WiringProject.WithRealBodies();
            const string pins = "a plus number=1, b minus number=2";
            var (cardA, cardB) = (await project.Part("card", pins), await project.Part("card", pins));
            var wire = await project.Wire(cardA, "a", cardB, "a", await project.Sheet(WiringProject.Text("wire", values: values)));
            var (still, arm) = (await Box(project, -100, 0, -300, 10), await Box(project, 100, 0, -300, 10));
            var joint = await project.Applied(Turn(still, arm, kind, lower, upper), "jointId");
            var texts = points.Select((point, i) => FormattableString.Invariant($"{(i < fixedCount ? still : arm)}:{point[0]}:{point[1]}:{point[2] + 1000}:{(i == 1 || i == points.Length - 2 ? "true" : "false")}"));
            var drawn = new SetWirePathCommand { ConnectionIds = $"{wire}", Points = string.Join('|', isTurningFirst ? texts.Reverse() : texts), BendRadius = radius };
            return new(project, await project.Applied(drawn, "wirePathId"), joint, arm, drawn);
        }

        // The axis of each joint is the vertical one. The angles are in degrees.
        public static AddJointCommand Turn(Guid parent, Guid child, string kind, double lower = 0, double upper = 60)
        {
            var (low, high) = (Math.SinCos(lower * Math.PI / 180), Math.SinCos(upper * Math.PI / 180));
            var bare = new AddJointCommand { Kind = kind, ParentBodyId = parent, ParentMesh = "frame", ParentX1 = 0, ParentY1 = 0, ParentZ1 = 1000, ParentX2 = 0, ParentY2 = 0, ParentZ2 = 1, ParentX3 = 1, ParentY3 = 0, ParentZ3 = 1000, ChildBodyId = child, AsPlaced = true };
            return kind == JointRecord.Pivot ? bare with { LowerCos = low.Cos, LowerSin = low.Sin, UpperCos = high.Cos, UpperSin = high.Sin } : bare;
        }

        public static async Task<Guid> Box(WiringProject project, double x, double y, double z, double size)
            => await project.Applied(new TranslateCommand { BodyId = await project.Applied(new CreateBoxCommand { SizeX = size, SizeY = size, SizeZ = size }, "bodyId"), Dx = x, Dy = y, Dz = 1000 + z }, "bodyId");

        public async Task<WireMotionInfo> Ask(double? length = null, long? first = null)
            => (await Project.Session.Query<WireMotionInfo>(new CheckWireMotionQuery { WirePathId = Path, FreeLength = length, FirstPoint = first })).Result!;
    }

    internal static readonly double[][] Line = [[-110, 0, 0], [-100, 0, 0], [100, 0, 0], [110, 0, 0]];

    private static string Words(WireMotionInfo info) => string.Join(" | ", info.Sections.Select(one => string.Join(' ', one.Findings.Select(finding => $"{finding.Verdict} {finding.Reason}").Prepend(one.Verdict))));

    // Each line: the scene and the free length, the words, and the numbers of the first finding: the two angles and the value.
    [NativeManifoldTheory]
    [InlineData("free", 205, "good", "")]
    [InlineData("turning clamp first", 205, "good", "")]
    [InlineData("free", 190, "refused refused short", "0 0 10")]
    [InlineData("free", 0, "depends depends bend", "0 28.8 192.2")]
    [InlineData("drawn too short", 0, "depends depends short", "-60 -60 26.8")]
    [InlineData("bend 40", 205, "good", "")]
    [InlineData("bend 50", 205, "depends depends bend", "46.2 60 84")]
    [InlineData("clamp turned back", 205, "good", "")]
    [InlineData("locked", 170, "good", "")]
    [InlineData("full circle", 170, "refused refused short", "270 270 30")]
    [InlineData("wall", 205, "depends depends tube", "10.3 60 ")]
    [InlineData("wall that turns", 205, "depends depends tube", "10.3 60 ")]
    [InlineData("wall far", 205, "good", "")]
    [InlineData("other joint", 205, "depends depends other-joints", "  ")]
    [InlineData("out of the plane", 205, "depends depends not-flat depends twist", "  ")]
    [InlineData("no direction", 205, "not-verified not-verified clamp-direction", "  ")]
    [InlineData("no diameter", 205, "not-verified not-verified bend-radius-missing not-verified diameter-unknown", "  ")]
    [InlineData("no limits", 205, "not-verified not-verified limits-missing", "  ")]
    [InlineData("loose", 205, "not-verified not-verified joint-loose", "  ")]
    [InlineData("slider", 205, "not-verified not-verified joint-kind", "  ")]
    [InlineData("two joints", 205, "not-verified not-verified several-joints", "  ")]
    // A quarter turn, at the end 100 mm apart with opposite directions. Arc, straight, arc is there 100 + (pi - 2) r long: 120 mm give 17.5 mm.
    [InlineData("quarter turn", 120, "good", "")]
    [InlineData("quarter turn", 95, "refused refused short", "90 90 5")]
    [InlineData("quarter turn, bend 17.6", 120, "refused refused bend", "90 90 17.5")]
    public async Task Each_Scene_Has_Its_Word(string scene, double length, string words, string numbers)
    {
        double[][] points = scene switch
        {
            "out of the plane" => [[-110, 0, 0], [-100, 0, 0], [100, 0, 20], [110, 0, 20]],
            "no direction" => [[-110, 0, 0], [-100, 0, 0], [100, 0, 0]],
            "drawn too short" => [[-110, 0, 0], [-100, 0, 0], [50, 86.6, 0], [55, 95.3, 0]],
            "locked" or "full circle" => [[-110, 0, 0], [-100, 0, 0], [0, 100, 0], [0, 110, 0]],
            "clamp turned back" => [[-110, 0, 0], [-100, 0, 0], [100, 0, 0], [108.7, -5, 0]],
            "quarter turn" or "quarter turn, bend 17.6" => [[-30, -50, 0], [0, -50, 0], [50, 0, 0], [50, 30, 0]],
            _ => Line,
        };
        var (lower, upper) = scene switch { "drawn too short" => (-60, 0), "locked" => (0, 0), "full circle" => (-180, 180), "quarter turn" or "quarter turn, bend 17.6" => (0, 90), _ => (0, 60) };
        var arm = await Arm.Of(points, 2, lower, upper, values: scene switch { "no diameter" => "", "out of the plane" => Known + ", twistMax 100 deg/m", _ => Known }, radius: scene switch { "bend 40" => "40", "bend 50" => "50", "quarter turn, bend 17.6" => "17.6", _ => null },
            kind: scene == "slider" ? JointRecord.Slider : JointRecord.Pivot, isTurningFirst: scene == "turning clamp first");
        var project = arm.Project;
        Guid? named = null;
        if (scene.StartsWith("wall", StringComparison.Ordinal))
            named = await Arm.Box(project, 0, scene == "wall far" ? -150 : 40, 0, 10);
        if (scene is "wall that turns" or "two joints" or "other joint")
        {
            var next = named ?? await Arm.Box(project, 300, 0, -300, 10);
            await project.Applied(Arm.Turn(arm.Turning, next, scene == "wall that turns" ? JointRecord.Fixed : JointRecord.Pivot), "jointId");
            if (scene == "two joints")
                await project.Applied(arm.Drawn with { CommandId = Guid.NewGuid(), Points = arm.Drawn.Points.Replace($"{arm.Turning}", $"{next}", StringComparison.Ordinal) }, "wirePathId");
        }

        if (scene == "loose")
            await project.Applied(new SetJointStateCommand { JointId = arm.Joint, State = JointRecord.Loose }, "jointId");
        if (scene == "no limits")
            await project.Applied(new SetJointLimitsCommand { JointId = arm.Joint, None = true }, "jointId");
        var info = await arm.Ask(length > 0 ? length : null);
        var first = info.Sections[0].Findings.FirstOrDefault();
        Assert.Equal((words, numbers), (Words(info), first is null ? "" : FormattableString.Invariant($"{first.FromAngle:0.#} {first.ToAngle:0.#} {first.Value:0.#}")));
        if (named is { } wall && first?.Reason == "tube")
            Assert.Equal([wall], first.BodyIds);
    }

    [NativeManifoldFact]
    public async Task A_Question_With_No_Answer_Is_Refused_And_A_Wire_That_No_Joint_Moves_Is_Not_Verified()
    {
        var arm = await Arm.Of(Line, 2);
        foreach (var (length, first) in new (double?, long?)[] { (0, null), (-5, null), (double.NaN, null), (1e200, null), (null, 2), (null, 7) })
        {
            var asked = await arm.Project.Session.Query<WireMotionInfo>(new CheckWireMotionQuery { WirePathId = arm.Path, FreeLength = length, FirstPoint = first });
            Assert.Equal("E-WIRING-PATH-INVALID", asked.Error?.Code);
        }

        var still = await Arm.Of(Line, 4);
        var info = await still.Ask();
        Assert.Equal(("not-verified", 0), (info.Verdict, info.Sections.Count));
    }

    // The second way: poses of random scenes, with the turn of each clamp and the place of the wire written again here.
    [NativeManifoldTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(22)]
    [InlineData(26)]
    [InlineData(29)]
    public async Task No_Pose_Contradicts_The_Word(int seed)
    {
        Random random = new(seed);
        var (lower, upper, place) = (-60 * random.NextDouble(), 90 * random.NextDouble(), random.NextDouble() - 0.5);
        double Any(double low, double high) => low + ((high - low) * random.NextDouble());
        var (stay, move) = ((X: -Any(60, 140), Y: 0.0), (X: Any(60, 140) * Math.Cos(place), Y: 100 * Math.Sin(place)));
        var (from, to) = (Any(-0.4, 0.4), Any(-0.4, 0.4));
        var arm = await Arm.Of([[stay.X - (10 * Math.Cos(from)), -10 * Math.Sin(from), 0], [stay.X, 0, 0], [move.X, move.Y, 0], [move.X + (10 * Math.Cos(to)), move.Y + (10 * Math.Sin(to)), 0]], 2, lower, upper);
        var wallAt = (X: Any(-60, 60), Y: Any(20, 90) * (seed % 2 == 0 ? 1 : -1));
        var wall = await Arm.Box(arm.Project, wallAt.X, wallAt.Y, 0, 10);
        var length = Any(0.97, 1.15) * Poses().Max(pose => pose.Far);
        var findings = (await arm.Ask(length)).Sections[0].Findings;
        var missing = Poses().Max(pose => pose.Far) - length;
        Assert.Equal(missing > 0, findings.Any(finding => finding is { Verdict: "refused", Reason: "short" } && Math.Abs(finding.Value!.Value - missing) < 0.01));
        if (missing > 0)
            return;

        var tube = findings.FirstOrDefault(finding => finding.Reason == "tube" && finding.BodyIds.Contains(wall));
        Assert.All(Poses(), pose => Assert.True(!Touches(pose) || (tube?.FromAngle <= pose.Angle + 1e-6 && tube?.ToAngle >= pose.Angle - 1e-6)));
        if (!findings.Any(finding => finding.Reason == "bend"))
            Assert.All(Poses().Where((_, i) => i % 60 == 0), pose => Assert.Equal(Verdict.Good, WireArcs.Bend(new(stay.X, stay.Y, from, pose.X, pose.Y, to + (pose.Angle * Math.PI / 180)), 0, 0, length, 5).Word));

        IEnumerable<(double Angle, double X, double Y, double Far)> Poses() => Enumerable.Range(0, 721).Select(i => lower + ((upper - lower) * i / 720)).Select(angle =>
        {
            var (sine, cosine) = Math.SinCos(angle * Math.PI / 180);
            var (x, y) = ((move.X * cosine) - (move.Y * sine), (move.X * sine) + (move.Y * cosine));
            return (angle, x, y, Math.Sqrt(((x - stay.X) * (x - stay.X)) + ((y - stay.Y) * (y - stay.Y))));
        });

        // The box is 10 mm wide, so its half is 5 mm. The wire is 1.7 mm thick.
        bool Touches((double Angle, double X, double Y, double Far) pose) => Enumerable.Range(0, 201).Any(i =>
        {
            var (x, y) = (Math.Abs(stay.X + ((pose.X - stay.X) * i / 200) - wallAt.X) - 5, Math.Abs(stay.Y + ((pose.Y - stay.Y) * i / 200) - wallAt.Y) - 5);
            return Math.Sqrt(Math.Pow(Math.Max(x, 0), 2) + Math.Pow(Math.Max(y, 0), 2)) < (Math.Sqrt((length * length) - (pose.Far * pose.Far)) / 2) + 0.85;
        });
    }
}
