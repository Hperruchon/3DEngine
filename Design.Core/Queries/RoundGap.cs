using Design.Core.Drawing;
using Design.Core.Exact;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0299 item 8 (row B1.3, TASK-0661): one round face of a solid with the curve of its step. The radius is the radius of the record, and
// the facets only prove that the face is on this curve. The view looks along the axis, so its two coordinates are across the axis.
internal sealed class RoundFace
{
    // The facets of a full turn are at cos(pi/64) = 0.99880 of the radius.
    private const double LeastFacet = 0.9975;

    private readonly double _base, _length;

    private RoundFace(FaceTag tag, SideCurve curve, FlatGap view, IReadOnlyList<KernelPolygon> polygons)
    {
        (Tag, Curve, View, Radius) = (tag, curve, view, curve.Radius.ToDouble());
        (Centre, _base) = view.Seen(FlatGap.Point.Of(curve.Base));
        _length = Math.Sqrt(curve.Axis.Dot(curve.Axis).ToDouble());
        Pieces = [.. polygons.Select(polygon => (IReadOnlyList<FlatGap.Point>)[.. polygon.Vertices.Select(FlatGap.Point.Of)])];
        var heights = Pieces.SelectMany(piece => piece).Select(point => view.Seen(point).Height).ToList();
        (Low, High) = (heights.Min(), heights.Max());
    }

    public FaceTag Tag { get; }

    public SideCurve Curve { get; }

    public FlatGap View { get; }

    public double Radius { get; }

    public (double S, double T) Centre { get; }

    public IReadOnlyList<IReadOnlyList<FlatGap.Point>> Pieces { get; }

    // The two ends of the face along its axis.
    public double Low { get; }

    public double High { get; }

    // True when the face turns toward its axis.
    public bool Hole { get; private set; }

    // The distance of the facets from the axis, at the base of the curve.
    public double Facet { get; private set; }

    // The face, or null when it has no known radius: no cylinder and no cone in the design, or a facet that is not on the curve of the
    // record. A union of a body with its copy gives one name to two walls, and the record then holds one of them only.
    public static RoundFace? Of(KernelSolid solid, FaceTag tag, SideCurve? curve)
    {
        var polygons = solid.Polygons.Where(polygon => polygon.Tag == tag).ToList();
        if (curve is null || curve.Kind == SideCurveKind.Sphere || curve.Axis.IsZero || polygons.Count == 0)
            return null;

        var face = new RoundFace(tag, curve, new FlatGap(FlatGap.Point.Unit(FlatGap.Point.Of(curve.Axis))), polygons);
        var most = double.NegativeInfinity;
        for (var i = 0; i < polygons.Count; i++)
        {
            var ((ns, nt), nh) = face.View.Seen(FlatGap.Point.Unit(FlatGap.Point.Of(polygons[i].Plane.Normal)));
            var across = Math.Sqrt((ns * ns) + (nt * nt));
            if (across < 1e-9)
                return null;
            var ((s, t), height) = face.View.Seen(face.Pieces[i][0]);
            var distance = ((ns * (s - face.Centre.S)) + (nt * (t - face.Centre.T)) + (nh * (height - face._base))) / across;
            if (i == 0)
                (face.Hole, face.Facet) = (distance < 0, Math.Abs(distance));

            // Each facet is at one distance from the axis, and it leans as the curve does.
            var lean = (distance < 0 ? -nh : nh) / across * face._length;
            if (distance < 0 != face.Hole || Math.Abs(Math.Abs(distance) - face.Facet) > FitTable.OnLimit
                || Math.Abs(lean - (curve.Kind == SideCurveKind.Cone ? face.Facet : 0)) > FitTable.OnLimit)
                return null;
            foreach (var point in face.Pieces[i])
            {
                var (at, h) = face.View.Seen(point);
                var past = Length(at, face.Centre) - face.RadiusAt((h - face._base) / face._length);
                if (past > FitTable.OnLimit)
                    return null;
                most = Math.Max(most, past);
            }
        }

        return most >= -FitTable.OnLimit && face.Facet <= face.Radius && face.Facet >= LeastFacet * face.Radius ? face : null;
    }

    // The radius at a part of the axis, from 0 at the base to 1 at the other end.
    private double RadiusAt(double part) => Curve.Kind == SideCurveKind.Cone ? Radius * (1 - part) : Radius;

    // The axis of this face in the view of another one: its place across the view and the radius there, at a height of that view. Null when
    // the axis goes across the view.
    public ((double S, double T) At, double Radius)? Seen(FlatGap view, double height)
    {
        var ((bs, bt), bh) = view.Seen(FlatGap.Point.Of(Curve.Base));
        var ((ds, dt), dh) = view.Seen(FlatGap.Point.Of(Curve.Axis));
        if (Math.Abs(dh) < 0.9 * _length)
            return null;
        var part = (height - bh) / dh;
        return ((bs + (ds * part), bt + (dt * part)), RadiusAt(part));
    }

    // True when the face goes all the way round at a height of a view: the lines where its pieces cross this height close on themselves.
    public bool WholeAt(FlatGap view, double height)
    {
        var ends = new List<(double S, double T)>();
        foreach (var piece in Pieces)
        {
            var seen = piece.Select(view.Seen).ToList();
            for (var i = 0; i < seen.Count; i++)
            {
                var (p, q) = (seen[i], seen[(i + 1) % seen.Count]);
                if (p.Height < height == q.Height < height)
                    continue;
                var part = (height - p.Height) / (q.Height - p.Height);
                ends.Add((p.At.S + ((q.At.S - p.At.S) * part), p.At.T + ((q.At.T - p.At.T) * part)));
            }
        }

        return ends.Count > 0 && ends.All(end => ends.Count(other => Length(end, other) <= FitTable.OnLimit) % 2 == 0);
    }

    // True when this face goes all the way round at a height of its own. An arc of a sketch never does, so its tool was not a whole circle.
    public bool IsWhole()
    {
        var levels = Pieces.SelectMany(piece => piece).Select(point => View.Seen(point).Height).Distinct().Order().ToList();
        return levels.Zip(levels.Skip(1)).Any(pair => pair.Second - pair.First > 2 * FitTable.OnLimit && WholeAt(View, (pair.First + pair.Second) / 2));
    }

    // True when the axis of this face is on the axis of another one, at the two ends of this face.
    public bool InLine(RoundFace axis)
    {
        var heights = Pieces.SelectMany(piece => piece).Select(point => axis.View.Seen(point).Height).ToList();
        return new[] { heights.Min(), heights.Max() }.All(height => Seen(axis.View, height) is { } seen && Length(seen.At, axis.Centre) <= FitTable.OnLimit);
    }

    internal static double Length((double S, double T) a, (double S, double T) b) => Math.Sqrt(((a.S - b.S) * (a.S - b.S)) + ((a.T - b.T) * (a.T - b.T)));
}

// ADR-0299 item 8: a hole and the shaft in it, with their true radii, on one axis.
internal sealed class RoundGap
{
    private readonly Side _hole, _shaft;
    private readonly Dictionary<(double, bool), bool> _nearer = [];

    private RoundGap(RoundFace hole, RoundFace shaft, Shape holeBody, Shape shaftBody)
    {
        (Hole, Shaft) = (hole, shaft);
        Size = (hole.Curve.Radius * 2).ToDouble();
        Total = ((hole.Curve.Radius - shaft.Curve.Radius) * 2).ToDouble();
        _hole = new Side(holeBody.Solid, holeBody.Curves, hole, holeBody.IsClean);
        _shaft = new Side(shaftBody.Solid, shaftBody.Curves, hole, shaftBody.IsClean);
        Clean = holeBody.IsClean(hole.Tag);
    }

    // A body with the round faces of its design. Meets holds, for each wall of a hole on the axis, the steps that can hide a part behind its
    // facets. A wall that is not in Meets was not looked at, so it is not clean.
    internal sealed record Shape(KernelSolid Solid, IReadOnlyDictionary<FaceTag, SideCurve> Curves, IReadOnlyDictionary<FaceTag, List<HiddenParts.Meet>> Meets)
    {
        public bool IsClean(FaceTag tag) => Meets.TryGetValue(tag, out var meets) && meets.All(Clear);
    }

    // True when a step puts nothing inside the true circle of the wall, at the heights that the wall has at this step.
    private static bool Clear(HiddenParts.Meet meet)
        => meet.Own is not null && meet.Other is not null && RoundFace.Of(meet.Own, meet.Tag, meet.Wall) is { } own
            && new Side(meet.Other, meet.OtherCurves, own, null).Parts.All(part =>
                part.Across || !Common(part, own.Low, own.High, out var low, out var high) || part.Span(low, high).Low >= own.Radius - FitTable.OnLimit);

    public RoundFace Hole { get; }

    public RoundFace Shaft { get; }

    // The diameter of the hole, and this diameter less the diameter of the shaft.
    public double Size { get; }

    public double Total { get; }

    // True when no step can hide a part between the facets of the hole and its true circle.
    public bool Clean { get; }

    // The gaps of the same two bodies that have their own function, this one too.
    public IReadOnlyList<RoundGap> Group { get; set; } = [];

    // The gap of two round faces, or the reason that there is none, with the distance of the two axes when they are not in line.
    public static (RoundGap? Gap, string? Reason, double? AxisDistance) Between(RoundFace? a, Shape bodyA, RoundFace? b, Shape bodyB)
    {
        if (a is not { Curve.Kind: SideCurveKind.Cylinder } || b is not { Curve.Kind: SideCurveKind.Cylinder })
            return (null, FitReason.NoRadius, null);
        if (a.Hole == b.Hole)
            return (null, FitReason.NotASlot, null);
        var (hole, shaft) = a.Hole ? (a, b) : (b, a);
        var view = hole.View;
        if (shaft.Seen(view, hole.Low) is null)
            return (null, FitReason.NotInLine, null);

        // The common length of the two faces, and the distance of the axes at its two ends.
        var heights = shaft.Pieces.SelectMany(piece => piece).Select(point => view.Seen(point).Height).ToList();
        var (low, high) = (Math.Max(hole.Low, heights.Min()), Math.Min(hole.High, heights.Max()));
        if (high - low <= FitTable.OnLimit)
            return (null, FitReason.NotFacing, null);
        var distance = new[] { low, high }.Max(height => RoundFace.Length(shaft.Seen(view, height)!.Value.At, hole.Centre));
        if (distance > FitTable.OnLimit)
            return (null, FitReason.NotInLine, distance);

        // A part of a turn holds nothing on its open side, so the two diameters are no gap there.
        heights.AddRange(hole.Pieces.SelectMany(piece => piece).Select(point => view.Seen(point).Height));
        var levels = heights.Where(height => height > low && height < high).Append(low).Append(high).Order().ToList();
        var whole = levels.Zip(levels.Skip(1)).Any(pair => pair.Second - pair.First > 2 * FitTable.OnLimit
            && hole.WholeAt(view, (pair.First + pair.Second) / 2) && shaft.WholeAt(view, (pair.First + pair.Second) / 2));
        return whole ? (new RoundGap(hole, shaft, a.Hole ? bodyA : bodyB, a.Hole ? bodyB : bodyA), null, null) : (null, FitReason.NotWhole, null);
    }

    // True when a curve of a body is on the axis of this gap, so that its true radius is in the test of Nearer.
    public bool OnAxis(KernelSolid solid, FaceTag tag) => (ReferenceEquals(solid, _hole.Solid) ? _hole : _shaft).Coaxial.ContainsKey(tag);

    // True when a polygon of the overlap of the two bodies is only between the facets of the wall of a hole and its true circle, where the hole
    // has no material, or when it is between the two circles of this function, whose fault it is then. The place decides and not the name of
    // the face, because the side of a keyway can also be there.
    public bool Holds(KernelPolygon polygon)
    {
        var part = new Part(polygon, Hole, null, 0);
        bool In(Wall wall, double radius) => wall.Has(part.Low, part.High) && part.All.Low >= wall.Face.Facet - FitTable.OnLimit && part.All.High <= radius + FitTable.OnLimit;
        return _hole.Walls.Concat(_shaft.Walls).Any(wall => In(wall, wall.Face.Radius))
            || (Shaft.Radius > Hole.Radius && new Wall(Shaft, Hole).Has(part.Low, part.High) && _hole.Walls.Any(wall => wall.Face.Tag == Hole.Tag && In(wall, Shaft.Radius)));
    }

    // True when two drawn pieces are near, and their true distance is more than a contact, or it is the gap of this function. The distances of the two whole
    // pieces from the axis decide, with the true circles. A nearest drawn point decides nothing: the true contact can be at another point of the
    // pieces.
    public bool Explains(KernelPolygon onHole, KernelPolygon onShaft)
    {
        static (double Low, double High) Real(Side side, Part part) => side.Real(part, part.All, part.Low, part.High);
        var (p, q, least) = (_shaft.PartOf(onShaft), _hole.PartOf(onHole), LengthTolerance.Length + (2 * FitTable.OnLimit));
        var (shaft, hole) = (Real(_shaft, p), Real(_hole, q));
        if (Far(shaft, hole, least))
            return true;
        if (!Clean || shaft.High > Shaft.Radius + FitTable.OnLimit || hole.Low < Hole.Radius - FitTable.OnLimit)
            return false;

        // This function says nothing of the heights where its wall is not whole. There the piece of the hole must be far from the shaft.
        var (one, other) = (Math.Max(p.Low, q.Low), Math.Min(p.High, q.High));
        return _hole.Walls.Where(wall => wall.Face.Tag == Hole.Tag).Any(wall => wall.Without(Math.Min(one, other), Math.Max(one, other), LengthTolerance.Length)
            .All(open => Far(shaft, q.Span(Math.Clamp(open.Low, q.Low, q.High), Math.Clamp(open.High, q.Low, q.High)), least)));
    }

    // True when a solid is the body of the hole.
    public bool IsHole(KernelSolid solid) => ReferenceEquals(solid, _hole.Solid);

    // True when, away from the axis, another place of the two bodies has a smaller gap than a length, or when this is not proved. With
    // "anywhere" each two places count, in each direction: two points are at least as far as the difference of their distances from the axis.
    public bool Nearer(double length, bool anywhere, NearestPoints.WorkCount work, CancellationToken ct)
    {
        if (!_nearer.TryGetValue((length, anywhere), out var nearer))
            _nearer[(length, anywhere)] = nearer = Search(length, anywhere, work, ct);
        return nearer;
    }

    private bool Search(double length, bool anywhere, NearestPoints.WorkCount work, CancellationToken ct)
    {
        // Another hole of the same bodies whose own function has a gap of this length or more.
        var proved = Group.Where(other => other != this && other.Clean && other.Total / 2 >= length - FitTable.OnLimit).ToList();
        foreach (var p in _shaft.Parts)
        {
            ct.ThrowIfCancellationRequested();
            foreach (var q in _hole.Parts)
            {
                if (Far(_shaft.Real(p, p.All, p.Low, p.High), _hole.Real(q, q.All, q.Low, q.High), length)
                    || proved.Any(other => (p.Tag, q.Tag) == (other.Shaft.Tag, other.Hole.Tag) || (p.Tag, q.Tag) == (other.Hole.Tag, other.Shaft.Tag)))
                    continue;
                if (!anywhere)
                {
                    if (p.Across || q.Across || (Clean && (p.Tag, q.Tag) == (Shaft.Tag, Hole.Tag)) || !Common(p, q.Low, q.High, out var low, out var high)
                        || Far(_shaft.Real(p, p.Span(low, high), low, high), _hole.Real(q, q.Span(low, high), low, high), length))
                        continue;
                }

                // The two radii do not say if the places are on the same side of the axis, so the distance in space decides.
                var reach = Rational.FromDouble(length + p.Depth + q.Depth);
                var (a, b) = (new NearestPoints.Piece(p.Polygon.Vertices), new NearestPoints.Piece(q.Polygon.Vertices));
                if (NearestPoints.BoxGap(a, b) > reach * reach)
                    continue;
                if (work.Add((long)a.Vertices.Count * b.Vertices.Count) || NearestPoints.Between(a, b).Squared <= reach * reach)
                    return true;
            }
        }

        return false;
    }

    private static bool Far((double Low, double High) a, (double Low, double High) b, double length)
        => Math.Max(b.Low - a.High, a.Low - b.High) >= length - FitTable.OnLimit;

    private static bool Common(Part part, double from, double to, out double low, out double high)
    {
        (low, high) = (Math.Max(part.Low, from), Math.Min(part.High, to));
        return high - low > FitTable.OnLimit;
    }

    // The wall of a clean hole on the axis, and the heights where a piece of it exists. Its tool was a whole circle, so at these heights the body
    // has no material inside the true circle, all the way round.
    private sealed class Wall
    {
        private readonly List<(double Low, double High)> _heights = [];
        private readonly Lazy<List<(double Low, double High)>> _whole;

        public Wall(RoundFace face, RoundFace axis)
        {
            Face = face;
            foreach (var (low, high) in face.Pieces.Select(piece => piece.Select(point => axis.View.Seen(point).Height).ToList()).Select(piece => (Low: piece.Min(), High: piece.Max())).Order())
            {
                if (_heights.Count > 0 && low <= _heights[^1].High)
                    _heights[^1] = (_heights[^1].Low, Math.Max(high, _heights[^1].High));
                else
                    _heights.Add((low, high));
            }

            _whole = new(() =>
            {
                var levels = face.Pieces.SelectMany(piece => piece).Select(point => axis.View.Seen(point).Height).Order().ToList();
                return [.. levels.Zip(levels.Skip(1)).Where(pair => pair.Second - pair.First > 2 * FitTable.OnLimit && face.WholeAt(axis.View, (pair.First + pair.Second) / 2))];
            });
        }

        public RoundFace Face { get; }

        // The parts of some heights that are more than a length from each height where this wall goes all the way round.
        public IEnumerable<(double Low, double High)> Without(double low, double high, double length)
        {
            foreach (var run in _whole.Value)
            {
                if (low > high)
                    yield break;
                if (run.Low - length > low)
                    yield return (low, Math.Min(high, run.Low - length));
                low = Math.Max(low, run.High + length);
            }

            if (low <= high)
                yield return (low, high);
        }

        public bool Has(double low, double high) => _heights.Any(run => low >= run.Low - FitTable.OnLimit && high <= run.High + FitTable.OnLimit);
    }

    // The polygons of one body around the axis of a hole.
    private sealed class Side
    {
        public Side(KernelSolid solid, IReadOnlyDictionary<FaceTag, SideCurve> curves, RoundFace axis, Func<FaceTag, bool>? clean)
        {
            Solid = solid;
            var list = new List<Part>();
            foreach (var group in solid.Polygons.GroupBy(polygon => polygon.Tag))
            {
                var curve = curves.GetValueOrDefault(group.Key);
                var face = RoundFace.Of(solid, group.Key, curve);
                var polygons = group.ToList();

                // A wall that can hide a part keeps the distance of its facets, which are nearer to the axis than each hidden part.
                if (face is not null && face.InLine(axis) && (!face.Hole || clean?.Invoke(group.Key) == true))
                {
                    Coaxial.Add(group.Key, face);
                    if (face is { Hole: true, Curve.Kind: SideCurveKind.Cylinder } && face.IsWhole())
                        Walls.Add(new Wall(face, axis));
                }

                var flat = curve is null && !MeasureTarget.IsCurved(solid, group.Key);

                // The true wall of a hole is farther than its facets. A step can make material of the space in a hole, and there it is nearer.
                var depth = flat || (clean is not null && face is { Hole: true }) ? 0 : FacetDepth(curve, [.. polygons.Select(polygon => new NearestPoints.Piece(polygon.Vertices))]);
                _depths[group.Key] = depth;
                list.AddRange(polygons.Select(polygon => new Part(polygon, axis, Coaxial.GetValueOrDefault(group.Key), depth)));
            }

            (Parts, _axis) = (list, axis);
        }

        private readonly RoundFace _axis;
        private readonly Dictionary<FaceTag, double> _depths = [];
        private readonly Dictionary<KernelPolygon, Part> _made = new(ReferenceEqualityComparer.Instance);

        // The part of a polygon of this body. The search of the contacts joins the tiles of the body, so its polygons are not those of Parts.
        public Part PartOf(KernelPolygon polygon)
        {
            if (!_made.TryGetValue(polygon, out var part))
                _made.Add(polygon, part = new Part(polygon, _axis, Coaxial.GetValueOrDefault(polygon.Tag), _depths[polygon.Tag]));
            return part;
        }

        public KernelSolid Solid { get; }

        public Dictionary<FaceTag, RoundFace> Coaxial { get; } = [];

        public List<Wall> Walls { get; } = [];

        public IReadOnlyList<Part> Parts { get; }

        // The distances of a part from the axis. The drawn material between the facets of a wall and its true circle is not there.
        public (double Low, double High) Real(Part part, (double Low, double High) span, double low, double high)
        {
            foreach (var wall in part.Exact ? [] : Walls)
            {
                if (span.Low >= wall.Face.Facet - FitTable.OnLimit && wall.Has(low, high))
                    span = (Math.Max(span.Low, wall.Face.Radius), Math.Max(span.High, wall.Face.Radius));
            }

            return span;
        }
    }

    // One polygon with its place along the axis and its distance from the axis.
    private sealed class Part
    {
        private readonly List<(double S, double T, double Height)> _points;
        private readonly RoundFace _axis;
        private readonly RoundFace? _coaxial;

        public Part(KernelPolygon polygon, RoundFace axis, RoundFace? coaxial, double depth)
        {
            (Polygon, _axis, _coaxial, Depth) = (polygon, axis, coaxial, depth);
            _points = [.. polygon.Vertices.Select(vertex =>
            {
                var ((s, t), height) = axis.View.Seen(FlatGap.Point.Of(vertex));
                return (s - axis.Centre.S, t - axis.Centre.T, height);
            })];
            (Low, High) = (_points.Min(point => point.Height), _points.Max(point => point.Height));
            var ((ns, nt), _) = axis.View.Seen(FlatGap.Point.Unit(FlatGap.Point.Of(polygon.Plane.Normal)));
            Across = Math.Sqrt((ns * ns) + (nt * nt)) < 1e-9;
            All = Span(Low, High);
        }

        public KernelPolygon Polygon { get; }

        public FaceTag Tag => Polygon.Tag;

        public double Low { get; }

        public double High { get; }

        // True for a polygon across the axis. It has no gap away from the axis: the faces around it have it.
        public bool Across { get; }

        // More than the depth of the facets under a true surface that turns outward, else 0.
        public double Depth { get; }

        // True when the distance from the axis is the radius of the design.
        public bool Exact => _coaxial is not null;

        public (double Low, double High) All { get; }

        // The least and the largest distance from the axis between two heights.
        public (double Low, double High) Span(double low, double high)
        {
            if (_coaxial is not null)
            {
                var (first, last) = (_coaxial.Seen(_axis.View, low)!.Value.Radius, _coaxial.Seen(_axis.View, high)!.Value.Radius);
                return (Math.Min(first, last), Math.Max(first, last));
            }

            var cut = Cut(Cut(_points, low, 1), high, -1);
            if (cut.Count == 0)
                return All;
            // The axis is inside the piece when the piece turns one way round it. An edge that is only the rounding of a double says nothing of this,
            // and a sliver of two edges has no inside (R-0114).
            var (inside, least, most) = (true, double.PositiveInfinity, 0.0);
            var (sign, edges) = (0, 0);
            for (var i = 0; i < cut.Count; i++)
            {
                var (p, q) = (cut[i], cut[(i + 1) % cut.Count]);
                var (ds, dt) = (q.S - p.S, q.T - p.T);
                var length = (ds * ds) + (dt * dt);
                var none = length < 1e-18;
                if (none && cut.Count > 1 && double.IsFinite(least))
                    continue;
                var part = length == 0 ? 0 : Math.Clamp(-((p.S * ds) + (p.T * dt)) / length, 0, 1);
                least = Math.Min(least, RoundFace.Length((p.S + (ds * part), p.T + (dt * part)), (0, 0)));
                most = Math.Max(most, RoundFace.Length((p.S, p.T), (0, 0)));
                if (none)
                    continue;
                edges++;
                var side = Math.Sign((p.S * dt) - (p.T * ds));
                inside &= side != 0 && (sign == 0 || side == sign);
                sign = side;
            }

            return (inside && edges > 2 ? 0 : Math.Max(0, least - Depth), most + Depth);
        }

        // The part of a convex polygon above a height (side 1) or below it (side -1).
        private static List<(double S, double T, double Height)> Cut(List<(double S, double T, double Height)> points, double height, int side)
        {
            var kept = new List<(double S, double T, double Height)>();
            for (var i = 0; i < points.Count; i++)
            {
                var (p, q) = (points[i], points[(i + 1) % points.Count]);
                var (a, b) = ((p.Height - height) * side, (q.Height - height) * side);
                if (a >= 0)
                    kept.Add(p);
                if ((a > 0 && b < 0) || (a < 0 && b > 0))
                    kept.Add((p.S + ((q.S - p.S) * a / (a - b)), p.T + ((q.T - p.T) * a / (a - b)), height));
            }

            return kept;
        }
    }

    // More than the depth of a facet under its true surface. A full turn has 64 facets, so the depth is 0.001205 of the radius for a cylinder
    // and a cone. The longest side of a triangle of a ball has two steps, one along each way, so its depth is 0.002408 of the radius. A round
    // face with no curve in the design has the size of its box.
    internal static double FacetDepth(SideCurve? curve, List<NearestPoints.Piece> pieces)
    {
        if (curve is not null)
            return curve.Radius.ToDouble() * (curve.Kind == SideCurveKind.Sphere ? 0.0025 : 0.00125);
        var box = new NearestPoints.Tree(pieces).Nodes[0];
        return 0.01 * Math.Sqrt((box.High - box.Low).Dot(box.High - box.Low).ToDouble());
    }
}
