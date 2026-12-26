using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Values;
using Xunit;
using static Design.Tests.Mechanics.Ground.GroundScenes;

namespace Design.Tests.Mechanics.Ground;

// A second way to find the instant of a landing (row S7.6). A machine moves far from its floor with steps that are 16 times smaller, and this file measures the
// gaps itself, from the places of the parts. The floor is then put a small distance above or below the lowest gap.
public class GroundInstantJudgeTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private const double Duration = 0.008;
    private const int Steps = 8, Smaller = 16, Machines = 16;

    // What the small steps say. Lands: the first instant in the floor.
    private sealed record Truth(double? Lands, Func<GroundState, double> Gap);

    [Theory]
    [InlineData(12)]
    [InlineData(14)]
    public void No_Landing_Passes_With_No_Word(int seed)
    {
        var random = new Random(seed);
        var faults = new List<string>();
        for (var i = 0; i < Machines; i++)
        {
            if (Try(random) is not { } found)
                continue;
            var (motion, start, truth, kind) = found;
            var run = GroundRun.Of(motion, start, Duration, Duration, [1], (_, _) => { });
            faults.Add($"{(truth.Lands is null ? "over" : "lands")}: {run.Fault}");
            if (truth.Lands is { } lands && run.Numbers is not null)
                Assert.Fail($"machine {i}, {kind}: it lands at {lands} s, and the run gives numbers after {run.Steps} steps");
            var (lowest, landing) = OnTheWay(motion, start, truth.Gap);
            Assert.True(lowest > -2e-8 && landing <= 1e-7, $"machine {i}, {kind}: lowest gap {lowest} m with no landing, {landing} m at the landing");
        }
        foreach (var group in faults.GroupBy(fault => fault))
            output.WriteLine($"{group.Key} {group.Count()}");
        Assert.Contains("over: ", faults);
        Assert.Contains("lands: UnknownValue", faults);
    }

    // A body turns at 150 rad/s. One pass is low and its gap settles, and a later pass goes into the plane by 2 or 0.5 micrometres. The later one is of another
    // point (the body rises at 2 m/s), or of the same point (the floor goes up). A formula gives each gap.
    [Theory]
    [InlineData(true, 0.04, 0.04, -2e-6)]
    [InlineData(false, 0.046, 0.0838, -5e-7)]
    public void A_Low_Pass_Does_Not_Hide_A_Later_One(bool isAnother, double duration, double shortest, double depth)
    {
        Vector3D[] places = isAnother
            ? [new(0.015027535428043883, 0, -0.1999913096962238), new(-0.21419879468382605, 0, -0.15562453378528815)]
            : [new(0.01498594145454847, 0, -0.1994377636224415)];
        var (rise, weight) = isAnother ? (2.0, Weight) : (0.0, default);
        double Height(double time) => isAnother
            ? 0 : 0.0002561047539745997 * (time - 0.0005) - 0.00045455829716454507 - 0.02666666666666667 * Math.Sin(75 * (time - 0.042387902047863905));
        double Climb(double time) => isAnother ? 0 : 0.0002561047539745997 - 2 * Math.Cos(75 * (time - 0.042387902047863905));
        var floor = new GroundPlane(null, default, new(0, 0, 1), time => new(new(0, 0, Height(time)), NoTurn, new(0, 0, Climb(time)), default));
        var motion = new GroundStep([new(Alone(Solid(1, new(0.3, 0.1, 0.3)), new(0, 0, 0.2), NoTurn, weight), true)],
            [.. places.Select((place, i) => new GroundPoint($"p{i}", new(0, 0), place, 0, floor, 0.3, ValueState.Measured, Bounce: 0))], []);

        double Gap(Vector3D place, double time) =>
            0.2 + rise * time + weight.Z * time * time / 2 - place.X * Math.Sin(150 * time) + place.Z * Math.Cos(150 * time) - Height(time);
        Assert.Equal(depth, Enumerable.Range(0, (int)(duration * 1e6)).Min(i => places.Min(place => Gap(place, i * 1e-6))), 5e-8);
        Assert.Null(GroundRun.Of(motion, motion.Start([[]], [[0, 0, rise, 0, 150, 0]]), duration, shortest, [0.05],
            (piece, numbers) => numbers[0] = piece.End.Groups[0].Base.Position.Z).Numbers);
    }

    // A body turns too fast for a step of 1 ms, so the first runs cut their steps. Two of them can then have the same small steps and the same numbers.
    // The formula gives the height of the point at the end: each such number was wrong by some of its margins.
    [Theory]
    [InlineData(1200, 0.005)]
    [InlineData(1600, 0.007)]
    [InlineData(3000, 0.017)]
    public void Two_Runs_With_The_Same_Small_Steps_Prove_Nothing(double rate, double margin)
    {
        var motion = new GroundStep([new(Alone(Solid(1, new(0.3, 0.1, 0.3)), new(0, 0, 1), NoTurn), true)],
            [new("p", new(0, 0), new(0.05, 0, 0), 0, new(null, default, new(0, 0, 1)), 0.3, ValueState.Measured)], []);
        var run = GroundRun.Of(motion, motion.Start([[]], [[0, 0, 0, 0, rate, 0]]), 0.05, 0.05, [margin],
            (piece, numbers) => numbers[0] = (piece.End.Groups[0].Base.Position + piece.End.Groups[0].Base.Turn * new Vector3D(0.05, 0, 0)).Z);
        var exact = 1 + Weight.Z * 0.05 * 0.05 / 2 - 0.05 * Math.Sin(rate * 0.05);
        Assert.True(run.Numbers is null || Math.Abs(run.Numbers[0] - exact) <= margin / 2, $"{run.Numbers?[0]} m, and the exact height is {exact} m");
        Assert.Equal(MotionFault.TooFast, motion.Next(motion.Start([[]], [[0, 0, 0, 0, rate, 0]]), 0.001, out _)![0].Halved);
    }

    // Each step of the first run keeps its own lowest gaps. A motion that has too many of them has no number: with longer parts, a low pass would hide a later one.
    [Fact]
    public void A_Motion_With_Too_Many_Lowest_Gaps_Has_No_Number()
    {
        var motion = new GroundStep([new(Alone(Solid(1, new(0.3, 0.1, 0.3)), new(0, 0, 1), NoTurn, default), true)],
            [.. Corners(0, new(0.3, 0.1, 0.3), new(null, new(0, 0, -1), new(0, 0, 1)), 0.3)], []);
        var points = motion.PointCount;
        var run = GroundRun.Of(motion, motion.Start([[]]), 4001.0 / points, 1, [1], (_, _) => { });
        Assert.Equal((null, MotionFault.Limits, 0L), (run.Numbers, run.Fault, run.Steps));
    }

    // The lowest gap on the way of the steps of 1 ms, up to the first landing, and the gap there. Each speed changes in a straight line in a step. There are 40 looks in each piece.
    private static (double Lowest, double AtLanding) OnTheWay(GroundStep motion, GroundState start, Func<GroundState, double> gap)
    {
        var (state, lowest) = (start, double.PositiveInfinity);
        for (var i = 1; i <= Steps && motion.Next(state, Duration * i / Steps, out _) is { } pieces; i++)
        {
            foreach (var piece in pieces)
            {
                if (piece.IsLanding)
                    return (lowest, Math.Abs(gap(piece.Start)));
                var (group, last, time) = (piece.Start.Groups[0], piece.End.Groups[0].Speeds, piece.End.Time - piece.Start.Time);
                var joints = group.Values.Length;
                for (var look = 1; look <= 40; look++)
                {
                    double[] move = [.. group.Speeds.Zip(last, (from, to) => (from + (to - from) * look / 80) * time * look / 40)];
                    var ((position, turn), values) = (group.Base, group.Values.Zip(move, (value, more) => value + more).ToArray());
                    if (move.Length > joints)
                        (position, turn) = (position + new Vector3D(move[joints], move[joints + 1], move[joints + 2]), turn.Turned(new(move[joints + 3], move[joints + 4], move[joints + 5]), 1));
                    lowest = Math.Min(lowest, gap(new(piece.Start.Time + time * look / 40, [new(new(position, turn), values, group.Speeds)], [], [])));
                }
            }
            state = pieces[^1].End;
        }
        return (lowest, 0);
    }

    private static double Between(Random random, double low, double high) => low + (high - low) * random.NextDouble();

    private static Vector3D Any(Random random, double size) => new(Between(random, -size, size), Between(random, -size, size), Between(random, -size, size));

    private static UnitQuaternion AnyTurn(Random random)
    {
        while (true)
        {
            var (w, v) = (Between(random, -1, 1), Any(random, 1));
            var length = Math.Sqrt(w * w + v.Dot(v));
            if (length is > 0.1 and < 1)
                return new(w / length, v.X / length, v.Y / length, v.Z / length);
        }
    }

    private static (GroundStep Motion, GroundState Start, Truth Truth, string Kind)? Try(Random random)
    {
        LinkedPart Part() => new(Solid(Between(random, 0.05, 0.5), new(Between(random, 0.01, 0.1), Between(random, 0.01, 0.1), Between(random, 0.01, 0.1)), Any(random, 0.02)), ValueState.Measured);
        var (parts, joints, values, speeds) = (new List<LinkedPart> { Part() }, new List<LinkedJoint>(), new List<double>(), new List<double>());
        var isFree = random.Next(4) > 0;
        var more = isFree ? random.Next(3) : 1 + random.Next(2);
        for (var i = 0; i < more; i++)
        {
            var kind = random.Next(3) == 0 ? JointKind.Slider : JointKind.Pivot;
            var near = random.Next(parts.Count);
            var (one, two) = (new JointFrame(Any(random, 0.05), AnyTurn(random)), new JointFrame(Any(random, 0.05), AnyTurn(random)));
            joints.Add(random.Next(2) == 0 ? new($"j{i}", kind, near, parts.Count, one, two) : new($"j{i}", kind, parts.Count, near, one, two));
            parts.Add(Part());
            values.Add(kind == JointKind.Pivot ? Between(random, -3, 3) : Between(random, -0.02, 0.02));
            speeds.Add(kind == JointKind.Pivot ? Between(random, -200, 200) : Between(random, -2, 2));
        }
        var linked = new LinkedParts(parts, joints, 0, new(Any(random, 0.1), AnyTurn(random)), Weight);
        var still = new LinkedParts(parts, joints, 0, new(default, NoTurn), Weight);
        if (isFree)
        {
            var (speed, turn) = (Any(random, 1), Any(random, random.Next(2) == 0 ? 20 : 170));
            speeds.AddRange([speed.X, speed.Y, speed.Z, turn.X, turn.Y, turn.Z]);
        }

        // A floor that stands, one that goes up and down while it tilts, or a face on a part.
        var (rate, size, tilt) = (Between(random, 50, 600), Between(random, 0, 0.002), Between(random, 0, 0.1));
        BodyMotion Shaken(double time)
        {
            var angle = tilt * Math.Sin(rate * time);
            return new(new(0, 0, size * Math.Cos(rate * time)), new(Math.Cos(angle / 2), Math.Sin(angle / 2), 0, 0), new(0, 0, -size * rate * Math.Sin(rate * time)), new(tilt * rate * Math.Cos(rate * time), 0, 0));
        }
        var kindOf = parts.Count > 1 && random.Next(3) == 0 ? 2 : random.Next(2);
        var (face, normal) = (random.Next(parts.Count), Any(random, 1).Unit());
        GroundPlane Plane(double height) => kindOf switch
        {
            0 => new(null, new(0, 0, height), new(0, 0, 1)),
            1 => new(null, new(0, 0, height), new(0, 0, 1), Shaken),
            _ => new(new GroundPart(0, face), normal * height, normal),
        };
        var shapes = new List<(int Part, Vector3D Centre, double Radius, Vector3D? Axis)>();
        for (var i = 1 + random.Next(6); i > 0; i--)
        {
            var part = random.Next(parts.Count);
            if (kindOf == 2 && part == face)
                part = (part + 1) % parts.Count;
            var shape = random.Next(3);
            shapes.Add((part, Any(random, 0.1), shape == 0 ? 0 : Between(random, 0.001, 0.03), shape == 2 ? Any(random, 1).Unit() : null));
        }
        GroundStep Machine(double height) => new([new(linked, isFree)],
            [.. shapes.Select((shape, i) => new GroundPoint($"p{i}", new(0, shape.Part), shape.Centre, shape.Radius, Plane(height), 0.3, ValueState.Measured, shape.Axis))], []);

        // The lowest gap over a plane through the origin of its frame.
        double Gap(GroundState state)
        {
            var (at, turn) = state.Groups[0].Base;
            var root = at - turn * parts[0].Mass.Centre;
            var bodies = still.Bodies([.. state.Groups[0].Values.Select(value => new JointMotion(value, 0, 0))])
                .Select(body => (Position: root + turn * body.Position, Turn: turn * body.Turn)).ToArray();
            var (floor, up) = kindOf switch
            {
                0 => (default, new Vector3D(0, 0, 1)),
                1 => (Shaken(state.Time).Position, Shaken(state.Time).Turn * new Vector3D(0, 0, 1)),
                _ => (bodies[face].Position, bodies[face].Turn * normal),
            };
            return shapes.Min(shape =>
            {
                var lean = shape.Axis is { } axis ? (bodies[shape.Part].Turn * axis).Dot(up) : 0;
                return up.Dot(bodies[shape.Part].Position + bodies[shape.Part].Turn * shape.Centre - floor) - shape.Radius * Math.Sqrt(Math.Max(0, 1 - lean * lean));
            });
        }
        var free = Machine(-1000);
        var start = free.Start([[.. values]], [[.. speeds]]);
        var gaps = new List<(double Time, double Gap)> { (0, Gap(start)) };
        try
        {
            Run(free, start, Duration, Steps * Smaller, piece =>
            {
                gaps.Add((piece.End.Time, Gap(piece.End)));
                return true;
            });
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        var least = gaps.Min(gap => gap.Gap);
        var depth = Math.Pow(10, Between(random, -7, -3)) * (random.Next(3) == 0 ? -1 : 1);

        // The parabola through three places of the small steps gives the lowest gap between them.
        var lowest = gaps.FindIndex(gap => gap.Gap == least);
        if (lowest > 0 && lowest < gaps.Count - 1)
        {
            var (a, b, c) = (gaps[lowest - 1].Gap, least, gaps[lowest + 1].Gap);
            least -= (a - c) * (a - c) / (8 * (a - 2 * b + c));
        }
        var height = least + depth;
        if (gaps[0].Gap - height < 2e-6)
            return null;
        var into = gaps.FindIndex(gap => gap.Gap <= height);
        double? lands = depth < 0 ? null : into < 0 ? gaps[lowest].Time
            : gaps[into - 1].Time + (gaps[into].Time - gaps[into - 1].Time) * (gaps[into - 1].Gap - height) / (gaps[into - 1].Gap - gaps[into].Gap);
        var motion = Machine(height);
        return (motion, motion.Start([[.. values]], [[.. speeds]]), new(lands, state => Gap(state) - height), $"free {isFree}, {parts.Count} parts, plane {kindOf}");
    }
}
