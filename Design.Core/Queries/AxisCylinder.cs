using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0264 item 2 and ADR-0305 items 3 and 4: a straight cylinder in space, for the head, the shank and the tool of a screw. Origin is a
// point of its axis, Direction has the length 1, and From and To are distances along the axis. A test clips a flat piece of a solid between
// the two ends and measures the distance of the clipped piece from the axis, in doubles with + - * / and sqrt only.
internal readonly record struct AxisCylinder(
    (double X, double Y, double Z) Origin, (double X, double Y, double Z) Direction, double From, double To, double Radius)
{
    public double At((double X, double Y, double Z) p)
        => ((p.X - Origin.X) * Direction.X) + ((p.Y - Origin.Y) * Direction.Y) + ((p.Z - Origin.Z) * Direction.Z);

    public (double X, double Y, double Z) Point(double at) => (Origin.X + (at * Direction.X), Origin.Y + (at * Direction.Y), Origin.Z + (at * Direction.Z));

    // Null when no point of the piece is in the cylinder. Nearest is the largest distance along the axis of a point in the cylinder. Low and
    // High are the ends of the part of the piece between the two ends of the cylinder: they can be beside the cylinder.
    public (double Nearest, double Low, double High)? Entered(IReadOnlyList<(double X, double Y, double Z)> piece, (double X, double Y, double Z) normal)
    {
        var axis = this;
        var points = Clip(Clip(piece, p => axis.At(p) - axis.From), p => axis.To - axis.At(p));
        if (points.Count == 0)
            return null;

        // The point of the clipped piece nearest to the axis, at each place along it: the vertices, the edges and the crossing of
        // the axis with the plane of the piece.
        double? best = null;
        void Take(double? distance, double at)
        {
            if (distance < axis.Radius && (best is null || at > best))
                best = at;
        }

        for (var i = 0; i < points.Count; i++)
        {
            var (a, b) = (points[i], points[(i + 1) % points.Count]);
            Take(Radial(a), At(a));
            var (s, at) = NearestOf(a, b);
            Take(s, at);
        }

        var d = (normal.X * Direction.X) + (normal.Y * Direction.Y) + (normal.Z * Direction.Z);
        if (d != 0)
        {
            var p0 = points[0];
            var t = ((normal.X * (p0.X - Origin.X)) + (normal.Y * (p0.Y - Origin.Y)) + (normal.Z * (p0.Z - Origin.Z))) / d;
            if (Contains(points, normal, Point(t)))
                Take(0, t);
        }

        return best is { } nearest ? (nearest, points.Min(At), points.Max(At)) : null;
    }

    // R-0111 (P0.512, TASK-1231): the least room, across the axis, between the piece and a cone about the axis with the radius Radius at From and
    // the radius end at To. It is below 0 when the piece goes into the cone, and null when no part of the piece is between the two ends. The room is
    // a convex function on the piece, and along a line of the cone it is linear, so its least value is on the axis or on an edge.
    public double? ConeRoom(IReadOnlyList<(double X, double Y, double Z)> piece, (double X, double Y, double Z) normal, double end)
    {
        var axis = this;
        var points = Clip(Clip(piece, p => axis.At(p) - axis.From), p => axis.To - axis.At(p));
        if (points.Count == 0)
            return null;
        var slope = (Radius - end) / (To - From);
        double Room(double distance, double at) => distance - axis.Radius + (slope * (at - axis.From));

        var least = double.PositiveInfinity;
        for (var i = 0; i < points.Count; i++)
        {
            var (a, b) = (points[i], points[(i + 1) % points.Count]);
            least = Math.Min(least, Room(Radial(a), At(a)));

            // The point of the edge with the least room: the distance from the axis is sqrt(h² + (c u)²), with u the way from the nearest point of
            // the line and c the part of the edge across the axis for one unit of u.
            var (length, along) = (Math.Sqrt(Squared(a, b)), At(b) - At(a));
            var across = Math.Sqrt(Math.Max(0, (length * length) - (along * along)));
            if (across <= Math.Abs(slope * along))
                continue;
            var foot = Foot(a, b, across);
            var h = Radial(Between(a, b, foot));
            var s = Math.Clamp(foot - (slope * along * h / (across * Math.Sqrt((across * across) - (slope * along * slope * along)))), 0, 1);
            var p = Between(a, b, s);
            least = Math.Min(least, Room(Radial(p), At(p)));
        }

        var d = (normal.X * Direction.X) + (normal.Y * Direction.Y) + (normal.Z * Direction.Z);
        if (d != 0)
        {
            var p0 = points[0];
            var t = ((normal.X * (p0.X - Origin.X)) + (normal.Y * (p0.Y - Origin.Y)) + (normal.Z * (p0.Z - Origin.Z))) / d;
            if (Contains(points, normal, Point(t)))
                least = Math.Min(least, Room(0, t));
        }

        return least;
    }

    private static double Squared((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((b.X - a.X) * (b.X - a.X)) + ((b.Y - a.Y) * (b.Y - a.Y)) + ((b.Z - a.Z) * (b.Z - a.Z));

    private static (double X, double Y, double Z) Between((double X, double Y, double Z) a, (double X, double Y, double Z) b, double s)
        => (a.X + (s * (b.X - a.X)), a.Y + (s * (b.Y - a.Y)), a.Z + (s * (b.Z - a.Z)));

    // The place on the line a b, from 0 at a to 1 at b, of its point nearest to the axis. It can be beside the edge.
    private double Foot((double X, double Y, double Z) a, (double X, double Y, double Z) b, double across)
    {
        var (ta, tb) = (At(a), At(b));
        var (ax, ay, az) = (a.X - Origin.X - (ta * Direction.X), a.Y - Origin.Y - (ta * Direction.Y), a.Z - Origin.Z - (ta * Direction.Z));
        var (bx, by, bz) = (b.X - Origin.X - (tb * Direction.X), b.Y - Origin.Y - (tb * Direction.Y), b.Z - Origin.Z - (tb * Direction.Z));
        return -((ax * (bx - ax)) + (ay * (by - ay)) + (az * (bz - az))) / (across * across);
    }

    // The distance of the point from the axis.
    private double Radial((double X, double Y, double Z) p)
    {
        var t = At(p);
        var (x, y, z) = (p.X - Origin.X - (t * Direction.X), p.Y - Origin.Y - (t * Direction.Y), p.Z - Origin.Z - (t * Direction.Z));
        return Math.Sqrt((x * x) + (y * y) + (z * z));
    }

    // The distance from the axis of the point of the edge a b nearest to it, and the place of that point along the axis.
    public (double Distance, double At) NearestOf((double X, double Y, double Z) a, (double X, double Y, double Z) b)
    {
        // The part of a and of b off the axis: the edge off the axis is a + s (b - a), with s from 0 to 1.
        var (ta, tb) = (At(a), At(b));
        var (ax, ay, az) = (a.X - Origin.X - (ta * Direction.X), a.Y - Origin.Y - (ta * Direction.Y), a.Z - Origin.Z - (ta * Direction.Z));
        var (bx, by, bz) = (b.X - Origin.X - (tb * Direction.X), b.Y - Origin.Y - (tb * Direction.Y), b.Z - Origin.Z - (tb * Direction.Z));
        var (ex, ey, ez) = (bx - ax, by - ay, bz - az);
        var ee = (ex * ex) + (ey * ey) + (ez * ez);
        var s = ee == 0 ? 0 : Math.Clamp(-((ax * ex) + (ay * ey) + (az * ez)) / ee, 0, 1);
        var (x, y, z) = (ax + (s * ex), ay + (s * ey), az + (s * ez));
        return (Math.Sqrt((x * x) + (y * y) + (z * z)), ta + (s * (tb - ta)));
    }

    // The convex polygon with the part where the side function is below 0 removed.
    public static List<(double X, double Y, double Z)> Clip(IReadOnlyList<(double X, double Y, double Z)> points, Func<(double X, double Y, double Z), double> side)
    {
        var kept = new List<(double X, double Y, double Z)>();
        for (var i = 0; i < points.Count; i++)
        {
            var (a, b) = (points[i], points[(i + 1) % points.Count]);
            var (sa, sb) = (side(a), side(b));
            if (sa >= 0)
                kept.Add(a);
            if ((sa >= 0) != (sb >= 0))
            {
                var u = sa / (sa - sb);
                kept.Add((a.X + (u * (b.X - a.X)), a.Y + (u * (b.Y - a.Y)), a.Z + (u * (b.Z - a.Z))));
            }
        }

        return kept;
    }

    // True when the point p of the plane of the convex polygon is in it or on its border. A polygon with no area holds no point: its edges decide.
    private static bool Contains(List<(double X, double Y, double Z)> points, (double X, double Y, double Z) normal, (double X, double Y, double Z) p)
    {
        var (positive, negative) = (false, false);
        for (var i = 0; i < points.Count; i++)
        {
            var (a, b) = (points[i], points[(i + 1) % points.Count]);
            var (ex, ey, ez) = (b.X - a.X, b.Y - a.Y, b.Z - a.Z);
            var (wx, wy, wz) = (p.X - a.X, p.Y - a.Y, p.Z - a.Z);
            var side = (((ey * wz) - (ez * wy)) * normal.X) + (((ez * wx) - (ex * wz)) * normal.Y) + (((ex * wy) - (ey * wx)) * normal.Z);
            positive |= side > 0;
            negative |= side < 0;
        }

        return positive != negative;
    }
}
