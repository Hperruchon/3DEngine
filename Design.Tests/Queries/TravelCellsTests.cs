using Design.Contracts;
using Design.Core;
using Design.Core.Exact;
using Design.Core.Queries;
using Design.Kernel;

namespace Design.Tests.Queries;

// ADR-0619 (row B5.11, TASK-1637): the cells of the turn of a pivot against a second way on random small hinges. The second way knows no cell: it turns the
// corners by the sine and the cosine of many angles, and it takes the true distance of two boxes from their edges and corners, where the cells take a
// length along a direction. A contact that the cells do not see is the error that no test may let through.
public sealed class TravelCellsTests
{
    private const double Tolerance = 0.01;
    private const double Rounding = 1e-6;
    private readonly record struct P(double X, double Y, double Z)
    {
        public static P operator +(P a, P b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        public static P operator -(P a, P b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        public static P operator *(double k, P a) => new(k * a.X, k * a.Y, k * a.Z);

        public double Dot(P b) => (X * b.X) + (Y * b.Y) + (Z * b.Z);

        public P Cross(P b) => new((Y * b.Z) - (Z * b.Y), (Z * b.X) - (X * b.Z), (X * b.Y) - (Y * b.X));

        public double Length => Math.Sqrt(Dot(this));
    }

    // A box: a corner and three edges.
    private sealed record Block(P Corner, P[] Edges)
    {
        public P At(double a, double b, double c) => Corner + (a * Edges[0]) + (b * Edges[1]) + (c * Edges[2]);

        public P[] Corners { get; } = [.. from a in Ends from b in Ends from c in Ends select Corner + (a * Edges[0]) + (b * Edges[1]) + (c * Edges[2])];

        private static readonly double[] Ends = [0, 1];

        // Two boxes that are more than one millimetre apart by a ball about each one: a length below their distance, and null when they are nearer.
        private static double? Far(Block a, Block b)
            => (a.At(0.5, 0.5, 0.5) - b.At(0.5, 0.5, 0.5)).Length - a.Half - b.Half is > 1 and var gap ? gap : null;

        private double Half => Math.Sqrt(Edges.Sum(edge => edge.Dot(edge))) / 2;

        public Block Turned(P origin, P axis, double angle)
        {
            var (sine, cosine) = Math.SinCos(angle);
            P Turn(P v) => (cosine * v) + (sine * axis.Cross(v)) + ((1 - cosine) * axis.Dot(v) * axis);
            return new(origin + Turn(Corner - origin), [.. Edges.Select(Turn)]);
        }

        // The least length that parts two boxes that cross, or a value above zero when they are apart: the fifteen directions of two boxes.
        public static double Apart(Block a, Block b)
        {
            if (Far(a, b) is { } far)
                return far;
            var best = double.NegativeInfinity;
            foreach (var direction in a.Edges.Concat(b.Edges).Concat(a.Edges.SelectMany(e => b.Edges.Select(e.Cross))))
            {
                if (direction.Length < 1e-9)
                    continue;
                var along = (1 / direction.Length) * direction;
                var (p, q) = (a.Corners.Select(along.Dot).ToList(), b.Corners.Select(along.Dot).ToList());
                best = Math.Max(best, Math.Max(p.Min() - q.Max(), q.Min() - p.Max()));
            }

            return best;
        }

        // The true distance of two boxes that are apart: the least one of a corner to the other box and of an edge to an edge.
        public static double Distance(Block a, Block b)
        {
            if (Far(a, b) is { } far)
                return far;
            if (Apart(a, b) is var apart && apart <= 0)
                return 0;

            // The length along a direction is never above the distance, and no test asks for more than this one.
            if (apart > 1)
                return apart;
            var least = Math.Min(a.Corners.Min(b.ToPoint), b.Corners.Min(a.ToPoint));
            foreach (var (p, u) in a.Lines())
            {
                foreach (var (q, v) in b.Lines())
                {
                    // Two lines that do not cross at their inside have their least distance at a corner, which the first line has.
                    var n = u.Cross(v);
                    if (n.Length < 1e-9)
                        continue;
                    var (s, t) = ((q - p).Cross(v).Dot(n) / n.Dot(n), (q - p).Cross(u).Dot(n) / n.Dot(n));
                    if (s is >= 0 and <= 1 && t is >= 0 and <= 1)
                        least = Math.Min(least, (p + (s * u) - q - (t * v)).Length);
                    else
                        least = Math.Min(least, Math.Min(Math.Min(ToLine(p, q, v), ToLine(p + u, q, v)), Math.Min(ToLine(q, p, u), ToLine(q + v, p, u))));
                }
            }

            return least;
        }

        private static double ToLine(P point, P from, P along) => (point - from - (Math.Clamp((point - from).Dot(along) / along.Dot(along), 0, 1) * along)).Length;

        private double ToPoint(P point)
        {
            var at = Edges.Select(edge => Math.Clamp((point - Corner).Dot(edge) / edge.Dot(edge), 0, 1)).ToArray();
            return (point - At(at[0], at[1], at[2])).Length;
        }

        private IEnumerable<(P From, P Along)> Lines()
        {
            foreach (var (i, j, k) in new[] { (0, 1, 2), (1, 0, 2), (2, 0, 1) })
            {
                foreach (var (b, c) in new[] { (0, 0), (0, 1), (1, 0), (1, 1) })
                    yield return (Corner + (b * Edges[j]) + (c * Edges[k]), Edges[i]);
            }
        }
    }

    private static P Direction(Random random)
    {
        while (true)
        {
            var at = new P((2 * random.NextDouble()) - 1, (2 * random.NextDouble()) - 1, (2 * random.NextDouble()) - 1);
            if (at.Length is > 0.1 and < 1)
                return (1 / at.Length) * at;
        }
    }

    private static (KernelSolid Solid, Block Block) Made(double[] size, BodyPlacement placement)
    {
        var solid = Placements.Apply(placement, KernelSolid.Box(Guid.NewGuid(), Rational.FromDouble(size[0]), Rational.FromDouble(size[1]), Rational.FromDouble(size[2])));
        P At(double x, double y, double z)
        {
            var (px, py, pz) = Placements.Apply(placement, x * size[0] / 2, y * size[1] / 2, z * size[2] / 2);
            return new(px, py, pz);
        }

        var corner = At(-1, -1, -1);
        return (solid, new(corner, [At(1, -1, -1) - corner, At(-1, 1, -1) - corner, At(-1, -1, 1) - corner]));
    }

    private static (KernelSolid Solid, Block Block) Anywhere(Random random, double reach)
    {
        double[] size = [1 + (6 * random.NextDouble()), 1 + (6 * random.NextDouble()), 0.3 + (3 * random.NextDouble())];
        var (axis, half) = (Direction(random), random.NextDouble() * Math.PI);
        var straight = random.Next(2) == 0;
        var (s, c) = straight ? (0, 1) : Math.SinCos(half);
        double Place() => reach * ((2 * random.NextDouble()) - 1);
        return Made(size, new BodyPlacement(c, s * axis.X, s * axis.Y, s * axis.Z, Place(), Place(), Place()));
    }

    private static double Angle((double C, double S) turn) => Math.Atan2(turn.S, turn.C) is var angle && angle < 0 ? angle + (2 * Math.PI) : angle;

    // The three kinds of a hinge: two parts that are apart at the start, a lid that lies on its box at the start or at the end, and the two parts of the joint.
    [Theory]
    [InlineData("apart", 30, 60)]
    [InlineData("rest", 20, 400)]
    [InlineData("joint", 10, 6)]
    public void The_Cells_See_Each_Contact_That_A_Fine_Search_Sees(string kind, int hinges, int angles)
    {
        var random = new Random(1637);
        var (free, stopped) = (0, 0);
        for (var hinge = 0; hinge < hinges;)
        {
            var (origin, axis) = (new P((4 * random.NextDouble()) - 2, (4 * random.NextDouble()) - 2, (4 * random.NextDouble()) - 2), random.Next(2) == 0 ? new P(1, 0, 0) : Direction(random));
            var range = random.Next(5) == 0 ? (2 * Math.PI) - 0.001 : 0.05 + (5 * random.NextDouble());
            var atEnd = false;
            List<(KernelSolid Solid, Block Block)> moving, still;
            if (kind == "rest")
            {
                // The lid lies on the plane z = 0 of the box, beside its axis, and it goes up when it turns about -x or +x.
                double[] size = [2 + (4 * random.NextDouble()), 2 + (4 * random.NextDouble()), 1], cover = [2 + (4 * random.NextDouble()), 2 + (4 * random.NextDouble()), 0.5 + random.NextDouble()];
                var up = random.NextDouble() * 2;
                (origin, axis) = (new(0, (size[1] / 2) + (2 * random.NextDouble()) - 0.7, up), new(-1, 0, 0));
                range = 0.1 + (3 * random.NextDouble());
                still = [Made(size, new(1, 0, 0, 0, 0, 0, -0.5))];
                moving = [Made(cover, new(1, 0, 0, 0, random.NextDouble(), random.NextDouble() - 0.5, cover[2] / 2))];
                atEnd = random.Next(2) == 0;
            }
            else
            {
                var reach = kind == "joint" ? 4 : 7;
                moving = [Anywhere(random, reach), Anywhere(random, reach)];
                still = [Anywhere(random, reach), Anywhere(random, reach)];
            }

            if (atEnd)
            {
                // The same hinge from its open end: the axis goes the other way.
                var (s, c) = Math.SinCos(-range / 2);
                var turn = new BodyPlacement(c, s, 0, 0, 0, 0, 0);
                var (ox, oy, oz) = Placements.Apply(turn, origin.X, origin.Y, origin.Z);
                turn = turn with { Dx = origin.X - ox, Dy = origin.Y - oy, Dz = origin.Z - oz };
                moving = [.. moving.Select(part => (Placements.Apply(turn, part.Solid), part.Block.Turned(origin, new(1, 0, 0), -range)))];
                axis = new(1, 0, 0);
            }

            // Kernel solids of the two bodies: one pair for each box of the one and each box of the other, so the judge needs no union.
            List<TravelCells.BodyPair> pairs = [.. moving.SelectMany(m => still.Select(s => new TravelCells.BodyPair(m.Solid, s.Solid, kind == "joint")))];
            List<(Block Moving, Block Still)> blocks = [.. moving.SelectMany(m => still.Select(s => (m.Block, s.Block)))];
            double Depth(double angle) => blocks.Min(pair => Block.Apart(pair.Moving.Turned(origin, axis, angle), pair.Still));
            double Gap(double angle) => blocks.Min(pair => Block.Distance(pair.Moving.Turned(origin, axis, angle), pair.Still));
            double Thickness(int pair, double angle)
            {
                var (s, c) = Math.SinCos(angle / 2);
                var turn = new BodyPlacement(c, s * axis.X, s * axis.Y, s * axis.Z, 0, 0, 0);
                var (ox, oy, oz) = Placements.Apply(turn, origin.X, origin.Y, origin.Z);
                turn = turn with { Dx = origin.X - ox, Dy = origin.Y - oy, Dz = origin.Z - oz };
                return PlanarBoolean.Intersect(Placements.Apply(turn, pairs[pair].Moving), pairs[pair].Still) is { } shared ? 2 * shared.Volume().ToDouble() / LengthTolerance.Area(shared) : 0;
            }

            bool Thick(int pair, double angle) => Thickness(pair, angle) > LengthTolerance.Length;

            // The exact test before the cells refuses an overlap at the start.
            if (Depth(0) < -1e-9 || (kind == "apart" && Gap(0) <= Tolerance))
                continue;
            hinge++;
            var (sine, cosine) = Math.SinCos(range);
            var found = TravelCells.Run(pairs, (origin.X, origin.Y, origin.Z), (axis.X, axis.Y, axis.Z), (cosine, sine), Tolerance,
                (pair, turn) => (Thick(pair, Angle(turn)), 1), TravelCells.CellLimit, TravelCells.DistanceLimit, CancellationToken.None);

            var place = found.Free ? range : Angle(found.Place!.Value);
            var name = $"{kind} {hinge}: {(found.Free ? "free" : "contact")} at {place} of {range}, {found.Cells} cells";
            (free, stopped) = found.Free ? (free + 1, stopped) : (free, stopped + 1);
            if (!found.Free && kind != "joint")
            {
                Assert.True(Gap(place) <= Tolerance + Rounding, $"{name}: the gap there is {Gap(place)}");
                Assert.True(Math.Abs(Math.Min(Gap(place), Tolerance) - found.Gap) < Rounding || Gap(place) < Rounding, $"{name}: the gap there is {Gap(place)}, and not {found.Gap}");
            }
            else if (!found.Free)
                Assert.True(Thick(found.Pair, place), name);
            for (var i = 0; i <= angles; i++)
            {
                var angle = range * i / angles;
                if (angle >= place && !found.Free)
                    break;
                if (kind == "joint")
                {
                    // Item 5: between two exact tests the overlap can grow a little, so the cells see each overlap of twice the thickness of a contact.
                    foreach (var pair in Enumerable.Range(0, pairs.Count).Where(pair => Block.Apart(blocks[pair].Moving.Turned(origin, axis, angle), blocks[pair].Still) < -LengthTolerance.Length))
                        Assert.True(Thickness(pair, angle) <= 2 * LengthTolerance.Length, $"{name}: an overlap of {Thickness(pair, angle)} at {angle}");
                }
                else if (kind == "rest")
                    Assert.True(Depth(angle) >= -LengthTolerance.Length, $"{name}: a depth of {Depth(angle)} at {angle}");
                else
                    Assert.True(Gap(angle) > (Tolerance * 15 / 16) - Rounding, $"{name}: a gap of {Gap(angle)} at {angle}");
            }
        }

        // The random hinges have the two answers.
        Assert.InRange(free, hinges / 10, hinges);
        Assert.InRange(stopped, hinges / 10, hinges);
    }
}
