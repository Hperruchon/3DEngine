using Design.Mechanics;
using Design.Mechanics.Solid;

namespace Design.Tests.Mechanics.Solids;

// Closed solids of triangles for the tests.
internal static class Shapes
{
    // Closed loops of a flat drawing, pulled across it. The material is where a line to the outside crosses an odd count of sides.
    // rounded: what an import does to each coordinate.
    public static ClosedSolid Pulled(IEnumerable<IEnumerable<(double U, double V)>> loops, double length, Vector3D origin, Vector3D alongU, Vector3D alongV, Func<double, double>? rounded = null)
    {
        var drawing = loops.Select(loop => loop.ToList()).ToList();
        for (var loop = 0; loop < drawing.Count; loop++)
            if (Twice(drawing[loop]) > 0 != IsOuter(loop))
                drawing[loop].Reverse();
        var points = drawing.SelectMany(loop => loop).ToList();
        var pull = alongU.Cross(alongV) * length;
        var triangles = new List<(int, int, int)>();
        var starts = drawing.Select((_, loop) => drawing.Take(loop).Sum(before => before.Count)).ToList();
        for (var loop = 0; loop < drawing.Count; loop++)
            for (var at = 0; at < drawing[loop].Count; at++)
            {
                var (from, to) = (starts[loop] + at, starts[loop] + (at + 1) % drawing[loop].Count);
                triangles.Add((from, to, to + points.Count));
                triangles.Add((from, to + points.Count, from + points.Count));
            }
        foreach (var outer in Enumerable.Range(0, drawing.Count).Where(IsOuter))
        {
            var around = Enumerable.Range(starts[outer], drawing[outer].Count).ToList();
            foreach (var hole in Enumerable.Range(0, drawing.Count).Where(hole => !IsOuter(hole) && IsIn(drawing[hole][0], drawing[outer])).OrderByDescending(hole => drawing[hole].Max(point => point.U)))
                Join(around, [.. Enumerable.Range(starts[hole], drawing[hole].Count)]);
            foreach (var (a, b, c) in Ears(around))
            {
                triangles.Add((a, c, b));
                triangles.Add((a + points.Count, b + points.Count, c + points.Count));
            }
        }
        Vector3D Place((double U, double V) point) => origin + alongU * point.U + alongV * point.V;
        IEnumerable<Vector3D> corners = [.. points.Select(Place), .. points.Select(point => Place(point) + pull)];
        return new([.. rounded is null ? corners : corners.Select(corner => new Vector3D(rounded(corner.X), rounded(corner.Y), rounded(corner.Z)))], triangles);

        bool IsOuter(int loop) => drawing.Where((other, at) => at != loop && IsIn(drawing[loop][0], other)).Count() % 2 == 0;

        // A hole opens to the loop around it at the nearest corner that sees it.
        void Join(List<int> around, List<int> hole)
        {
            var (at, to) = (from one in Enumerable.Range(0, around.Count) from other in Enumerable.Range(0, hole.Count) select (one, other))
                .OrderBy(pair => Square(points[around[pair.one]], points[hole[pair.other]])).First(pair => !Crosses(points[around[pair.one]], points[hole[pair.other]]));
            around.InsertRange(at + 1, [.. hole[to..], .. hole[..(to + 1)], around[at]]);
        }

        bool Crosses((double U, double V) from, (double U, double V) to) => drawing.Any(loop => loop.Select((point, at) => (From: point, To: loop[(at + 1) % loop.Count]))
            .Any(side => Turn(from, to, side.From) * Turn(from, to, side.To) < 0 && Turn(side.From, side.To, from) * Turn(side.From, side.To, to) < 0));

        // The ear with the widest corner goes first, so no ear is thinner than it must be.
        IEnumerable<(int, int, int)> Ears(List<int> around)
        {
            while (around.Count > 2)
            {
                var ears = Enumerable.Range(0, around.Count).Select(at => (At: at, A: around[(at + around.Count - 1) % around.Count], B: around[at], C: around[(at + 1) % around.Count]))
                    .Where(ear => Turn(points[ear.A], points[ear.B], points[ear.C]) >= 0 && !around.Any(other => points[other] != points[ear.A] && points[other] != points[ear.B] && points[other] != points[ear.C]
                        && Turn(points[ear.A], points[ear.B], points[other]) >= 0 && Turn(points[ear.B], points[ear.C], points[other]) >= 0 && Turn(points[ear.C], points[ear.A], points[other]) >= 0)).ToList();
                if (ears.Count == 0)
                    throw new ArgumentException("The sides of the drawing cross.");
                var best = ears.MaxBy(ear => Turn(points[ear.A], points[ear.B], points[ear.C]) / Math.Max(Square(points[ear.A], points[ear.C]), Math.Max(Square(points[ear.A], points[ear.B]), Square(points[ear.B], points[ear.C]))));
                yield return (best.A, best.B, best.C);
                around.RemoveAt(best.At);
            }
        }
    }

    // A box with its first corner at `from`.
    public static ClosedSolid Box(Vector3D from, Vector3D alongU, Vector3D alongV, double u, double v, double w) => Pulled([[(0, 0), (u, 0), (u, v), (0, v)]], w, from, alongU, alongV);

    // A ball of 32 triangles for each eighth of it. Each corner has its own distance from the middle, from 0.6 to 1 of the radius. isHollow: with an empty room of the same shape in its middle.
    public static ClosedSolid Head(Vector3D middle, double radius, bool isHollow, Random random)
    {
        List<Vector3D> corners = [new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1)];
        List<(int A, int B, int C)> triangles = [(0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5)];
        for (var cut = 0; cut < 2; cut++)
        {
            var middles = new Dictionary<(int, int), int>();
            int Middle(int one, int other)
            {
                if (middles.TryAdd((Math.Min(one, other), Math.Max(one, other)), corners.Count))
                    corners.Add(((corners[one] + corners[other]) * 0.5).Unit());
                return middles[(Math.Min(one, other), Math.Max(one, other))];
            }
            triangles = [.. triangles.SelectMany(its => (Middle(its.A, its.B), Middle(its.B, its.C), Middle(its.C, its.A)) is var (p, q, r)
                ? new[] { (its.A, p, r), (p, its.B, q), (r, q, its.C), (p, q, r) } : [])];
        }
        List<Vector3D> outer = corners.ConvertAll(corner => corner * (radius * (0.6 + 0.4 * random.NextDouble())));
        return isHollow
            ? new([.. outer.Select(corner => middle + corner), .. outer.Select(corner => middle + corner * 0.7)], [.. triangles, .. triangles.Select(its => (its.A + outer.Count, its.C + outer.Count, its.B + outer.Count))])
            : new([.. outer.Select(corner => middle + corner)], triangles);
    }

    // One eighth of a thick ball with its centre at 0, on the sides x, y and z above 0. The corners are on the two balls, `sides` of them along a quarter of a circle.
    public static ClosedSolid EighthOfBall(double inside, double outside, int sides)
    {
        var corners = new List<Vector3D>();
        // Row r of a side of the eighth has r + 1 corners. Arcs from the axis z to the plane z = 0.
        int At(int row, int along, bool isOutside) => (isOutside ? (sides + 1) * (sides + 2) / 2 : 0) + row * (row + 1) / 2 + along;
        foreach (var radius in new[] { inside, outside })
            for (var row = 0; row <= sides; row++)
                for (var along = 0; along <= row; along++)
                {
                    var (down, around) = (Math.PI / 2 * row / sides, row == 0 ? 0 : Math.PI / 2 * along / row);
                    corners.Add(new Vector3D(row == 0 || along == row ? 0 : Math.Sin(down) * Math.Cos(around), row == 0 || along == 0 ? 0 : Math.Sin(down) * Math.Sin(around), row == sides ? 0 : Math.Cos(down)) * radius);
                }
        var triangles = new List<(int, int, int)>();
        for (var row = 0; row < sides; row++)
            for (var along = 0; along <= row; along++)
            {
                Both(At(row, along, true), At(row + 1, along, true), At(row + 1, along + 1, true));
                if (along < row)
                    Both(At(row, along, true), At(row + 1, along + 1, true), At(row, along + 1, true));
            }
        for (var row = 0; row < sides; row++)
        {
            Side(At(row, 0, false), At(row + 1, 0, false), At(row, 0, true), At(row + 1, 0, true));
            Side(At(row + 1, row + 1, false), At(row, row, false), At(row + 1, row + 1, true), At(row, row, true));
            Side(At(sides, row, false), At(sides, row + 1, false), At(sides, row, true), At(sides, row + 1, true));
        }
        return new(corners, triangles);

        void Both(int a, int b, int c)
        {
            var half = corners.Count / 2;
            triangles.Add((a, b, c));
            triangles.Add((a - half, c - half, b - half));
        }

        void Side(int inOne, int inOther, int outOne, int outOther)
        {
            triangles.Add((inOne, inOther, outOther));
            triangles.Add((inOne, outOther, outOne));
        }
    }

    private static bool IsIn((double U, double V) point, List<(double U, double V)> loop) => loop.Select((from, at) => (from, to: loop[(at + 1) % loop.Count]))
        .Count(side => side.from.V > point.V != side.to.V > point.V && point.U < side.from.U + (side.to.U - side.from.U) * (point.V - side.from.V) / (side.to.V - side.from.V)) % 2 == 1;

    private static double Twice(List<(double U, double V)> loop) => loop.Select((from, at) => (from, to: loop[(at + 1) % loop.Count])).Sum(side => side.from.U * side.to.V - side.to.U * side.from.V);

    private static double Turn((double U, double V) a, (double U, double V) b, (double U, double V) c) => (b.U - a.U) * (c.V - a.V) - (b.V - a.V) * (c.U - a.U);

    private static double Square((double U, double V) one, (double U, double V) other) => (one.U - other.U) * (one.U - other.U) + (one.V - other.V) * (one.V - other.V);
}
