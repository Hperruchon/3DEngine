using Design.Kernel;
using Design.Values;
using Point = Design.Core.Queries.FlatGap.Point;

namespace Design.Core.Queries;

// ADR-0299 item 6.2 (TASK-1650): a space that holds the true surface over one facet of a round face. The true surface is at most `reach` from the
// facet, and it stops at each flat face that meets a whole edge of the facet and that turns away from it. So the round side of a pin does not go
// past the flat end of the pin, and a round corner does not go past the flat side beside it.
internal sealed class TrueRoundSpace
{
    private const double Touch = 1e-6;

    // A direction, with the length that counts along it and the length that counts against it.
    public readonly record struct Way(Point Along, double Ahead, double Behind);

    private readonly List<(Point Normal, double Limit)> _walls = [];

    public TrueRoundSpace(KernelPolygon facet, double reach, IReadOnlyList<FlatGap.Face> flats)
    {
        var face = FlatGap.Face.Of([facet]);
        var corners = face.Pieces[0];
        var height = face.Normal.Dot(corners[0]);
        _walls.Add((face.Normal, height + reach));
        _walls.Add((-face.Normal, reach - height));
        for (var i = 0; i < corners.Count; i++)
        {
            var (from, to) = (corners[i], corners[(i + 1) % corners.Count]);
            var side = to.Less(from).Cross(face.Normal);
            if (side.Dot(side) > Touch * Touch)
                Add(Point.Unit(side), from, reach);
        }

        // A flat face that turns away from the facet: each one is behind the plane of the other. An overlap of the last digits is a touch.
        var beside = flats.Where(wall => corners.All(corner => Above(wall, corner) <= Touch) && corners.Any(corner => Above(wall, corner) < -Touch) && wall.Pieces[0].All(corner => Above(face, corner) <= Touch))
            .ToList();
        for (var i = 0; i < corners.Count; i++)
        {
            var (from, to) = (corners[i], corners[(i + 1) % corners.Count]);
            // Only a polygon whose plane has the edge covers it. A face of the same name can be on another parallel plane.
            var onEdge = beside.Where(wall => Above(wall, from) >= -Touch && Above(wall, to) >= -Touch).ToList();
            foreach (var wall in onEdge)
            {
                // The drawing can cut one flat face in more than one polygon.
                var parts = onEdge.Where(other => other.Tag == wall.Tag && other.Normal.Dot(wall.Normal) > 1 - 1e-12).Select(other => Within(other, from, to));
                if (Covers(parts, to.Less(from)))
                    Add(wall.Normal, wall.Pieces[0][0], -FitTable.OnLimit);
            }
        }
    }

    // True when a flat piece can be nearer to the true surface than a length along a direction, or than a second length behind it.
    public bool Meets(IEnumerable<Vector3R> piece, Way way)
    {
        List<Point> area = [.. piece.Select(Point.Of)];
        foreach (var (normal, limit) in _walls)
        {
            var toward = normal.Dot(way.Along);
            var more = toward > 0 ? way.Ahead * toward : -way.Behind * toward;
            var heights = area.Select(at => at.Dot(normal) - limit - more).ToList();
            if (heights.Exists(double.IsNaN))
                return true;
            List<Point> kept = [];
            for (var i = 0; i < area.Count; i++)
            {
                var next = (i + 1) % area.Count;
                if (heights[i] <= 0)
                    kept.Add(area[i]);
                if (heights[i] <= 0 != heights[next] <= 0)
                {
                    var part = heights[i] / (heights[i] - heights[next]);
                    var (a, along) = (area[i], area[next].Less(area[i]));
                    kept.Add(new(a.X + (part * along.X), a.Y + (part * along.Y), a.Z + (part * along.Z)));
                }
            }

            if (kept.Count == 0)
                return false;
            area = kept;
        }

        return true;
    }

    private void Add(Point normal, Point on, double more) => _walls.Add((normal, normal.Dot(on) + more));

    private static double Above(FlatGap.Face face, Point at) => at.Less(face.Pieces[0][0]).Dot(face.Normal);

    // The part of an edge, from 0 to 1, that is on a flat polygon of its plane.
    private static (double Low, double High) Within(FlatGap.Face face, Point from, Point to)
    {
        var (low, high, corners) = (0.0, 1.0, face.Pieces[0]);
        for (var i = 0; i < corners.Count; i++)
        {
            var side = corners[(i + 1) % corners.Count].Less(corners[i]).Cross(face.Normal);

            // An edge of the last digits has no direction.
            if (side.Dot(side) <= Touch * Touch)
                continue;
            var (a, b) = (from.Less(corners[i]).Dot(Point.Unit(side)) - Touch, to.Less(corners[i]).Dot(Point.Unit(side)) - Touch);
            if (a > 0 && b > 0)
                return (0, 0);
            if (a > 0)
                low = Math.Max(low, a / (a - b));
            else if (b > 0)
                high = Math.Min(high, a / (a - b));
        }

        return (low, high);
    }

    private static bool Covers(IEnumerable<(double Low, double High)> parts, Point edge)
    {
        var (to, small) = (0.0, 2 * Touch / Math.Sqrt(edge.Dot(edge)));
        foreach (var (low, high) in parts.Where(part => part.High > part.Low).OrderBy(part => part.Low))
        {
            if (low > to + small)
                return false;
            to = Math.Max(to, high);
        }

        return to >= 1 - small;
    }
}
