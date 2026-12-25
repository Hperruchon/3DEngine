using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Exact;
using Design.Kernel;
using Design.Values;
using Direction = Design.Core.Exact.LengthTolerance.Direction;
using Place = (double S, double T);

namespace Design.Core.Queries;

// ADR-0302 (row B4.3, TASK-0663): the flat walls of a body. A flat wall is a pair of flat parallel faces with opposite normals. A circle whose
// diameter is the thickness fits on both faces, and there is only material between them behind the whole circle. The segment at the centre
// of the circle is a wall of CheckWallsAndGaps (ADR-0299 item 2), and its rule is asked, so the two queries agree on what a wall is.
// The search of the circle uses + - * / and Math.Sqrt on doubles; the segment and its rule are exact.
internal static class FlatWalls
{
    // Item 4: the greatest work of one search, as a count of tests of a point against an edge. A test took about 5 ns.
    internal const long WorkLimit = 100_000_000;

    // The faces of one plane as one flat face, because a person sees one face when two blocks are joined side by side.
    private sealed record Plane(FlatGap View, (double X, double Y, double Z) Normal, List<KernelPolygon> Polygons, List<(FlatGap.Point From, FlatGap.Point To)> Outline);

    // Two planes that can be a wall. Low and High are the box of the two outlines in the view of A, and Thickness is taken at its middle.
    private sealed record Pair(Plane A, Plane B, Place Low, Place High, double Thickness);

    public static WallRangeInfo Range(Guid body, KernelSolid solid, IReadOnlySet<FaceTag> round, long limit, CancellationToken ct)
    {
        var joined = solid.JoinedTiles(ct);
        var tree = new NearestPoints.Tree([.. joined.Polygons.Select(polygon => new NearestPoints.Piece(polygon.Vertices))]);
        var pieces = joined.Polygons.Select(polygon => polygon.Vertices.Select(FlatGap.Point.Of).ToList()).ToList();

        var work = new NearestPoints.WorkCount(limit);
        if (Pairs(Planes(solid, round, ct), work, ct) is not { } pairs)
            return new WallRangeInfo(body, null, null, false);
        var (thinnest, thin) = First(pairs.OrderBy(pair => pair.Thickness), pieces, tree, new NearestPoints.WorkCount(limit), ct);
        var (thickest, thick) = First(pairs.OrderByDescending(pair => pair.Thickness), pieces, tree, new NearestPoints.WorkCount(limit), ct);
        return new WallRangeInfo(body, thinnest, thickest, thin && thick);
    }

    // Item 2: the flat faces. The design says which face is round, because a cut can leave one flat facet of a round face.
    private static List<Plane> Planes(KernelSolid solid, IReadOnlySet<FaceTag> round, CancellationToken ct)
    {
        var flat = solid.Polygons.Select(polygon => polygon.Tag).Distinct().Where(tag => !round.Contains(tag) && !MeasureTarget.IsCurved(solid, tag)).ToHashSet();
        var planes = new List<Plane>();
        var known = new Dictionary<PlaneR, Plane>();
        foreach (var polygon in solid.Polygons.Where(polygon => flat.Contains(polygon.Tag)))
        {
            ct.ThrowIfCancellationRequested();
            if (!known.TryGetValue(polygon.Plane, out var plane))
            {
                var normal = polygon.Plane.Normal.ToDoubles();
                plane = planes.FirstOrDefault(other => LengthTolerance.Parallel(other.Normal, normal) == Direction.Same
                    && polygon.Vertices.All(vertex => Math.Abs(Height(other, vertex) - Height(other, other.Polygons[0].Vertices[0])) <= FitTable.OnLimit));
                if (plane is null)
                    planes.Add(plane = new Plane(new FlatGap(FlatGap.Point.Unit(FlatGap.Point.Of(polygon.Plane.Normal))), normal, [], []));
                known.Add(polygon.Plane, plane);
            }

            plane.Polygons.Add(polygon);
        }

        // The outline of a plane: each edge that does not have the plane on its two sides.
        var brep = Brep.Of(solid);
        var of = brep.Faces.Select(face => flat.Contains(face.Tag) ? known[face.Plane] : null).ToList();
        foreach (var edge in brep.Edges)
        {
            foreach (var plane in edge.Faces.Select(face => of[face]).OfType<Plane>().Distinct())
            {
                if (edge.Faces.Count < 2 || edge.Faces.Any(face => of[face] != plane))
                    plane.Outline.Add((FlatGap.Point.Of(brep.Vertices[edge.From]), FlatGap.Point.Of(brep.Vertices[edge.To])));
            }
        }

        return planes;
    }

    private static double Height(Plane plane, Vector3R point) => plane.View.Seen(FlatGap.Point.Of(point)).Height;

    // The pairs of opposite parallel planes whose outlines leave room for the circle. Null when the work passes its limit.
    private static List<Pair>? Pairs(List<Plane> planes, NearestPoints.WorkCount work, CancellationToken ct)
    {
        var pairs = new List<Pair>();
        for (var i = 0; i < planes.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            for (var j = i + 1; j < planes.Count; j++)
            {
                var (a, b) = (planes[i], planes[j]);
                if (work.Add(1))
                    return null;
                if (LengthTolerance.Parallel(a.Normal, b.Normal) != Direction.Opposite)
                    continue;
                if (work.Add(a.Outline.Count + b.Outline.Count))
                    return null;
                var (lowA, highA) = Box(a.Outline.Select(edge => a.View.Seen(edge.From).At));
                var (lowB, highB) = Box(b.Outline.Select(edge => a.View.Seen(edge.From).At));
                var (low, high) = ((S: Math.Max(lowA.S, lowB.S), T: Math.Max(lowA.T, lowB.T)), (S: Math.Min(highA.S, highB.S), T: Math.Min(highA.T, highB.T)));
                var thickness = Height(a, a.Polygons[0].Vertices[0]) - a.View.Height(FlatGap.Face.Of(b.Polygons), ((low.S + high.S) / 2, (low.T + high.T) / 2));

                // Two faces that touch, with at most the global length value between them, are no wall.
                if (thickness > LengthTolerance.Length && Math.Min(high.S - low.S, high.T - low.T) >= 2 * Radius(thickness))
                    pairs.Add(new Pair(a, b, low, high, thickness));
            }
        }

        return pairs;
    }

    private static (Place Low, Place High) Box(IEnumerable<Place> places)
        => places.Aggregate((Low: (S: double.MaxValue, T: double.MaxValue), High: (S: double.MinValue, T: double.MinValue)),
            (box, at) => ((Math.Min(box.Low.S, at.S), Math.Min(box.Low.T, at.T)), (Math.Max(box.High.S, at.S), Math.Max(box.High.T, at.T))));

    // The radius of the circle. A bar as wide as it is thick keeps its wall with the rounding of a turn.
    private static double Radius(double thickness) => (thickness / 2) - FitTable.OnLimit;

    // The first pair that is a wall. The answer is complete when each pair before it is known to be no wall.
    private static (FlatWall? Wall, bool Complete) First(IEnumerable<Pair> pairs, List<List<FlatGap.Point>> pieces, NearestPoints.Tree tree, NearestPoints.WorkCount work, CancellationToken ct)
    {
        var complete = true;
        foreach (var pair in pairs)
        {
            var centre = Centre(pair, pieces, work, ct);
            if (work.Over)
                return (null, false);
            if (centre is not { } at)
                continue;
            if (Segment(pair, at, tree) is { } wall)
                return (wall, complete);
            complete = false;
        }

        return (null, complete);
    }

    // Item 3: the centre of a circle that fits, or null. The clearance of a place is its distance to the nearest edge that the circle must not
    // cross, and it is below zero out of the region. It changes by at most the length of a move, so a cell whose middle has the clearance c
    // holds no centre when c plus half its diagonal is below the radius. Another cell is cut in two; the greatest clearance goes first.
    private static Place? Centre(Pair pair, List<List<FlatGap.Point>> pieces, NearestPoints.WorkCount work, CancellationToken ct)
    {
        var radius = Radius(pair.Thickness);
        var view = pair.A.View;
        List<(Place From, Place To)> outlineA = [.. pair.A.Outline.Select(edge => (view.Seen(edge.From).At, view.Seen(edge.To).At))];
        List<(Place From, Place To)> outlineB = [.. pair.B.Outline.Select(edge => (view.Seen(edge.From).At, view.Seen(edge.To).At))];
        var between = Between(pair, pieces, work);
        var edges = outlineA.Count + outlineB.Count + between.Sum(area => area.Count);

        double Clearance(Place at)
        {
            work.Add(edges);
            var clearance = Math.Min(Inside(outlineA, at), Inside(outlineB, at));
            foreach (var area in between)
                clearance = Math.Min(clearance, -Inside(area, at));
            return clearance;
        }

        var cells = new PriorityQueue<(Place Middle, double HalfS, double HalfT, double Clearance), (double Clearance, long Order)>();
        long made = 0;
        void Add(Place middle, double halfS, double halfT)
        {
            var clearance = Clearance(middle);
            if (clearance + Math.Sqrt((halfS * halfS) + (halfT * halfT)) >= radius)
                cells.Enqueue((middle, halfS, halfT, clearance), (-clearance, made++));
        }

        Add(((pair.Low.S + pair.High.S) / 2, (pair.Low.T + pair.High.T) / 2),
            Math.Max(0, ((pair.High.S - pair.Low.S) / 2) - radius), Math.Max(0, ((pair.High.T - pair.Low.T) / 2) - radius));
        while (!work.Over && cells.TryDequeue(out var cell, out _))
        {
            ct.ThrowIfCancellationRequested();
            if (cell.Clearance >= radius)
                return cell.Middle;
            var (s, t) = cell.HalfS >= cell.HalfT ? (cell.HalfS / 2, 0.0) : (0.0, cell.HalfT / 2);

            // A cell smaller than the rounding of the radius holds no better place.
            if (s + t < FitTable.OnLimit / 4)
                continue;
            foreach (var sign in new[] { -1, 1 })
                Add((cell.Middle.S + (sign * s), cell.Middle.T + (sign * t)), s > 0 ? s : cell.HalfS, t > 0 ? t : cell.HalfT);
        }

        return null;
    }

    // The parts of the boundary of the body between the two planes, as the view shows them: there is a hollow in front of each one or behind it.
    // A face along the view has no area there, and the faces at its ends have one.
    private static List<List<(Place From, Place To)>> Between(Pair pair, List<List<FlatGap.Point>> pieces, NearestPoints.WorkCount work)
    {
        var top = Height(pair.A, pair.A.Polygons[0].Vertices[0]) - FitTable.OnLimit;
        var bottom = top - pair.Thickness + (2 * FitTable.OnLimit);
        var areas = new List<List<(Place From, Place To)>>();
        foreach (var piece in pieces)
        {
            work.Add(piece.Count);
            var seen = Under(Under([.. piece.Select(pair.A.View.Seen)], top, 1), -bottom, -1).Select(point => point.At).ToList();
            if (seen.Count < 3)
                continue;
            var (low, high) = Box(seen);
            var area = Enumerable.Range(1, seen.Count - 2).Sum(i => ((seen[i].S - seen[0].S) * (seen[i + 1].T - seen[0].T)) - ((seen[i].T - seen[0].T) * (seen[i + 1].S - seen[0].S)));
            if (Math.Abs(area) > FitTable.OnLimit && low.S < pair.High.S && pair.Low.S < high.S && low.T < pair.High.T && pair.Low.T < high.T)
                areas.Add([.. seen.Select((from, i) => (from, seen[(i + 1) % seen.Count]))]);
        }

        return areas;
    }

    // The part of a convex piece whose height, times the sign, is at most a value.
    private static List<(Place At, double Height)> Under(List<(Place At, double Height)> piece, double most, int sign)
    {
        var kept = new List<(Place At, double Height)>();
        for (var i = 0; i < piece.Count; i++)
        {
            var (p, q) = (piece[i], piece[(i + 1) % piece.Count]);
            var (overP, overQ) = ((sign * p.Height) - most, (sign * q.Height) - most);
            if (overP <= 0)
                kept.Add(p);
            if ((overP < 0 && overQ > 0) || (overP > 0 && overQ < 0))
            {
                var part = overP / (overP - overQ);
                kept.Add(((p.At.S + ((q.At.S - p.At.S) * part), p.At.T + ((q.At.T - p.At.T) * part)), p.Height + ((q.Height - p.Height) * part)));
            }
        }

        return kept;
    }

    // The distance of a place to the nearest edge of an area: above zero inside the area, below zero out of it.
    private static double Inside(List<(Place From, Place To)> edges, Place at)
    {
        var (least, inside) = (double.MaxValue, false);
        foreach (var (from, to) in edges)
        {
            var (ds, dt) = (to.S - from.S, to.T - from.T);
            var length = (ds * ds) + (dt * dt);
            var along = length == 0 ? 0 : Math.Min(1, Math.Max(0, (((at.S - from.S) * ds) + ((at.T - from.T) * dt)) / length));
            var (s, t) = (from.S + (along * ds) - at.S, from.T + (along * dt) - at.T);
            least = Math.Min(least, (s * s) + (t * t));
            if (from.T > at.T != to.T > at.T && at.S < from.S + (ds * (at.T - from.T) / dt))
                inside = !inside;
        }

        return inside ? Math.Sqrt(least) : -Math.Sqrt(least);
    }

    // The segment at the centre of the circle, from plane to plane along the exact normal of the first face. Null when the rule of
    // CheckWallsAndGaps does not take it.
    private static FlatWall? Segment(Pair pair, Place at, NearestPoints.Tree tree)
    {
        var view = pair.A.View;
        KernelPolygon? At(Plane plane) => plane.Polygons.FirstOrDefault(polygon => FlatGap.Within([Turned([.. polygon.Vertices.Select(vertex => view.Seen(FlatGap.Point.Of(vertex)).At)])], at));
        if (At(pair.A) is not { } faceA || At(pair.B) is not { } faceB)
            return null;
        var (nA, nB) = (faceA.Plane.Normal, faceB.Plane.Normal);

        // The point of the plane s, t of the view: each axis of the space gives one part of the two directions of the view.
        double Part(FlatGap.Point axis) => (view.Seen(axis).At.S * at.S) + (view.Seen(axis).At.T * at.T);
        var near = Vector3R.FromDoubles(Part(new(1, 0, 0)), Part(new(0, 1, 0)), Part(new(0, 0, 1)));
        var a = near + (nA * ((faceA.Vertices[0] - near).Dot(nA) / nA.Dot(nA)));
        var b = a + (nA * ((faceB.Vertices[0] - a).Dot(nB) / nA.Dot(nB)));

        var work = new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit);
        if (!CheckWallsAndGapsQueryHandler.IsWall(tree, nA, nB, a, b, work) || work.Over)
            return null;
        static DatumPoint Point(Vector3R point)
        {
            var (x, y, z) = point.ToDoubles();
            return new DatumPoint(x, y, z);
        }

        static DatumReference Name(FaceTag tag) => new(tag.Feature, tag.Element, tag.Item);
        return new FlatWall(Math.Sqrt((b - a).Dot(b - a).ToDouble()), Point(a), Point(b), Name(faceA.Tag), Name(faceB.Tag));
    }

    // A convex area counter-clockwise, as FlatGap.Within reads it. The view shows the second face from behind.
    private static List<Place> Turned(List<Place> area)
    {
        var sum = Enumerable.Range(0, area.Count).Sum(i => (area[i].S * area[(i + 1) % area.Count].T) - (area[i].T * area[(i + 1) % area.Count].S));
        if (sum < 0)
            area.Reverse();
        return area;
    }
}
