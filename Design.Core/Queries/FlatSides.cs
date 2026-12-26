using Design.Contracts.Fits;
using Design.Contracts.Sketch;
using Design.Kernel;
using Design.Values;
using Point = Design.Core.Queries.FlatGap.Point;

namespace Design.Core.Queries;

// ADR-0311 (row B7.5, TASK-0686): the flat sides of a shaft and of the pocket around it, for the function "lock-turn". A person taps one side of each, and
// the solids give the others. The section across the axis is one closed line of flat sides on each body, both convex and with the same number of sides.
internal sealed class FlatSides
{
    private const double Same = 1e-7;
    private const double Straight = 1e-9;

    private sealed record Side(FaceTag Tag, Point Normal, List<Point> Ends);

    private sealed record Loop(List<Side> Sides, bool IsShaft);

    private readonly List<Side> _shaft;

    private FlatSides(IReadOnlyList<(FaceTag A, FaceTag B, FaceTag OppositeA, FaceTag OppositeB)> pairs, List<Side> shaft) => (Pairs, _shaft) = (pairs, shaft);

    // One item for two opposite sides of each body. The first item has the two faces of the function.
    public IReadOnlyList<(FaceTag A, FaceTag B, FaceTag OppositeA, FaceTag OppositeB)> Pairs { get; }

    // Null when no axis, or more than one, gives such sides.
    public static FlatSides? Of(KernelSolid solidA, Func<FaceTag, bool> roundA, FlatGap.Face a, KernelSolid solidB, Func<FaceTag, bool> roundB, FlatGap.Face b)
    {
        var common = new FlatGap(a.Normal).Common(a, b);
        if (common.Count == 0)
            return null;
        FlatSides? found = null;
        var tried = new List<Point>();
        foreach (var group in solidA.Polygons.GroupBy(polygon => polygon.Tag).Where(group => !roundA(group.Key)))
        {
            var cross = a.Normal.Cross(FlatGap.Face.Of([.. group]).Normal);
            if (cross.Dot(cross) < Straight)
                continue;
            var axis = Point.Unit(cross);
            if (tried.Exists(other => Math.Abs(other.Dot(axis)) > 1 - Straight))
                continue;
            tried.Add(axis);
            if (At(axis) is not { } sides)
                continue;
            if (found is not null)
                return null;
            found = sides;
        }

        return found;

        // The section is in the middle of the length that the two faces have in common.
        FlatSides? At(Point axis)
        {
            var (lowA, highA) = Length(a, axis);
            var (lowB, highB) = Length(b, axis);
            var level = (Math.Max(lowA, lowB) + Math.Min(highA, highB)) / 2;
            return LoopOf(solidA, roundA, a.Tag, axis, level) is { } one && LoopOf(solidB, roundB, b.Tag, axis, level) is { } two && one.IsShaft != two.IsShaft
                && Match(one.Sides, two.Sides, a.Tag, b.Tag) is { } pairs ? new FlatSides(pairs, one.IsShaft ? one.Sides : two.Sides) : null;
        }
    }

    // True when no turn is free, wherever the shaft is: the shaft has two corners that are farther from each other than the widest pocket of the range. A shaft
    // that is nearly round, or a range that is too wide, stays without a word. "smaller" is how much a made shaft can be below its drawn width: the made shaft
    // then holds the drawn one at a smaller scale, and that one gives its corners.
    public bool Locks(IEnumerable<double> widestPockets, double smaller = 0)
    {
        var corners = _shaft.SelectMany(side => side.Ends).ToList();
        var longest = Math.Sqrt(corners.Max(one => corners.Max(two => two.Less(one).Dot(two.Less(one)))));
        var middle = new Point(corners.Average(at => at.X), corners.Average(at => at.Y), corners.Average(at => at.Z));
        var scale = 1 - (smaller / 2 / _shaft.Min(side => side.Normal.Dot(side.Ends[0].Less(middle))));
        return scale * longest > widestPockets.Min() + FitTable.OnLimit;
    }

    private static (double Low, double High) Length(FlatGap.Face face, Point axis)
    {
        var along = face.Pieces.SelectMany(piece => piece).Select(axis.Dot).ToList();
        return (along.Min(), along.Max());
    }

    // The closed line of flat sides that holds the face, or null.
    private static Loop? LoopOf(KernelSolid solid, Func<FaceTag, bool> round, FaceTag tag, Point axis, double level)
    {
        var cuts = new List<(KernelPolygon Polygon, Point From, Point To)>();
        foreach (var polygon in solid.Polygons)
        {
            var points = polygon.Vertices.Select(Point.Of).ToList();
            var ends = new List<Point>();
            for (var i = 0; i < points.Count; i++)
            {
                var (p, q) = (points[i], points[(i + 1) % points.Count]);
                var (above, next) = (axis.Dot(p) - level, axis.Dot(q) - level);
                if (above > 0 == next > 0)
                    continue;
                var part = above / (above - next);
                ends.Add(new Point(p.X + (part * (q.X - p.X)), p.Y + (part * (q.Y - p.Y)), p.Z + (part * (q.Z - p.Z))));
            }

            if (ends.Count == 2 && !Near(ends[0], ends[1]))
                cuts.Add((polygon, ends[0], ends[1]));
        }

        // Each end is on exactly one other piece, so the line is closed and has no branch.
        if (cuts.FindIndex(cut => cut.Polygon.Tag == tag) is var start && start < 0)
            return null;
        var line = new List<(KernelPolygon Polygon, Point From, Point To)> { cuts[start] };
        for (var at = cuts[start].To; !Near(at, cuts[start].From);)
        {
            var after = cuts.Where(cut => !ReferenceEquals(cut.Polygon, line[^1].Polygon) && (Near(cut.From, at) || Near(cut.To, at))).ToList();
            if (after.Count != 1 || line.Count > cuts.Count)
                return null;
            line.Add(after[0]);
            at = Near(after[0].From, at) ? after[0].To : after[0].From;
        }

        var sides = new List<Side>();
        foreach (var group in line.GroupBy(cut => cut.Polygon.Tag))
        {
            var normal = FlatGap.Face.Of([group.First().Polygon]).Normal;
            if (round(group.Key) || Math.Abs(normal.Dot(axis)) > Straight)
                return null;
            sides.Add(new Side(group.Key, normal, [.. group.SelectMany(cut => new[] { cut.From, cut.To })]));
        }

        var heights = sides.SelectMany(side => sides.SelectMany(other => other.Ends).Select(end => side.Normal.Dot(end.Less(side.Ends[0])))).ToList();
        return heights.Max() <= Same ? new Loop(sides, true) : heights.Min() >= -Same ? new Loop(sides, false) : null;
    }

    private static bool Near(Point a, Point b) => a.Less(b).Dot(a.Less(b)) < Same * Same;

    // Each side of A looks at one side of B, and has one opposite side.
    private static List<(FaceTag, FaceTag, FaceTag, FaceTag)>? Match(List<Side> a, List<Side> b, FaceTag tagA, FaceTag tagB)
    {
        if (a.Count != b.Count || a.Count < 4)
            return null;
        var pairs = new List<(FaceTag, FaceTag, FaceTag, FaceTag)>();
        var first = a.FindIndex(side => side.Tag == tagA);
        var seen = new HashSet<FaceTag>();
        foreach (var side in a.Skip(first).Concat(a.Take(first)))
        {
            if (!seen.Add(side.Tag))
                continue;
            if (Against(a, side) is not { } opposite || Against(b, side) is not { } own || Against(b, opposite) is not { } far || !seen.Add(opposite.Tag))
                return null;
            pairs.Add((side.Tag, own.Tag, opposite.Tag, far.Tag));
        }

        return pairs[0].Item2 == tagB ? pairs : null;
    }

    private static Side? Against(List<Side> sides, Side side)
        => sides.Where(other => 1 + other.Normal.Dot(side.Normal) < 1e-12).ToList() is [var one] ? one : null;
}
