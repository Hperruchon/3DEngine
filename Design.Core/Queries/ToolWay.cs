using Design.Contracts.Geometry;

namespace Design.Core.Queries;

// ADR-0305 item 4 (row B1.5, TASK-0667): a straight way out for a tool whose place is free. The tool goes out along its axis, or to the side in one of
// sixteen directions, from its place or from the highest place that it reaches along its axis. The way in is the same way. A way that
// turns or tilts the tool is not tested, so "no way" is no proof that the tool cannot come.
internal static class ToolWay
{
    // One flat convex piece of a solid.
    public sealed record Piece(IReadOnlyList<(double X, double Y, double Z)> Points, (double X, double Y, double Z) Normal);

    // The directions to the side: the first four are at right angles, and each other one is between two of them.
    private static readonly (int U, int V)[] Sides =
        [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1), (2, 1), (2, -1), (-2, 1), (-2, -1), (1, 2), (1, -2), (-1, 2), (-1, -2)];

    // The six faces of the box of a body that the check cannot read.
    public static IEnumerable<Piece> Faces(Aabb box)
    {
        var (a, b) = ((box.MinX, box.MinY, box.MinZ), (box.MaxX, box.MaxY, box.MaxZ));
        foreach (var (x, y, z) in new[] { (box.MinX, box.MinY, box.MinZ), (box.MaxX, box.MaxY, box.MaxZ) })
        {
            yield return new Piece([(x, a.MinY, a.MinZ), (x, b.MaxY, a.MinZ), (x, b.MaxY, b.MaxZ), (x, a.MinY, b.MaxZ)], (1, 0, 0));
            yield return new Piece([(a.MinX, y, a.MinZ), (b.MaxX, y, a.MinZ), (b.MaxX, y, b.MaxZ), (a.MinX, y, b.MaxZ)], (0, 1, 0));
            yield return new Piece([(a.MinX, a.MinY, z), (b.MaxX, a.MinY, z), (b.MaxX, b.MaxY, z), (a.MinX, b.MaxY, z)], (0, 0, 1));
        }
    }

    // The six faces of the smallest block along the axis about the cylinder.
    public static IEnumerable<Piece> BlockFaces(AxisCylinder c)
    {
        var (u, v) = Across(c.Direction);
        (double X, double Y, double Z) At(double a, double b, double t) => Plus(c.Point(t), Plus(Times(u, a * c.Radius), Times(v, b * c.Radius)));
        foreach (var side in new[] { -1, 1 })
        {
            yield return new Piece([At(side, -1, c.From), At(side, 1, c.From), At(side, 1, c.To), At(side, -1, c.To)], u);
            yield return new Piece([At(-1, side, c.From), At(1, side, c.From), At(1, side, c.To), At(-1, side, c.To)], v);
            var end = side < 0 ? c.From : c.To;
            yield return new Piece([At(-1, -1, end), At(1, -1, end), At(1, 1, end), At(-1, 1, end)], c.Direction);
        }
    }

    // True when one way is free of each piece.
    public static bool IsFree(AxisCylinder tool, IReadOnlyList<Piece> pieces, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        if (pieces.Count == 0)
            return true;

        // Along the axis: the tool goes to smaller distances. The nearest face stops it.
        var (length, points) = (tool.To - tool.From, pieces.SelectMany(piece => piece.Points).ToList());
        var far = Math.Min(points.Min(tool.At), tool.From) - length;
        var ahead = tool with { From = far };
        double? stop = null;
        foreach (var piece in pieces)
        {
            if (ahead.Entered(piece.Points, piece.Normal) is var (_, _, high) && (stop is null || high > stop))
                stop = Math.Min(high, tool.From);
        }

        if (stop is null)
            return true;

        var (u, v) = Across(tool.Direction);
        foreach (var lift in new[] { 0, Math.Max(0, tool.From - stop.Value - CheckToolAccessQueryHandler.Touch) }.Distinct())
        {
            foreach (var (a, b) in Sides)
            {
                ct.ThrowIfCancellationRequested();
                var way = Unit(Plus(Times(u, a), Times(v, b)));
                var place = tool with { From = tool.From - lift, To = tool.To - lift };
                if (!pieces.Any(piece => Enters(place, way, piece)))
                    return true;
            }
        }

        return false;
    }

    // True when the piece comes into the space that the tool sweeps to the side: from its axis on, as wide as the tool.
    private static bool Enters(AxisCylinder tool, (double X, double Y, double Z) way, Piece piece)
    {
        var wide = Cross(tool.Direction, way);
        var origin = tool.Origin;
        double Along((double X, double Y, double Z) p) => Dot(Minus(p, origin), way);
        double Aside((double X, double Y, double Z) p) => Dot(Minus(p, origin), wide);
        IReadOnlyList<(double X, double Y, double Z)> points = piece.Points;
        foreach (var side in new Func<(double X, double Y, double Z), double>[]
            { p => tool.At(p) - tool.From, p => tool.To - tool.At(p), Along, p => tool.Radius - Aside(p), p => tool.Radius + Aside(p) })
        {
            points = AxisCylinder.Clip(points, side);
            if (points.Count == 0)
                return false;
        }

        return true;
    }

    // Two unit directions across the axis. The first is also across the axis of the coordinates that is farthest from the axis.
    private static ((double X, double Y, double Z) U, (double X, double Y, double Z) V) Across((double X, double Y, double Z) d)
    {
        var (x, y, z) = (Math.Abs(d.X), Math.Abs(d.Y), Math.Abs(d.Z));
        var u = Unit(Cross(d, x <= y && x <= z ? (1, 0, 0) : y <= z ? (0, 1, 0) : (0, 0, 1)));
        return (u, Cross(d, u));
    }

    private static (double X, double Y, double Z) Unit((double X, double Y, double Z) a) => Times(a, 1 / Length(a));

    private static double Length((double X, double Y, double Z) a) => Math.Sqrt(Dot(a, a));

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static (double X, double Y, double Z) Plus((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    private static (double X, double Y, double Z) Minus((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    private static (double X, double Y, double Z) Times((double X, double Y, double Z) a, double s) => (a.X * s, a.Y * s, a.Z * s);

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
}
