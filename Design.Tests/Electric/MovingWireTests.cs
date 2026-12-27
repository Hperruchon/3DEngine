using Design.Electric;
using Design.Values;

namespace Design.Tests.Electric;

// The wire through a joint against the cases ELE-37 to ELE-40.
public class MovingWireTests
{
    private const double Down = -Math.PI / 2, Up = Math.PI / 2, Radius = 17, Degree = Math.PI / 180;

    private static readonly (PlaneClamps Clamps, double Length)[] Layouts =
        [(new(0, 0, Up, 60, 0, Down), 79.407), (new(0, 0, Up, 60, 0, Down), 94.248), (new(0, 0, Up, 80, 0, Down), 12 + (34 * Math.PI)), (new(0, 0, 0, 60, 0, 0), 75), (new(0, 0, Up, 80, 0, Down), 118.8)];

    [Theory]
    [InlineData("ELE-37")]
    [InlineData("ELE-38")]
    [InlineData("ELE-39")]
    [InlineData("ELE-40")]
    public void Each_Answer_Of_The_Case_Holds(string name)
        // The property of ELE-40 has its own test below.
        => ElectricCase.Check(name, Results(name), [.. ElectricCase.Names(name).Where(answer => answer.StartsWith("property"))]);

    private static Dictionary<string, object> Results(string name)
    {
        var travel = new ClampTravel(20, 20, 0);
        var (_, largest, at) = travel.Extremes(Math.PI / 2, 3 * Math.PI / 2);
        if (name == "ELE-37")
            return new() { ["straight distance at 60 degrees"] = travel.Distance(60 * Degree), ["straight distance at 90 degrees"] = travel.Distance(90 * Degree), ["straight distance at 180 degrees"] = travel.Distance(at) };
        if (name == "ELE-38")
        {
            return new()
            {
                ["distance at each end"] = travel.Distance(3 * Math.PI / 2), ["largest distance, at 180 degrees"] = largest, ["missing length"] = largest - 30,
                ["word of the wire"] = largest > 30 ? Verdict.Refused : Verdict.Good,
            };
        }

        if (name == "ELE-39")
        {
            return new()
            {
                ["radius of the tube, clamps at 90 degrees"] = MovingWire.TubeRadius(50, travel.Distance(Math.PI / 2)), ["radius of the tube, clamps 40 mm apart"] = MovingWire.TubeRadius(50, 40),
                ["distance that samples of 5 degrees can hide"] = MovingWire.HiddenDistance(20, 5 * Degree), ["distance that samples of 1 degree can hide"] = MovingWire.HiddenDistance(20, Degree),
            };
        }

        var results = new Dictionary<string, object>();
        for (var i = 1; i <= Layouts.Length; i++)
        {
            var (clamps, length) = Layouts[i - 1];
            var bend = WireArcs.Bend(clamps, 0, 0, length, Radius);
            (results[$"layout {i}: radius of the {(i == 4 ? "three " : "")}arcs"], results[$"layout {i}: word"]) = (bend.Radius, bend.Word);
            if (i < 5)
                results[$"layout {i}: smallest radius of the natural shape"] = Natural(clamps, length, 640, 0);
        }

        return results;
    }

    [Fact]
    public void The_Best_Arcs_Bend_At_Least_Half_As_Much_As_The_Natural_Shape()
    {
        var (random, shapes) = (new Random(5), 0);
        while (shapes < 25)
        {
            var clamps = new PlaneClamps(0, 0, Angle(random), 1, 0, Angle(random));
            var length = 1.02 + (4 * Math.Pow(random.NextDouble(), 2));
            if (WireArcs.Bend(clamps, 0, 0, length, 1).Radius is > 0 and var best && Natural(clamps, length, 40, -1, 0, 1) is > 0 and var natural && ++shapes > 0)
                Assert.True(best <= 2 * natural, $"{clamps} {length}: {best} and {natural}");
        }
    }

    // The second way: a shape has 0.99 times the found radius, and none has 1.01 times it or more. The scene of R-0715 first, then random ones.
    [Fact]
    public void The_Best_Radius_Is_The_One_Of_A_Dense_Search()
    {
        var random = new Random(3);
        var scenes = new[] { 95.0, 100, 105, 110, 120 }.Select(length => (new PlaneClamps(0, -40, 0, 40, 0, Up), length))
            .Concat(Enumerable.Range(0, 6).Select(_ => (new PlaneClamps(0, 0, Angle(random), 1, 0, Angle(random)), 1.05 + (2 * random.NextDouble())))).ToList();
        foreach (var (clamps, length) in scenes)
        {
            var best = WireArcs.Bend(clamps, 0, 0, length, 1e-3).Radius;
            Assert.True(HasShape(clamps, length, 0.99 * best, 800), $"{best}");
            for (var radius = 1.01 * best; radius < length; radius *= 1.02)
                Assert.False(HasShape(clamps, length, radius), $"{best} and {radius}");
        }
    }

    // In each travel, one angle has only shapes that cross themselves: 0.8449 rad, and 0 rad (the review of TASK-1714).
    [Theory]
    [InlineData(0.8866754250662159, -14.57508387837389, 31.431787504451492, 0.9293540851093022, 0.84, 0.85, 117.39382417251177, 1.041654907186355)]
    [InlineData(-1.412697221396087, -38.33132382682351, -4.433830138206181, 1.035651752106155, 0, 0.01, 179.85782336421684, 1.0892793471409377)]
    public void A_Wire_That_Must_Cross_Itself_Is_Not_Good(double first, double lastX, double lastY, double last, double from, double to, double length, double radius)
        => Assert.Equal(Verdict.Depends, WireArcs.Bend(new(-40, 0, first, lastX, lastY, last), from, to, length, radius).Word);

    // A second way without the proof: at each pose of a "good" travel, small steps of the end parts must find a shape. A refused pose has none.
    [Fact]
    public void The_Word_On_The_Bend_Holds_At_Each_Angle_Of_The_Travel()
    {
        var (random, words) = (new Random(7), new int[4]);
        for (var i = 0; i < 16; i++)
        {
            var clamps = new PlaneClamps(Side(), Side() / 5, Angle(random), Side(), -Side() / 5, Angle(random));
            var (from, radius) = (Angle(random), 2 + (random.NextDouble() * 8));
            var to = from + (random.NextDouble() * 2);
            var poses = Enumerable.Range(0, 7).Select(step => clamps.Turned(from + ((to - from) * step / 6))).ToList();
            var length = poses.Max(pose => pose.Distance) * (1.01 + (random.NextDouble() * 0.9));
            var bend = WireArcs.Bend(clamps, from, to, length, radius);
            words[(int)bend.Word]++;
            if (bend.Word == Verdict.Good)
                Assert.All(poses, pose => Assert.Contains(Enumerable.Range(0, 7), size => HasShape(pose, length, 2 * radius * Math.Pow(1.2, size))));
            else if (bend.Word == Verdict.Refused)
                Assert.DoesNotContain(Enumerable.Range(0, 7), size => HasShape(clamps.Turned(bend.From), length, radius * Math.Pow(1.2, size)));
        }

        Assert.True(words[(int)Verdict.Good] > 3 && words[(int)Verdict.Refused] > 0 && words[(int)Verdict.Depends] > 3, string.Join(' ', words));

        double Side() => 20 + (random.NextDouble() * 40);
    }

    private static double Angle(Random random) => ((random.NextDouble() * 2) - 1) * Math.PI;

    private static bool HasShape(PlaneClamps clamps, double length, double radius, int steps = 200)
    {
        foreach (var (first, last, middle) in new[] { (1, 1, 0), (1, -1, 0), (-1, 1, 0), (-1, -1, 0), (1, 1, 1), (-1, -1, 1), (1, 1, -1), (-1, -1, -1) })
        {
            var before = double.NaN;
            for (var step = 0; step <= steps; step++)
            {
                var more = LengthOf(clamps, length * step / (2.0 * steps), radius, first, last, middle) - length;
                if (more * before <= 0 && Math.Abs(more - before) < radius)
                    return true;
                before = more;
            }
        }

        return false;
    }

    // The length by vectors from tangent point to tangent point. Middle: the side of the third arc, or 0. Not a number: no such shape.
    private static double LengthOf(PlaneClamps clamps, double end, double radius, int first, int last, int middle)
    {
        var (u, v) = ((X: Math.Cos(clamps.First), Y: Math.Sin(clamps.First)), (X: Math.Cos(clamps.Last), Y: Math.Sin(clamps.Last)));
        var p = (X: clamps.X + (end * u.X) - (first * radius * u.Y), Y: clamps.Y + (end * u.Y) + (first * radius * u.X));
        var q = (X: clamps.LastX - (end * v.X) - (last * radius * v.Y), Y: clamps.LastY - (end * v.Y) + (last * radius * v.X));
        var span = Math.Sqrt(((q.X - p.X) * (q.X - p.X)) + ((q.Y - p.Y) * (q.Y - p.Y)));
        var n = (X: (q.X - p.X) / span, Y: (q.Y - p.Y) / span);
        if (middle != 0)
        {
            var height = middle * Math.Sqrt((4 * radius * radius) - (span * span / 4));
            // The two directions at right angles to the lines from the end centers to the middle one.
            var a = (X: (n.X * span / 2) + (first * height * n.Y), Y: (n.Y * span / 2) - (first * height * n.X));
            var b = (X: a.X - (n.X * span), Y: a.Y - (n.Y * span));
            var (one, two) = ((X: -first * a.Y, Y: first * a.X), (X: -first * b.Y, Y: first * b.X));
            var (x, y, z) = (Turn(u, one, first), Turn(one, two, -first), Turn(two, v, first));
            return x > Math.PI || z > Math.PI || y > (middle > 0 ? 1 : 5.0 / 3) * Math.PI || (middle < 0 && span < 2 * radius) ? double.NaN : (2 * end) + (radius * (x + y + z));
        }

        var straight = first == last ? span : Math.Sqrt((span * span) - (4 * radius * radius));
        var (sine, cosine) = (first == last ? 0 : first * 2 * radius / span, straight / span);
        var line = (X: (n.X * cosine) - (n.Y * sine), Y: (n.X * sine) + (n.Y * cosine));
        var (start, stop) = (Turn(u, line, first), Turn(line, v, last));
        return start > Math.PI || stop > Math.PI ? double.NaN : (2 * end) + straight + (radius * (start + stop));

        static double Turn((double X, double Y) from, (double X, double Y) to, int side)
        {
            var turn = Math.Atan2(side * ((from.X * to.Y) - (from.Y * to.X)), (from.X * to.X) + (from.Y * to.Y));
            return turn < -1e-9 ? turn + (2 * Math.PI) : Math.Max(turn, 0);
        }
    }

    // The smallest radius of the shape with the least energy: the elastica, by Newton steps on the angles of short parts, from several starts. Zero: not found.
    private static double Natural(PlaneClamps clamps, double length, int parts, params int[] turns)
    {
        var last = clamps.First + Math.IEEERemainder(clamps.Last - clamps.First, 2 * Math.PI);
        return (from turn in turns from bump in new[] { 0, 2.2, -2.2 } from waves in new[] { 1, 2 }
            select Elastica(clamps.LastX - clamps.X, clamps.LastY - clamps.Y, clamps.First, last + (2 * Math.PI * turn), length, bump, waves, parts)).Min().Radius;
    }

    private static (double Energy, double Radius) Elastica(double x, double y, double first, double last, double length, double bump, int waves, int parts)
    {
        var (step, none) = (length / parts, (double.PositiveInfinity, 0.0));
        double[] t = [.. Enumerable.Range(0, parts + 1).Select(i => first + ((last - first) * i / parts) + (bump * Math.Sin(Math.PI * waves * i / parts)))];
        var (diagonal, force, sines, cosines) = (new double[parts + 1], new double[parts + 1], new double[parts + 1], new double[parts + 1]);
        var (pullX, pullY, move) = (0.0, 0.0, 1.0);
        for (var round = 0; round < 300 && move > 1e-9; round++)
        {
            var isNewton = round > 40 && move < 0.1;
            var (missingX, missingY) = (-x, -y);
            for (var i = 0; i <= parts; i++)
            {
                var weight = i == 0 || i == parts ? step / 2 : step;
                (sines[i], cosines[i]) = (-weight * Math.Sin(t[i]), weight * Math.Cos(t[i]));
                (missingX, missingY) = (missingX + cosines[i], missingY - sines[i]);
                if (i == 0 || i == parts)
                    continue;
                force[i] = ((2 * t[i]) - t[i - 1] - t[i + 1]) / step;
                diagonal[i] = (2 / step) + (isNewton ? (-pullX * cosines[i]) + (pullY * sines[i]) : 0);
            }

            var (free, byX, byY) = (Solve(force), Solve(sines), Solve(cosines));
            var (xx, xy, yy) = (Sum(sines, byX), Sum(sines, byY), Sum(cosines, byY));
            var (restX, restY, square) = (missingX - Sum(sines, free), missingY - Sum(cosines, free), (xx * yy) - (xy * xy));
            if (Math.Abs(square) < 1e-14)
                return none;
            (pullX, pullY) = (((restX * yy) - (restY * xy)) / square, ((restY * xx) - (restX * xy)) / square);
            double[] change = [.. free.Select((value, i) => -value - (pullX * byX[i]) - (pullY * byY[i]))];
            move = change.Max(Math.Abs);
            var factor = Math.Min(isNewton ? 1 : 0.7, 0.5 / Math.Max(move, 1e-300));
            for (var i = 1; i < parts; i++)
                t[i] += factor * change[i];
        }

        if (move > 1e-8)
            return none;
        var bend = Math.Max(Math.Abs((-3 * t[0]) + (4 * t[1]) - t[2]), Math.Abs((3 * t[^1]) - (4 * t[^2]) + t[^3]));
        for (var i = 1; i < parts; i++)
            bend = Math.Max(bend, Math.Abs(t[i + 1] - t[i - 1]));
        return (Enumerable.Range(0, parts).Sum(i => (t[i + 1] - t[i]) * (t[i + 1] - t[i])) / step, 2 * step / bend);

        double Sum(double[] a, double[] b)
        {
            var sum = 0.0;
            for (var i = 1; i < parts; i++)
                sum += a[i] * b[i];
            return sum;
        }

        double[] Solve(double[] right)
        {
            var (upper, found) = (new double[parts + 1], new double[parts + 1]);
            for (var i = 1; i < parts; i++)
            {
                var pivot = diagonal[i] + (i > 1 ? upper[i - 1] / step : 0);
                (upper[i], found[i]) = (-1 / step / pivot, (right[i] + (i > 1 ? found[i - 1] / step : 0)) / pivot);
            }

            for (var i = parts - 2; i > 0; i--)
                found[i] -= upper[i] * found[i + 1];
            return found;
        }
    }
}
