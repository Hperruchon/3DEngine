using Design.Core.Exact;
using Design.Core.Sketch;
using Design.Kernel;
using Design.Mechanics.Bars;

namespace Design.Core.Queries;

// ADR-0814 item 5 (row B5.6, TASK-1639): the catch that the check finds on the two real solids, and not on the numbers that made them. So a hole or a cut
// through an arm changes the answer. Each length is a drawn one, in mm. Reason is a word of CatchWords when the form is not the one that the law knows.
internal sealed class CatchShape
{
    // Two sides of a lid that differ by less than this, in mm, are the same. A place on a face is this far inside, so a face alone fills no cell.
    private const double Alike = 1e-3;

    // The slit is wider than the bump by this, the arm and its hook keep this at the notch, and the cell of the box goes this far into the wall (objects.md, section 3.2).
    private const double Free = 0.6, Rest = 1.2, Wall = 1.1;

    // The arm of one side. Edge and Inner are its two long faces, from the middle of the lid. The notch goes from NotchFrom to NotchTo along the way out.
    private sealed record Arm(double Edge, double Inner, double Thick, double Root, double Radius, double NotchFrom, double NotchTo, double Depth, double Slit)
    {
        public double Along => Edge - Inner;

        public double Length => Root - NotchFrom;
    }

    // The wall of the box beside the lid. A wall with no bump has the height 0.
    private sealed record Side(double Groove, double From, double To, double Height, double Crest);

    private readonly KernelSolid _lid, _box;
    private readonly Vector3R _out, _along, _across;
    private readonly SolidSlices _slices;
    private readonly double _middle, _back, _front, _low, _high, _boxFront;
    private readonly double[] _edges = new double[2];

    // The side of the plate that has ribs, and the run across of the slope over it for 1 mm of height.
    private int _ribs;
    private double _slope;
    private readonly CancellationToken _ct;

    public string? Reason { get; private set; }

    public bool HasBumps { get; private set; }

    public bool HasArms { get; private set; }

    // The size of an arm along its bend, the one across it, its length from the hook to its held end, and the round at this end.
    public double Along { get; private set; }

    public double Across => _high - _low;

    public double Length { get; private set; }

    public double Radius { get; private set; }

    public double Bump { get; private set; }

    public double Hook { get; private set; }

    public double Crest { get; private set; }

    // From the first touch to the end of the way over the bump.
    public double Way { get; private set; }

    public double LidWidth => _edges[0] + _edges[1];

    public double BoxWidth { get; private set; }

    // The two sides together.
    public double Play => BoxWidth - LidWidth;

    // Under two slanted lips: the push across that one arm gets from a load of 1 N on the two free ends, and the part of the weight of the
    // lid that lies there, because its ribs carry the rest. Both are 0 under a flat lip.
    public double PushPerLoad => _slope / 2;

    public double ShareOfWeight { get; private set; }

    // Square to the plate of the lid.
    public (double X, double Y, double Z) Normal => _across.ToDoubles();

    // The two solids are at their places in the project, and wayOut is the direction of the lid out of its box.
    public CatchShape(KernelSolid lid, KernelSolid box, Vector3R wayOut, CancellationToken ct)
    {
        (_lid, _box, _ct) = (lid, box, ct);
        _out = Unit(wayOut);
        _along = Unit(PlateNormal().Cross(_out));
        _across = Unit(_along.Cross(_out));
        var brep = Brep.Of(lid);
        _slices = new SolidSlices(brep, new Dictionary<FaceTag, Drawing.SideCurve>(), default, _out, _along.ToDoubles());
        (_back, _front) = Extent(lid, _out);
        (_low, _high) = Extent(lid, _across);
        var whole = (Low: _low, High: _high);
        (_low, _high) = Extent(lid.Polygons.SelectMany(polygon => polygon.Vertices).Where(vertex => vertex.Dot(_out).ToDouble() <= _back + Alike), _across);
        _boxFront = Extent(box, _out).High;
        var (least, most) = Extent(lid, _along);
        _middle = (least + most) / 2;
        _edges[0] = _edges[1] = (most - least) / 2;
        Reason = brep.Shells.Count != 1 ? CatchWords.Pieces
            : PlanarBoolean.Intersect(lid, box, ct) is { } shared && !LengthTolerance.IsRounding(shared) ? CatchWords.NotInPlace
            : SlopesOf(whole.Low, whole.High) ?? Find();
    }

    // The ribs of a lid under two slanted lips stand on one side of its plate only, and a slope of the box faces them at each side.
    private string? SlopesOf(double low, double high)
    {
        var (isAbove, isUnder) = (high > _high + Alike, low < _low - Alike);
        if (!isAbove && !isUnder)
            return null;
        if (isAbove && isUnder)
            return CatchWords.ArmShape;
        _ribs = isAbove ? 1 : -1;
        double Past(Vector3R place) => _ribs * place.Dot(_across).ToDouble() - (isAbove ? _high : -_low);
        double left = 0, right = 0;
        foreach (var polygon in _box.Polygons)
        {
            var normal = polygon.Plane.Normal;
            var (along, across) = (normal.Dot(_along).ToDouble(), -_ribs * normal.Dot(_across).ToDouble());
            var size = Math.Abs(along) + Math.Abs(across);
            if (across <= 1e-6 * size || Math.Abs(along) <= 1e-6 * size || polygon.Vertices.Any(vertex => Past(vertex) < -Alike))
                continue;
            if (along > 0)
                left = Math.Max(left, along / across);
            else
                right = Math.Max(right, -along / across);
        }
        if (left == 0 || right == 0)
            return CatchWords.ArmShape;
        _slope = Math.Max(left, right);
        var start = _lid.Polygons.SelectMany(polygon => polygon.Vertices).Where(vertex => Past(vertex) > Alike).Min(vertex => vertex.Dot(_out).ToDouble());
        var (centre, (x, y, z)) = (ShapeMoments.Of(_lid, _ct).Centre, _out.ToDoubles());
        ShareOfWeight = Math.Clamp((start - (centre.X * x + centre.Y * y + centre.Z * z)) / (start - _back), 0, 1);
        return null;
    }

    private string? Find()
    {
        if (SideOf(1) is not { } right || SideOf(-1) is not { } left)
            return CatchWords.BoxShape;
        BoxWidth = right.Groove + left.Groove;
        if (Play < 0)
            return CatchWords.BoxShape;
        HasBumps = right.Height > 0 || left.Height > 0;
        if (!HasBumps)
            return null;
        if (right.Height == 0 || left.Height == 0)
            return CatchWords.OneSide;
        if (!Same(right.Height, left.Height) || !Same(right.Crest, left.Crest) || !Same(right.From, left.From) || !Same(right.To, left.To))
            return CatchWords.SidesDiffer;
        Bump = Math.Min(right.Height, left.Height);

        var (first, faultOfFirst) = ArmOf(1);
        var (second, faultOfSecond) = ArmOf(-1);
        if ((faultOfFirst ?? faultOfSecond) is { } fault)
            return fault;
        HasArms = first is not null || second is not null;
        if (!HasArms)
            return null;
        if (first is null || second is null)
            return CatchWords.OneSide;
        if (!Same(first.Along, second.Along) || !Same(first.Length, second.Length) || !Same(first.Radius, second.Radius) || !Same(first.NotchFrom, second.NotchFrom))
            return CatchWords.SidesDiffer;
        (Along, Length, Radius) = (first.Along, first.Length, Math.Min(first.Radius, second.Radius));

        // The law has a range for the length over the size along the bend and for this size, so a short arm has its own reason.
        if (!SideArms.IsInRange(Length, Along))
            return CatchWords.TooShort;
        foreach (var (arm, side) in new[] { (first, right), (second, left) })
        {
            // The bump lies in the notch, with the lid against either side.
            if (side.From < arm.NotchFrom - SolidSlices.Near || side.To > arm.NotchTo + SolidSlices.Near || arm.Edge - arm.Depth > side.Groove - side.Height - Play / 2)
                return CatchWords.NotClosed;

            // The notch makes the arm thinner near its free end only, so it must change neither the force nor the largest stretch.
            var (rest, reach) = (arm.Along - arm.Depth, (arm.NotchTo - arm.NotchFrom) / arm.Length);
            var thin = arm.Along / rest;
            if (rest < Rest || (thin * thin * thin - 1) * reach * reach * reach > 0.01 || reach * thin * thin > 1 || arm.Slit < side.Height + Free - Alike)
                return CatchWords.ArmShape;
        }
        Hook = first.NotchFrom - _back;
        if (Hook < Rest - Alike)
            return CatchWords.ArmShape;
        Crest = Math.Max(right.Crest, left.Crest);
        Way = Hook + (right.To - right.From) + Crest;
        return null;
    }

    // True when the box holds the lid above and below, along its two edges and on its whole length, with the lid against either side.
    public bool IsHeld(double play)
    {
        foreach (var side in new[] { 1, -1 })
        {
            var edge = _edges[side > 0 ? 0 : 1] - Math.Max(0, play);
            // The material of a slanted lip starts higher, at the inner end of the cell.
            var rise = _slope * (0.2 + 1.5 * Math.Max(0, play));
            var (above, under) = _ribs > 0 ? (rise, 0.0) : (0.0, rise);
            foreach (var (from, to) in new[] { (_high + 0.3 + above, _high + 0.8 + above), (_low - 0.8 - under, _low - 0.3 - under) })
            {
                var cell = Cell(side, edge - 0.2, edge, _back, _front, from, to);
                if (!(PlanarBoolean.Intersect(_box, cell, _ct) is { } held && held.Volume().ToDouble() >= 0.9 * cell.Volume().ToDouble()))
                    return false;
            }
        }
        return true;
    }

    private static bool Same(double a, double b) => Math.Abs(a - b) <= Alike;

    // The arm of one side, or nothing when the lid has no slit there.
    private (Arm? Arm, string? Fault) ArmOf(int side)
    {
        (double Low, double High) Out(Section cut) => side > 0 ? (cut.Least.V - _middle, cut.Most.V - _middle) : (_middle - cut.Most.V, _middle - cut.Least.V);
        var edge = _edges[side > 0 ? 0 : 1];
        var stations = _slices.Stations;
        double? inner = null, root = null, notchFrom = null, notchTo = null;
        double depth = 0, slit = double.PositiveInfinity;
        var round = new List<double>();
        for (var slab = 0; slab < stations.Count - 1; slab++)
        {
            _ct.ThrowIfCancellationRequested();
            var (from, to) = (stations[slab], stations[slab + 1]);
            var cuts = _slices.Regions(slab).Select(region => (Region: region, Cut: _slices.Cut(region, (from + to) / 2))).ToList();
            if (cuts.Count == 0 || cuts.Any(cut => cut.Cut is null))
                return (null, CatchWords.ArmShape);
            var (own, middle) = cuts.MaxBy(cut => Out(cut.Cut!).High);
            if (Out(middle!).Low <= 0)
            {
                // The arm is at the edge of the lid up to its held end. A cut through it leaves only the middle of the lid here.
                if (Math.Abs(Out(middle!).High - edge) > SolidSlices.Near)
                    return (null, CatchWords.ArmShape);
                if (slab == 0)
                    return (null, IsWhole() ? null : CatchWords.ArmShape);
                return Ended(from);
            }

            foreach (var station in new[] { from, (from + to) / 2, to })
            {
                if (Rectangle(_slices, own, station) is not { } cut || cut.Least.U > _low + SolidSlices.Near || cut.Most.U < _high - SolidSlices.Near)
                    return (null, CatchWords.ArmShape);
                var (low, high) = Out(cut);
                inner ??= low;
                if (low > inner + SolidSlices.Near || high > edge + SolidSlices.Near)
                    return (null, CatchWords.ArmShape);

                // The round at the end of the slit makes the arm thicker. Each place of a circle gives the radius of the circle.
                if (inner.Value - low is var grown && grown > SolidSlices.Near)
                {
                    root ??= from;
                    if (station == to)
                        round.Add(((to - root.Value) * (to - root.Value) + grown * grown) / (2 * grown));
                }
                else if (root is not null)
                    return (null, CatchWords.ArmShape);

                var deep = edge - high;
                if (deep <= SolidSlices.Near)
                    continue;
                if (slab == 0 || notchFrom is not null && (Math.Abs(deep - depth) > SolidSlices.Near || notchTo < from - SolidSlices.Near))
                    return (null, CatchWords.ArmShape);
                notchFrom ??= from;
                (notchTo, depth) = (to, deep);
            }

            // The rest of the lid beside the slit. The round end of the slit cuts a thin tongue off, which has no size at its tip, so each place is just inside.
            foreach (var cut in cuts.Where(cut => root is null && !ReferenceEquals(cut.Region, own)))
            {
                var inside = 1e-6 * (to - from);
                foreach (var station in new[] { from + inside, to - inside })
                    slit = _slices.Cut(cut.Region, station) is { } other ? Math.Min(slit, inner!.Value - Out(other).High) : 0;
            }
        }
        return (null, CatchWords.ArmShape);

        (Arm?, string?) Ended(double end)
        {
            var thick = edge - inner!.Value;
            var radius = round.Count == 0 ? 0 : round.Min();

            // The law of the held end is for a plate that is full behind the two arms. Our plane calculation (TASK-1639) found an end that is as stiff as the law
            // for a plate of this depth, and a softer one for a plate of two arm widths. So a slot near the held end takes the word away. A plate that loses a third
            // of its thickness in this zone, but not right behind the arm, stays at 0.99 of the softness of the law or under it: the notch of the finger is there.
            var (behind, across, third) = (Math.Max(3 * thick, LidWidth / 4), -_edges[side > 0 ? 1 : 0], Across / 3);
            if (notchFrom is null || radius > 0 && round.Max() > 1.02 * radius || !IsFull(side, (end, end + thick), (edge - (2 * thick), edge), (_low, _high))
                || (!IsFull(side, (end, end + behind), (across, edge), (_low, _high - third)) && !IsFull(side, (end, end + behind), (across, edge), (_low + third, _high))))
                return (null, CatchWords.ArmShape);
            return (new(edge, inner.Value, Across, root ?? end, radius, notchFrom.Value, notchTo!.Value, depth, slit), null);
        }
    }

    // One piece in each cut, so nothing of the lid can bend in its plane.
    private bool IsWhole()
        => Enumerable.Range(0, _slices.Stations.Count - 1).All(slab => _slices.Regions(slab) is [var only]
            && _slices.Cut(only, (_slices.Stations[slab] + _slices.Stations[slab + 1]) / 2) is { HoleAreaMm2: <= SolidSlices.Near });

    private bool IsFull(int side, (double From, double To) along, (double Low, double High) across, (double Low, double High) up)
    {
        var (least, most) = side > 0 ? (_middle + across.Low, _middle + across.High) : (_middle - across.High, _middle - across.Low);
        return _slices.IsFull((along.From + Alike, up.Low + Alike, least + Alike), (along.To - Alike, up.High - Alike, most - Alike));
    }

    // The section when it is a full rectangle on the axes of the lid.
    private static Section? Rectangle(SolidSlices slices, SolidSlices.Region region, double station)
        => slices.Cut(region, station) is { } cut && cut.HoleAreaMm2 <= SolidSlices.Near
            && Math.Abs(cut.WidthMm * cut.ThicknessMm - cut.AreaMm2) <= 1e-6 * Math.Max(1, cut.AreaMm2) ? cut : null;

    // The wall of the box beside the lid, on the whole way out: a flat groove, with one bump at most. Its two slopes have 45 degrees.
    private Side? SideOf(int side)
    {
        var end = _edges[side > 0 ? 0 : 1] + Wall;
        var start = _back + Alike;
        if (PlanarBoolean.Intersect(_box, Cell(side, 0, end, start, Math.Max(_front, _boxFront) + 1, _low + Alike, _high - Alike), _ct) is not { } wall)
            return null;
        var slices = new SolidSlices(Brep.Of(wall), new Dictionary<FaceTag, Drawing.SideCurve>(), default, _out, _along.ToDoubles());
        if (slices.Stations[0] > start + SolidSlices.Near)
            return null;
        var places = new List<(double S, double W)>();
        for (var slab = 0; slab < slices.Stations.Count - 1; slab++)
        {
            var regions = slices.Regions(slab);
            var isPast = slices.Stations[slab] >= _front - SolidSlices.Near;
            if (regions.Count == 0 && isPast)
                continue;
            if (regions is not [var only])
                return null;
            foreach (var station in new[] { slices.Stations[slab], slices.Stations[slab + 1] })
            {
                if (Rectangle(slices, only, station) is not { } cut || cut.Least.U > _low + 2 * Alike || cut.Most.U < _high - 2 * Alike)
                    return null;
                var (inner, outer) = side > 0 ? (cut.Least.V - _middle, cut.Most.V - _middle) : (_middle - cut.Most.V, _middle - cut.Least.V);
                if (outer < end - SolidSlices.Near)
                    return null;
                places.Add((station, inner));
            }
        }
        if (places.Count == 0 || places[^1].S < _front - SolidSlices.Near)
            return null;

        var groove = places.Max(place => place.W);
        var height = groove - places.Min(place => place.W);
        if (height <= SolidSlices.Near)
            return new(groove, 0, 0, 0, 0);
        double? from = null, to = null, crestFrom = null, crestTo = null;
        for (var i = 1; i < places.Count; i++)
        {
            var (before, after) = (places[i - 1], places[i]);
            var (run, rise) = (after.S - before.S, before.W - after.W);
            if (run <= SolidSlices.Near)
            {
                if (Math.Abs(rise) > SolidSlices.Near)
                    return null;
                continue;
            }
            if (Math.Abs(rise) <= SolidSlices.Near)
            {
                if (groove - before.W <= SolidSlices.Near)
                    continue;
                if (Math.Abs(groove - before.W - height) > SolidSlices.Near)
                    return null;
                (crestFrom, crestTo) = (crestFrom ?? before.S, after.S);
                continue;
            }
            if (Math.Abs(Math.Abs(rise) - run) > 1e-5 * run + SolidSlices.Near)
                return null;
            if (rise > 0)
            {
                // The slope up starts at the groove, and only one bump is there.
                if (from is null && groove - before.W > SolidSlices.Near || to is not null || crestFrom is not null)
                    return null;
                from ??= before.S;
            }
            else
            {
                if (from is null)
                    return null;
                if (groove - after.W <= SolidSlices.Near)
                    to = after.S;
            }
        }
        return from is { } low && to is { } high ? new(groove, low, high, height, crestTo - crestFrom ?? 0) : null;
    }

    // A box on the axes of the lid. Low and high go from the middle of the lid to this side.
    private KernelSolid Cell(int side, double low, double high, double from, double to, double under, double above)
    {
        var (least, most) = side > 0 ? (_middle + low, _middle + high) : (_middle - high, _middle - low);
        ProfileVertex At(double v, double s) => new(Rational.FromDouble(v), Rational.FromDouble(s), Guid.Empty);
        return KernelSolid.Extrude(Guid.Empty, [At(least, from), At(most, from), At(most, to), At(least, to)],
            _across * Rational.FromDouble(under), _along, _out, _across, Rational.FromDouble(above - under));
    }

    private static Vector3R Unit(Vector3R vector)
    {
        var (x, y, z) = vector.ToDoubles();
        var length = Math.Sqrt(x * x + y * y + z * z);
        return length == 1 ? vector : Vector3R.FromDoubles(x / length, y / length, z / length);
    }

    private static (double Low, double High) Extent(KernelSolid solid, Vector3R direction) => Extent(solid.Polygons.SelectMany(polygon => polygon.Vertices), direction);

    private static (double Low, double High) Extent(IEnumerable<Vector3R> vertices, Vector3R direction)
    {
        var places = vertices.Select(vertex => vertex.Dot(direction).ToDouble()).ToList();
        return (places.Min(), places.Max());
    }

    // The largest flat faces along the way out are the two sides of the plate.
    private Vector3R PlateNormal()
    {
        var faces = new Dictionary<(double, double, double), (double Area, Vector3R Normal)>();
        foreach (var polygon in _lid.Polygons)
        {
            var normal = Unit(polygon.Plane.Normal);
            var (x, y, z) = normal.ToDoubles();
            if (Math.Abs(normal.Dot(_out).ToDouble()) > 1e-9)
                continue;
            var turns = x < -0.5e-6 || Math.Abs(x) <= 0.5e-6 && (y < -0.5e-6 || Math.Abs(y) <= 0.5e-6 && z < 0) ? -1 : 1;
            var key = (Math.Round(turns * x, 6) + 0.0, Math.Round(turns * y, 6) + 0.0, Math.Round(turns * z, 6) + 0.0);
            var first = polygon.Vertices[0];
            var area = 0.0;
            for (var i = 1; i < polygon.Vertices.Count - 1; i++)
                area += Math.Abs((polygon.Vertices[i] - first).Cross(polygon.Vertices[i + 1] - first).Dot(normal).ToDouble()) / 2;
            faces[key] = (faces.GetValueOrDefault(key).Area + area, normal);
        }
        return faces.Count == 0 ? _out : faces.Values.MaxBy(face => face.Area).Normal;
    }
}
