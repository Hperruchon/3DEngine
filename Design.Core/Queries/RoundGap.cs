using Design.Core.Drawing;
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
        _hole = new Side(holeBody.Solid, holeBody.Curves, hole);
        _shaft = new Side(shaftBody.Solid, shaftBody.Curves, hole);
        Clean = holeBody.Meets.GetValueOrDefault(hole.Tag, []).All(meet => meet.Clear());
    }

    // A body with the round faces of its design, and the bodies that a step put against the wall of one of its holes.
    internal sealed record Shape(KernelSolid Solid, IReadOnlyDictionary<FaceTag, SideCurve> Curves, IReadOnlyDictionary<FaceTag, List<Meet>> Meets);

    // A step that joins or cuts two bodies, when one of them has the wall of a hole. A part that comes nearer to the axis than the true radius,
    // and not nearer than the facets, is in the drawn material of the facets, so the drawn solid does not show it.
    internal sealed record Meet(KernelSolid Own, SideCurve Wall, FaceTag Tag, bool OwnTurns, KernelSolid? Other, IReadOnlyDictionary<FaceTag, SideCurve> OtherCurves, bool OtherTurns)
    {
        // True when the step puts nothing inside the true circle of the wall. A cut in the body of a hole takes material away, and a hole
        // tool loses a part only when it is cut itself.
        public bool Clear()
        {
            if (RoundFace.Of(Own, Tag, Wall) is not { } own)
                return false;
            if (own.Hole ? OtherTurns : OwnTurns)
                return true;
            return Other is not null && new Side(Other, OtherCurves, own).Parts.All(part =>
                part.Across || !Common(part, own.Low, own.High, out var low, out var high) || part.Span(low, high).Low >= own.Radius - FitTable.OnLimit);
        }
    }

    public RoundFace Hole { get; }

    public RoundFace Shaft { get; }

    // The diameter of the hole, and this diameter less the diameter of the shaft.
    public double Size { get; }

    public double Total { get; }

    // True when no step put a part in the material between the facets of the hole and its true circle.
    public bool Clean { get; }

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

    // True when a polygon of the overlap of the two bodies is only between the facets of the hole and the larger of the two circles. This overlap
    // comes from the facets, or it is the fault of this function.
    public bool Holds(KernelPolygon polygon)
    {
        if (!Clean)
            return false;
        var part = new Part(polygon, Hole, null, 0);
        var span = part.Span(part.Low, part.High);
        return (polygon.Tag == Hole.Tag || polygon.Tag == Shaft.Tag || part.Across)
            && part.Low >= Hole.Low - FitTable.OnLimit && part.High <= Hole.High + FitTable.OnLimit
            && span.Low >= Hole.Facet - FitTable.OnLimit && span.High <= Math.Max(Hole.Radius, Shaft.Radius) + FitTable.OnLimit;
    }

    // True when, away from the axis, another place of the two bodies has a smaller gap than a length, or when this is not proved. With
    // "anywhere" each two places count, in each direction: two points are at least as far as the difference of their distances from the axis.
    public bool Nearer(double length, bool anywhere, NearestPoints.WorkCount work, CancellationToken ct)
    {
        if (!_nearer.TryGetValue((length, anywhere), out var nearer))
            _nearer[(length, anywhere)] = nearer = !Clean || Search(length, anywhere, work, ct);
        return nearer;
    }

    private bool Search(double length, bool anywhere, NearestPoints.WorkCount work, CancellationToken ct)
    {
        foreach (var p in _shaft.Parts)
        {
            ct.ThrowIfCancellationRequested();
            foreach (var q in _hole.Parts)
            {
                if (Far(p.All, Real(q, q.All, q.Low, q.High), length))
                    continue;
                if (!anywhere)
                {
                    if (p.Across || q.Across || (p.Tag, q.Tag) == (Shaft.Tag, Hole.Tag) || !Common(p, q.Low, q.High, out var low, out var high)
                        || Far(p.Span(low, high), Real(q, q.Span(low, high), low, high), length))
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

    // The distances of a part of the body of the hole. The drawn material between the facets of the hole and its true circle is not there.
    private (double Low, double High) Real(Part part, (double Low, double High) span, double low, double high)
        => !part.Exact && low >= Hole.Low - FitTable.OnLimit && high <= Hole.High + FitTable.OnLimit && span.Low >= Hole.Facet - FitTable.OnLimit
            ? (Math.Max(span.Low, Hole.Radius), Math.Max(span.High, Hole.Radius))
            : span;

    private static bool Far((double Low, double High) a, (double Low, double High) b, double length)
        => Math.Max(b.Low - a.High, a.Low - b.High) >= length - FitTable.OnLimit;

    private static bool Common(Part part, double from, double to, out double low, out double high)
    {
        (low, high) = (Math.Max(part.Low, from), Math.Min(part.High, to));
        return high - low > FitTable.OnLimit;
    }

    // The polygons of one body around the axis of a hole.
    private sealed class Side
    {
        public Side(KernelSolid solid, IReadOnlyDictionary<FaceTag, SideCurve> curves, RoundFace axis)
        {
            Solid = solid;
            var list = new List<Part>();
            foreach (var group in solid.Polygons.GroupBy(polygon => polygon.Tag))
            {
                var curve = curves.GetValueOrDefault(group.Key);
                var face = RoundFace.Of(solid, group.Key, curve);
                var polygons = group.ToList();
                if (face is not null && InLine(face, axis, polygons))
                    Coaxial.Add(group.Key, face);
                var flat = curve is null && !MeasureTarget.IsCurved(solid, group.Key);
                var depth = flat || face is { Hole: true } ? 0 : FacetDepth(curve, [.. polygons.Select(polygon => new NearestPoints.Piece(polygon.Vertices))]);
                list.AddRange(polygons.Select(polygon => new Part(polygon, axis, Coaxial.GetValueOrDefault(group.Key), depth)));
            }

            Parts = list;
        }

        public KernelSolid Solid { get; }

        public Dictionary<FaceTag, RoundFace> Coaxial { get; } = [];

        public IReadOnlyList<Part> Parts { get; }

        private static bool InLine(RoundFace face, RoundFace axis, List<KernelPolygon> polygons)
        {
            var heights = polygons.SelectMany(polygon => polygon.Vertices).Select(vertex => axis.View.Seen(FlatGap.Point.Of(vertex)).Height).ToList();
            return new[] { heights.Min(), heights.Max() }.All(height => face.Seen(axis.View, height) is { } seen && RoundFace.Length(seen.At, axis.Centre) <= FitTable.OnLimit);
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
            var (inside, least, most) = (cut.Count > 2, double.PositiveInfinity, 0.0);
            var sign = 0;
            for (var i = 0; i < cut.Count; i++)
            {
                var (p, q) = (cut[i], cut[(i + 1) % cut.Count]);
                var (ds, dt) = (q.S - p.S, q.T - p.T);
                var length = (ds * ds) + (dt * dt);
                if (length < 1e-18 && cut.Count > 1 && double.IsFinite(least))
                    continue;
                var part = length == 0 ? 0 : Math.Clamp(-((p.S * ds) + (p.T * dt)) / length, 0, 1);
                least = Math.Min(least, RoundFace.Length((p.S + (ds * part), p.T + (dt * part)), (0, 0)));
                most = Math.Max(most, RoundFace.Length((p.S, p.T), (0, 0)));
                var side = Math.Sign((p.S * dt) - (p.T * ds));
                inside &= side != 0 && (sign == 0 || side == sign);
                sign = side;
            }

            return (inside ? 0 : Math.Max(0, least - Depth), most + Depth);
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

    // More than the depth of a facet under its true surface. A full turn has 64 facets, so the depth is 0.0012 of the radius for a cylinder
    // and a cone. A ball has fewer facets along one way. A round face with no curve in the design has the size of its box.
    internal static double FacetDepth(SideCurve? curve, List<NearestPoints.Piece> pieces)
    {
        if (curve is not null)
            return curve.Radius.ToDouble() * (curve.Kind == SideCurveKind.Sphere ? 0.035 : 0.0025);
        var box = new NearestPoints.Tree(pieces).Nodes[0];
        return 0.01 * Math.Sqrt((box.High - box.Low).Dot(box.High - box.Low).ToDouble());
    }
}
