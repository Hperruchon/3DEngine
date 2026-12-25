using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Values;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics.Ground;

// A second way for the word of MachineStand, on random machines: it draws divisions of the load, one after the other, and looks for one that slips, that needs a
// force that pulls, or that is too much for a motor. A machine with the word "good" has none. The way of MachineStand is not used here: this one adds the forces
// of the weights and of the feet in space, and a contact slips when some motion of the machine on the floor gives more work than its frictions take.
public class MachineStandJudgeTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private sealed record Foot(Vector3D Place, int Part, double Friction, double Most);

    [Fact]
    public void No_Division_Of_The_Load_Breaks_A_Good_Machine()
    {
        var random = new Random(7);
        var words = new Dictionary<(Verdict, StandLimit), int>();
        for (var i = 0; i < 250; i++)
        {
            var (answer, fault) = Try(random);
            words[(answer.Word, answer.Limit)] = words.GetValueOrDefault((answer.Word, answer.Limit)) + 1;
            Assert.True(answer.Word != Verdict.Good || fault is null, $"machine {i}: {fault}");
        }
        foreach (var (word, count) in words)
            output.WriteLine($"{word}: {count}");
        Assert.True(words[(Verdict.Good, StandLimit.None)] > 30);
        Assert.True(words[(Verdict.Refused, StandLimit.Slips)] > 5 && words[(Verdict.Refused, StandLimit.Tips)] > 5 && words[(Verdict.Depends, StandLimit.Motor)] > 5);
    }

    private static double Between(Random random, double low, double high) => low + (high - low) * random.NextDouble();

    private static Vector3D Any(Random random, double size) => new(Between(random, -size, size), Between(random, -size, size), Between(random, -size, size));

    // A body with 0 to 3 legs, 3 to 6 feet, any slope, any push. One machine in ten has a lifted foot, almost no load, or a foot on another floor.
    private static (StandAnswer Answer, string? Fault) Try(Random random)
    {
        var turn = Slope(Between(random, 0, 25) * random.NextDouble(), Between(random, 0, 360), out var normal);
        var plane = new GroundPlane(null, normal * Between(random, -1, 1), normal);
        var (legs, count, special) = (random.Next(4), random.Next(3, 7), random.Next(30));
        var parts = new List<LinkedPart> { new(Solid(Between(random, 0.2, 2), new(0.1, 0.1, 0.1), Any(random, 0.03) + new Vector3D(0, 0, 0.1)), ValueState.Typed) };
        var joints = new List<LinkedJoint>();
        var feet = Enumerable.Range(0, count).Select(i => (Place: new Vector3D(Between(random, -0.15, 0.15), Between(random, -0.15, 0.15), 0), Part: i < legs ? i + 1 : random.Next(2) == 0 ? 0 : random.Next(legs + 1))).ToArray();
        for (var i = 0; i < legs; i++)
        {
            var axis = random.Next(4) == 0 ? NoTurn : UnitQuaternion.About(Any(random, 1), Between(random, 0, 3));
            var kind = random.Next(5) == 0 ? JointKind.Slider : JointKind.Pivot;
            parts.Add(new(Solid(Between(random, 0, 0.1), new(0.01, 0.01, 0.05), Any(random, 0.02)), ValueState.Typed));
            joints.Add(new("leg", kind, 0, i + 1, new(feet[i].Place + Any(random, 0.05), axis), new(default, axis)));
        }

        var weight = Weight * (special == 0 ? 1e-9 : 1);
        var machine = new LinkedParts(parts, joints, 0, new(plane.Point, turn), weight);
        var (radius, isKnown) = (random.Next(2) * 0.01, random.Next(4) > 0);
        var points = new List<StandPoint>();
        var judged = new List<Foot>();
        double? Highest(double low) => random.Next(isKnown ? 2 : 3) switch { 0 => low, 1 => low + 0.2, _ => null };
        var one = Between(random, 0, 1);
        var (isOne, highest) = (random.Next(2) == 0, Highest(one));
        for (var i = 0; i < count; i++)
        {
            var arm = feet[i].Part > 0 ? joints[feet[i].Part - 1].InParent.Position : default;
            var low = isOne ? one : Between(random, 0, 1);
            var high = isOne ? highest : Highest(low);
            var lifted = special == 1 && i == 0 ? Between(random, 0, 2e-5) : 0;
            var other = special == 2 && i == 0 ? new GroundPlane(null, plane.Point + normal * 0.01, normal) : plane;
            var above = special == 2 && i == 0 ? 0.01 : lifted;
            points.Add(new(new("foot", new(0, feet[i].Part), feet[i].Place - arm + new Vector3D(0, 0, radius + above), radius, other, low, ValueState.Typed), high, true));
            judged.Add(new(plane.Point + turn * (feet[i].Place + new Vector3D(0, 0, above)), feet[i].Part, low, high ?? Math.Max(1, low)));
        }

        // Two corners of one part can be the ends of an edge, and the load can be at each point of it.
        for (var i = 0; radius == 0 && i < count; i++)
            for (var j = 0; j < i; j++)
                if (feet[i].Part == feet[j].Part && judged.Count < count + 3)
                    judged.Add(new(judged[j].Place + (judged[i].Place - judged[j].Place) * random.NextDouble(), feet[i].Part,
                        Math.Min(judged[i].Friction, judged[j].Friction), Math.Min(judged[i].Most, judged[j].Most)));

        var pushes = new List<ForceRecord>();
        if (random.Next(2) == 0)
            pushes.Add(new(random.Next(parts.Count), null, Any(random, 0.05), Any(random, random.Next(2) == 0 ? 3 : 0.3) * (special == 0 ? 1e-9 : 1), (Any(random, 0.05) + normal * (random.Next(2) * Between(random, -1, 1))) * (special == 0 ? 1e-9 : 1),
                null, null, null, "push", ValueState.Typed));
        if (special == 3)
            pushes.Add(new(0, null, new(0, 0, 0.1), weight * -(parts.Sum(part => part.Mass.Mass) * Between(random, 0.98, 1.001)), default, null, null, null, "lifts", ValueState.Typed));
        StandMotor[] motors = [.. joints.Select((_, i) => Between(random, 0.05, joints[i].Kind == JointKind.Slider ? 30 : 1.5) is var rated ? new StandMotor(i, new(0.9 * rated, null, 1.1 * rated, ValueState.Sheet)) : default)];
        var answer = MachineStand.Of(machine, new double[legs], points, motors, pushes);
        Assert.Equal(answer.Word, MachineStand.Of(machine, new double[legs], [.. Enumerable.Reverse(points)], motors, pushes).Word);
        return (answer, answer.Word == Verdict.Good ? Fault(random, plane, turn, parts, joints, judged, motors, pushes, weight) : null);
    }

    private static string? Fault(Random random, GroundPlane plane, UnitQuaternion turn, List<LinkedPart> parts, List<LinkedJoint> joints, List<Foot> feet, StandMotor[] motors,
        List<ForceRecord> pushes, Vector3D weight)
    {
        Vector3D Origin(int part) => plane.Point + (part == 0 ? default : turn * joints[part - 1].InParent.Position);

        // All that the weights and the pushes give to some parts, about a place.
        (Vector3D Force, Vector3D Moment) Given(Func<int, bool> takes, Vector3D about)
        {
            var (force, moment) = (default(Vector3D), default(Vector3D));
            void Add(int part, Vector3D place, Vector3D one, Vector3D own)
            {
                if (takes(part))
                    (force, moment) = (force + one, moment + own + (place - about).Cross(one));
            }
            for (var part = 0; part < parts.Count; part++)
                Add(part, Origin(part) + turn * parts[part].Mass.Centre, weight * parts[part].Mass.Mass, default);
            foreach (var push in pushes)
                Add(push.Body, Origin(push.Body) + turn * push.Point, push.Force, push.Moment);
            return (force, moment);
        }

        var normal = plane.Normal;
        var (all, whole) = Given(_ => true, plane.Point);
        var load = -all.Dot(normal);
        if (load <= 0)
            return "nothing holds it on the floor";
        var side = all + normal * load;

        // Every three feet that can carry the load alone, then parts of these divisions.
        var corners = new List<double[]>();
        for (var i = 0; i < feet.Count; i++)
            for (var j = i + 1; j < feet.Count; j++)
                for (var k = j + 1; k < feet.Count; k++)
                {
                    var (a, b, c) = (feet[i].Place - plane.Point, feet[j].Place - plane.Point, feet[k].Place - plane.Point);

                    // The sum of n (place x normal) is minus the moment along the floor, and the sum of n is the load.
                    var flat = (whole - normal * whole.Dot(normal)) * -1;
                    var middle = normal.Cross(flat) * (1 / load);
                    var area = (b - a).Cross(c - a).Dot(normal);
                    if (Math.Abs(area) < 1e-9)
                        continue;
                    double[] own = [(c - b).Cross(middle - b).Dot(normal) / area, (a - c).Cross(middle - c).Dot(normal) / area, (b - a).Cross(middle - a).Dot(normal) / area];
                    if (own.Min() < 0)
                        continue;
                    var division = new double[feet.Count];
                    (division[i], division[j], division[k]) = (own[0] * load, own[1] * load, own[2] * load);
                    corners.Add(division);
                }
        if (corners.Count == 0)
            return "it tips";
        corners = [.. corners.OrderBy(_ => random.Next()).Take(25)];
        for (var draw = 0; draw < 12 + corners.Count; draw++)
        {
            double[] shares = [.. corners.Select((_, i) => draw < corners.Count ? i == draw ? 1.0 : 0 : -Math.Log(1 - random.NextDouble()))];
            var sum = shares.Sum();
            double[] division = [.. feet.Select((_, foot) => corners.Select((corner, i) => corner[foot] * shares[i] / sum).Sum())];

            // The motion of the machine on the floor that takes the most work from its frictions: a turn about a place, or a move.
            double Lost(double x, double y, double spin)
            {
                var across = turn * new Vector3D(1, 0, 0);
                var speed = across * x + normal.Cross(across) * y;
                var gets = speed.Dot(side) + spin * whole.Dot(normal);
                for (var i = 0; i < feet.Count; i++)
                    gets -= division[i] * feet[i].Friction * (speed + normal.Cross(feet[i].Place - plane.Point) * spin).Length();
                return gets / Math.Sqrt(x * x + y * y + 0.01 * spin * spin);
            }
            var (best, at) = (double.NegativeInfinity, (X: 0.0, Y: 0.0, Spin: 0.0));
            for (var step = 0; step < 100; step++)
            {
                var size = step < 40 ? 1 : 0.5 * (1 - step / 100.0);
                var from = step < 40 ? default : at;
                var next = (X: from.X + size * Between(random, -1, 1), Y: from.Y + size * Between(random, -1, 1), Spin: from.Spin + 10 * size * Between(random, -1, 1));
                if (Lost(next.X, next.Y, next.Spin) is var lost && lost > best)
                    (best, at) = (lost, next);
            }
            if (best > 1e-9 * load)
                return $"it slips: {best / load}";

            // The forces along the floor that hold the machine: each foot takes its part of the push to the side, and of the turn about the middle of the load.
            var middle = feet.Select((foot, i) => (foot.Place - plane.Point) * (division[i] / load)).Aggregate((sum, one) => sum + one);
            var round = feet.Select((foot, i) => division[i] * ((foot.Place - plane.Point - middle).Length() is var far ? far * far : 0)).Sum();
            var spin = (whole - middle.Cross(side)).Dot(normal) / round;
            Vector3D[] along = [.. feet.Select((foot, i) => (side * (1 / load) + normal.Cross(foot.Place - plane.Point - middle) * spin) * -division[i])];
            bool Holds(int foot, Vector3D force) => force.Length() <= feet[foot].Most * division[foot];
            if (!feet.Select((_, i) => Holds(i, along[i])).All(holds => holds))
                continue;

            // Each motor: the foot of its leg can also push against one other foot, as hard as the two frictions permit.
            foreach (var (joint, rated) in motors)
            {
                var place = Origin(joint + 1);
                var axis = turn * (joints[joint].InParent.Turn * new Vector3D(0, 0, 1));
                var (force, moment) = Given(part => part == joint + 1, place);
                for (var i = 0; i < feet.Count; i++)
                    if (feet[i].Part == joint + 1 && normal * division[i] + along[i] is var gets)
                        (force, moment) = (force + gets, moment + (feet[i].Place - place).Cross(gets));
                var own = random.Next(feet.Count);
                if (feet[own].Part != joint + 1)
                    own = feet.FindIndex(foot => foot.Part == joint + 1);
                for (var other = 0; other < feet.Count; other++)
                    foreach (var way in new[] { -1, 1 })
                    {
                        if (feet[other].Part == joint + 1)
                            continue;
                        var line = (feet[other].Place - feet[own].Place).Unit() * way;
                        var (low, high) = (0.0, 4 * load);
                        for (var half = 0; half < 40; half++)
                            if ((low + high) / 2 is var size && Holds(own, along[own] + line * size) && Holds(other, along[other] - line * size))
                                low = size;
                            else
                                high = (low + high) / 2;
                        var foot = line * low;
                        var effort = Math.Abs(axis.Dot(joints[joint].Kind == JointKind.Slider ? force + foot : moment + (feet[own].Place - place).Cross(foot)));
                        if (effort > rated.Low!.Value * (1 + 1e-9))
                            return $"motor {joint} needs {effort} of {rated.Low}";
                    }
            }
        }
        return null;
    }
}
