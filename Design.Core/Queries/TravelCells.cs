using Design.Core.Exact;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0619 (row B5.11, TASK-1637): the turn of a pivot as cells. A cell is a range of the turn. Two tiles are free in a cell when their gap at the middle
// of the cell is larger than the most that a point of the one moves from there to an end of the cell. A cell is cut in two for the tiles that are not free
// only, and the lower half goes first, so the first contact is found first. A range is free only by this proof, and never because no contact was seen.
// The turns are pairs of a cosine and a sine from the lower limit. Each step uses + - * / and Math.Sqrt only, so each platform gives the same cells.
internal sealed class TravelCells
{
    // Item 7: the most cells and the most distances of one travel. They are counts and not times, so each device gives the same answer.
    internal const int CellLimit = 100_000;
    internal const long DistanceLimit = 1_000_000;

    // The rounding of the doubles in millimetres, far above the error of a place under 100 m.
    private const double Rounding = 1e-9;

    // Item 5: the depth at which two tiles that may touch are more than a touch. Two solids with faces in one plane can overlap with no tiles so deep, so
    // the exact overlap test has the last word there.
    internal const double Deep = LengthTolerance.Length / 4;

    // Item 5: the most that a point goes between two exact overlap tests of two bodies that touch, in millimetres.
    private const double Step = CheckTravelQueryHandler.JointStep;

    // A half of the turn has no more bits after this count of cuts.
    private const int DepthLimit = 48;

    // Two bodies: the one that turns, at the lower limit, and the one that stays. The two bodies of a joint may touch.
    internal sealed record BodyPair(KernelSolid Moving, KernelSolid Still, bool Joint);

    // Item 3: a travel that is Free; a contact of the pair at the turn Place; or neither, when a limit was reached. Done is the end of the range that
    // is proved from the lower limit. Refused is true when one exact overlap test passed its own limit. Clear is the last places before the contact, two at
    // most, where no pair of a joint overlaps more than a contact.
    internal sealed record Outcome(
        bool Free, (double C, double S)? Place, int Pair, double Gap, (double C, double S) Done, bool Refused, IReadOnlyList<(double C, double S)> Clear, int Cells, long Distances);

    // The exact overlap of a pair at a turn: thicker than a contact or not, and the count of its tests; null when it passes its limit.
    internal delegate (bool Thick, long Tests)? OverlapTest(int pair, (double C, double S) turn);

    private enum Mode
    {
        // The gap stays above the tolerance.
        Apart,

        // The two bodies of a joint: they may touch, and the exact overlap test judges what is deeper than a contact.
        Joint,

        // Two tiles of a joint whose rings share no more than a contact, as two faces in one plane: they never cross, but their solids can overlap.
        Touch,
    }

    private readonly record struct TilePair(Tile Moving, Tile Still, int Pair, Mode Mode);

    // Tested is the pairs of a joint that have their exact overlap test in this cell, or in a cell around it, that is at most one step long.
    private sealed record Cell((double C, double S) Start, double At, int Depth, List<TilePair> Tiles, HashSet<int> Tested);

    // The range at one end of the turn in which a pair that lies on another at that end may touch: up to At from the lower limit, or from At to the upper.
    private readonly record struct Rest(double Until, double From);

    private readonly IReadOnlyList<BodyPair> _pairs;
    private readonly double _tolerance;
    private readonly OverlapTest _overlap;
    private readonly int _cellLimit;
    private readonly long _distanceLimit;
    private readonly CancellationToken _cancel;

    // The turn of the whole range divided by two, again and again: _turns[k] is the range divided by 2 to the power k. _turns[0] is the whole range.
    private readonly (double C, double S)[] _turns = new (double, double)[DepthLimit + 2];
    private int _cells;
    private long _distances;
    private bool _refused;

    private TravelCells(IReadOnlyList<BodyPair> pairs, (double C, double S) range, double tolerance, OverlapTest overlap, int cellLimit, long distanceLimit, CancellationToken cancel)
    {
        (_pairs, _tolerance, _overlap, _cellLimit, _distanceLimit, _cancel) = (pairs, tolerance, overlap, cellLimit, distanceLimit, cancel);
        _turns[0] = range;
        for (var k = 1; k < _turns.Length; k++)
            _turns[k] = Turns.Half(_turns[k - 1]);
    }

    private bool Over => _refused || _cells > _cellLimit || _distances > _distanceLimit;

    // The bodies do not overlap at the lower limit: the exact test before the cells sees that, because a body inside another one has no face that meets.
    public static Outcome Run(
        IReadOnlyList<BodyPair> pairs, (double X, double Y, double Z) origin, (double X, double Y, double Z) normal, (double C, double S) range,
        double tolerance, OverlapTest overlap, int cellLimit, long distanceLimit, CancellationToken cancel)
        => new TravelCells(pairs, range, tolerance, overlap, cellLimit, distanceLimit, cancel).Run(new Frame(origin, normal));

    private Outcome Run(Frame frame)
    {
        if (Kept(frame) is not { } tiles)
            return Limit((1, 0));
        var rests = new Rest[_pairs.Count];
        foreach (var group in tiles.Where(tile => tile.Mode == Mode.Apart).GroupBy(tile => tile.Pair))
        {
            List<TilePair> own = [.. group];
            var start = GapAt(own, (1, 0));
            var until = 0.0;
            if (start <= _tolerance)
            {
                if (Opens(own, start, fromUpper: false) is not { } opened)
                    return Over ? Limit((1, 0)) : new(false, (1, 0), group.Key, Math.Max(0, start), (1, 0), false, [], _cells, _distances);
                until = opened;
            }

            var end = GapAt(own, _turns[0]);
            rests[group.Key] = new(until, end <= _tolerance && Opens(own, end, fromUpper: true) is { } closes ? 1 - closes : 1);
        }

        // Limits of one direction: the exact test before the cells is the whole travel.
        if (_turns[0] == (1, 0))
            return new(true, null, -1, 0, _turns[0], false, [], _cells, _distances);
        var stack = new Stack<Cell>();
        stack.Push(new((1, 0), 0, 0, tiles, []));
        (double At, (double C, double S) Place, int Pair, double Gap)? found = null;

        // Item 5: the most distance to the axis at which the two bodies of a joint can meet, and their exact overlap at the upper limit.
        var reach = new double[_pairs.Count];
        foreach (var group in tiles.Where(tile => tile.Mode != Mode.Apart).GroupBy(tile => tile.Pair))
        {
            reach[group.Key] = group.Max(tile => Math.Min(tile.Moving.Far, tile.Still.Far));
            if (found is null && Thick(group.Key, _turns[0]))
                found = (1, _turns[0], group.Key, 0);
        }

        if (_refused)
            return Limit((1, 0));
        List<(double At, (double C, double S) Place)> clear = [];
        while (stack.TryPop(out var cell))
        {
            _cancel.ThrowIfCancellationRequested();
            if (cell.Tiles.Count == 0)
                continue;
            _cells++;
            if (Over || cell.Depth > DepthLimit)
                return found is { } known ? new(false, known.Place, known.Pair, known.Gap, cell.Start, false, Clear(known.At), _cells, _distances) : Limit(cell.Start);
            var half = _turns[cell.Depth + 1];
            var middle = Turns.Unit(Turns.Multiply(cell.Start, half));
            var (at, size) = (cell.At + Size(cell.Depth + 1), Size(cell.Depth));
            var chord = Turns.Chord(half) * (1 + 1e-12);
            List<TilePair> open = [];
            (int Pair, double Gap)? block = null;
            Dictionary<int, bool> thick = [];
            var (tested, touching) = (new HashSet<int>(cell.Tested), new HashSet<int>(cell.Tested));
            foreach (var tile in cell.Tiles)
            {
                if (tile.Mode != Mode.Apart)
                {
                    Joint(tile);
                    if (_refused)
                        return Limit(cell.Start);
                    continue;
                }

                var rest = rests[tile.Pair];
                var mayTouch = (rest.Until > 0 && cell.At + size <= rest.Until) || (rest.From < 1 && cell.At >= rest.From);

                // Item 5: a cell that is only partly in the range of a rest is cut, so each cell has one rule.
                if (!mayTouch && ((rest.Until > 0 && cell.At < rest.Until) || (rest.From < 1 && cell.At + size > rest.From)))
                {
                    open.Add(tile);
                    continue;
                }

                // Only the part of the tile inside the ring of the other tile can meet it.
                var move = (Math.Min(tile.Moving.Far, tile.Still.Far + _tolerance) * chord) + Rounding;
                var least = mayTouch ? -Deep : _tolerance;
                var gap = Gap(tile, middle, move + least);
                if (gap > move + least)
                    continue;
                if (gap > least)
                {
                    // Item 4: a small rest of the limit is left, so the cells end. A tile that stays apart is still at 15 / 16 of the tolerance.
                    if (move - Rounding > (mayTouch ? LengthTolerance.Length : _tolerance) / 16)
                        open.Add(tile);
                    continue;
                }

                open.Add(tile);
                if (block is null || Math.Max(0, gap) < block.Value.Gap)
                    block = (tile.Pair, Math.Max(0, gap));
            }

            if (touching.All(pair => thick.TryGetValue(pair, out var deep) && !deep))
                clear.Add((at, middle));
            if (block is { } blocked)
            {
                // Each cell of the stack comes after the middle.
                found = (at, middle, blocked.Pair, blocked.Gap);
                stack.Clear();
            }
            else
                stack.Push(new(middle, at, cell.Depth + 1, open, tested));
            stack.Push(new(cell.Start, cell.At, cell.Depth + 1, open, tested));

            // Item 5: two bodies of a joint are free in a cell when their tiles do not meet at all. Where they touch, the cell is cut to one step and the exact
            // overlap at its middle judges. After that test, only two tiles that cross deeper than a touch are still cut.
            void Joint(TilePair tile)
            {
                if (tile.Mode == Mode.Touch && tested.Contains(tile.Pair))
                    return;
                var move = (Math.Min(tile.Moving.Far, tile.Still.Far) * chord) + Rounding;
                var gap = Gap(tile, middle, move);
                if (gap > move)
                    return;
                if (gap <= Deep)
                    touching.Add(tile.Pair);
                if (gap <= -Deep || (gap <= Deep && !tested.Contains(tile.Pair) && reach[tile.Pair] * chord <= Step / 2))
                {
                    if (!thick.TryGetValue(tile.Pair, out var isThick))
                        thick[tile.Pair] = isThick = Thick(tile.Pair, middle);
                    if (reach[tile.Pair] * chord <= Step / 2)
                        tested.Add(tile.Pair);
                    if (isThick)
                        block = (tile.Pair, 0);
                }

                if (!tested.Contains(tile.Pair)
                    || (tile.Mode == Mode.Joint && gap <= move - Deep && move - Rounding > (gap <= -Deep ? LengthTolerance.Length : LengthTolerance.Length / 16)))
                    open.Add(tile);
            }
        }

        if (found is not { } first)
            return new(true, null, -1, 0, _turns[0], false, [], _cells, _distances);
        return new(false, first.Place, first.Pair, first.Gap, first.Place, false, Clear(first.At), _cells, _distances);

        List<(double C, double S)> Clear(double end) => [.. clear.Where(place => place.At < end).OrderBy(place => place.At).TakeLast(2).Select(place => place.Place)];
    }

    // The exact overlap of a pair at a turn is thicker than a contact.
    private bool Thick(int pair, (double C, double S) turn)
    {
        if (_overlap(pair, turn) is not var (thick, tests))
            return _refused = true;
        _distances += tests;
        return thick;
    }

    private Outcome Limit((double C, double S) done) => new(false, null, -1, 0, done, _refused, [], _cells, _distances);

    // The part of the whole turn of a cell at a depth.
    private static double Size(int depth) => 1.0 / (1L << depth);

    // Item 2: the pairs of tiles whose rings about the axis come near enough. A turn keeps the ring of a tile, so two rings that stay apart never meet. The
    // two bodies of a joint may touch, so a pair whose rings share no more than a contact has a mode of its own. Null when there are more than the limit of
    // the distances.
    private List<TilePair>? Kept(Frame frame)
    {
        var kept = new List<TilePair>();
        for (var i = 0; i < _pairs.Count; i++)
        {
            var (moving, still, joint) = _pairs[i];
            var (tiles, others) = (frame.Tiles(moving), frame.Tiles(still));
            var limit = (joint ? 0 : _tolerance) + Rounding;
            foreach (var tile in tiles)
            {
                _cancel.ThrowIfCancellationRequested();
                foreach (var other in others)
                {
                    var apart = Math.Max(Math.Max(tile.Low - other.High, other.Low - tile.High), Math.Max(tile.Near - other.Far, other.Near - tile.Far));
                    if (apart >= limit)
                        continue;
                    kept.Add(new(tile, other, i, !joint ? Mode.Apart : apart < -Deep ? Mode.Joint : Mode.Touch));
                    if (kept.Count > _distanceLimit)
                        return null;
                }
            }
        }

        return kept;
    }

    // Item 5: a body can lie on another one at a limit of the joint, as a closed lid on its box. The answer is the first part of the turn, from that limit, at
    // whose end the two are apart: the range divided by a power of two. No point goes more than one step in it, and the exact overlap at the limit and at
    // each half of that part is no more than a contact. Null in each other case.
    private double? Opens(List<TilePair> tiles, double gap, bool fromUpper)
    {
        (double C, double S) Place(int k) => fromUpper ? Turns.Unit(Turns.Divide(_turns[0], _turns[k])) : _turns[k];
        if (gap > LengthTolerance.Length || gap < -Deep)
            return null;
        var (far, pair) = (tiles.Max(tile => tile.Moving.Far), tiles[0].Pair);
        for (var k = DepthLimit; k >= 0 && !Over && Turns.Chord(_turns[k]) * far <= Step; k--)
        {
            // A part so small cannot open the gap.
            if (Turns.Chord(_turns[k]) * far <= _tolerance - Math.Max(0, gap) || GapAt(tiles, Place(k)) <= _tolerance)
                continue;

            // The exact test before the cells judges the lower limit.
            if (fromUpper && Thick(pair, _turns[0]))
                return null;
            for (var i = k + 1; i <= DepthLimit && Turns.Chord(_turns[i]) * far > LengthTolerance.Length; i++)
            {
                if (Thick(pair, Place(i)))
                    return null;
            }

            return Over ? null : Size(k);
        }

        return null;
    }

    // The least gap of the tiles of one pair at a turn. A gap above the tolerance has no exact value.
    private double GapAt(List<TilePair> tiles, (double C, double S) turn)
    {
        var least = double.PositiveInfinity;
        foreach (var tile in tiles)
            least = Math.Min(least, Gap(tile, turn, _tolerance));
        return least;
    }

    private double Gap(TilePair pair, (double C, double S) turn, double enough)
    {
        var (a, b) = (pair.Moving.Turned(turn), pair.Still);

        // Two tiles with many corners cost more than one distance.
        _distances += 1 + (a.Points.Length * b.Points.Length / 256);
        return Tile.Gap(a, b, enough);
    }

    private readonly record struct Point(double X, double Y, double Z)
    {
        public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        public static Point operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        public static Point operator *(double k, Point a) => new(k * a.X, k * a.Y, k * a.Z);

        public double Dot(Point b) => (X * b.X) + (Y * b.Y) + (Z * b.Z);

        public Point Cross(Point b) => new((Y * b.Z) - (Z * b.Y), (Z * b.X) - (X * b.Z), (X * b.Y) - (Y * b.X));

        public double Length => Math.Sqrt(Dot(this));

        public Point Turned((double C, double S) turn) => new((turn.C * X) - (turn.S * Y), (turn.S * X) + (turn.C * Y), Z);
    }

    // The frame of the axis: Z goes along it, and a turn goes from X to Y.
    private sealed class Frame
    {
        private readonly Point _origin;
        private readonly Point _x;
        private readonly Point _y;
        private readonly Point _z;

        public Frame((double X, double Y, double Z) origin, (double X, double Y, double Z) normal)
        {
            _origin = new(origin.X, origin.Y, origin.Z);
            _z = new(normal.X, normal.Y, normal.Z);
            var (x, y, z) = (Math.Abs(_z.X), Math.Abs(_z.Y), Math.Abs(_z.Z));
            var across = _z.Cross(x <= y && x <= z ? new(1, 0, 0) : y <= z ? new(0, 1, 0) : new(0, 0, 1));
            _x = (1 / across.Length) * across;
            _y = _z.Cross(_x);
        }

        public List<Tile> Tiles(KernelSolid solid)
            => [.. solid.Polygons.Select(polygon => new Tile([.. polygon.Vertices.Select(vertex =>
            {
                var (x, y, z) = vertex.ToDoubles();
                var from = new Point(x, y, z) - _origin;
                return new Point(from.Dot(_x), from.Dot(_y), from.Dot(_z));
            })]))];
    }

    // One flat convex piece of a face, in the frame of the axis. Near and Far are its least and its largest distance to the axis, and Low and High its range
    // along the axis: the ring that it stays in at each turn.
    private sealed class Tile
    {
        private (double C, double S) _turn;
        private Tile? _turned;

        public Tile(Point[] points)
        {
            Points = points;
            var normal = new Point(0, 0, 0);
            for (var i = 1; i + 1 < points.Length; i++)
                normal += (points[i] - points[0]).Cross(points[i + 1] - points[0]);
            Normal = Unit(normal);
            Low = points.Min(point => point.Z);
            High = points.Max(point => point.Z);
            Far = points.Max(Radius) + Rounding;
            Near = Math.Max(0, Around() - Rounding);
            Centre = (1.0 / points.Length) * points.Aggregate((a, b) => a + b);
            Size = points.Max(point => (point - Centre).Length);
        }

        private Tile(Tile from, (double C, double S) turn)
        {
            Points = Array.ConvertAll(from.Points, point => point.Turned(turn));
            (Normal, Centre, Size) = (from.Normal.Turned(turn), from.Centre.Turned(turn), from.Size);
        }

        public Point[] Points { get; }

        public double Near { get; }

        public double Far { get; }

        public double Low { get; }

        public double High { get; }

        private Point Normal { get; }

        private Point Centre { get; }

        private double Size { get; }

        public Tile Turned((double C, double S) turn)
        {
            if (_turned is null || _turn != turn)
                (_turn, _turned) = (turn, new Tile(this, turn));
            return _turned;
        }

        private static Point Unit(Point point) => point.Length is > 0 and var length ? (1 / length) * point : point;

        private static double Radius(Point point) => Math.Sqrt((point.X * point.X) + (point.Y * point.Y));

        // The least distance from the axis to the tile: zero when the axis goes through it.
        private double Around()
        {
            var (least, left, right) = (double.PositiveInfinity, false, false);
            for (var i = 0; i < Points.Length; i++)
            {
                var (p, q) = (Points[i], Points[(i + 1) % Points.Length]);
                var (dx, dy) = (q.X - p.X, q.Y - p.Y);
                var side = (p.X * dy) - (p.Y * dx);
                (left, right) = (left || side >= 0, right || side <= 0);
                var squared = (dx * dx) + (dy * dy);
                var t = squared > 0 ? Math.Clamp(-((p.X * dx) + (p.Y * dy)) / squared, 0, 1) : 0;
                least = Math.Min(least, Radius(new(p.X + (t * dx), p.Y + (t * dy), 0)));
            }

            return left && right ? least : 0;
        }

        // Item 6: a length that two tiles are apart for sure, along one direction: the start of the one less the end of the other. Two convex pieces have
        // no larger distance along any direction, so a bad direction gives a gap that is too small, and never one that is too large. The direction of the
        // nearest points gives the true gap. When they cross, the answer is below zero: the least length that parts them. The search ends when the gap is
        // enough.
        public static double Gap(Tile a, Tile b, double enough)
        {
            var best = (a.Centre - b.Centre).Length - a.Size - b.Size - Rounding;
            if (best > enough)
                return best;
            best = double.NegativeInfinity;
            bool Try(Point direction)
            {
                var length = direction.Length;
                if (length < 1e-12)
                    return false;
                var (lowA, highA, lowB, highB) = (double.PositiveInfinity, double.NegativeInfinity, double.PositiveInfinity, double.NegativeInfinity);
                foreach (var point in a.Points)
                    (lowA, highA) = (Math.Min(lowA, point.Dot(direction)), Math.Max(highA, point.Dot(direction)));
                foreach (var point in b.Points)
                    (lowB, highB) = (Math.Min(lowB, point.Dot(direction)), Math.Max(highB, point.Dot(direction)));
                best = Math.Max(best, Math.Max(lowA - highB, lowB - highA) / length);
                return best > enough;
            }

            // A gap from -Deep to 0 is a touch. The search for the exact depth stops there, and also when a point of one tile lies on the other one. So two
            // round faces that turn on each other cost little.
            if (Try(a.Normal) || Try(b.Normal) || (best > -Deep && (a.Holds(b) || b.Holds(a))) || Try(Between(a, b)) || best > -Deep)
                return best;

            // The two can cross: the directions that part two convex pieces are the ones of their planes, of their edges and of two edges.
            foreach (var (tile, _) in new[] { (a, b), (b, a) })
            {
                for (var i = 0; i < tile.Points.Length; i++)
                {
                    if (Try(tile.Normal.Cross(tile.Edge(i))))
                        return best;
                }
            }

            for (var i = 0; i < a.Points.Length; i++)
            {
                for (var j = 0; j < b.Points.Length; j++)
                {
                    if (Try(Unit(a.Edge(i)).Cross(Unit(b.Edge(j)))))
                        return best;
                }
            }

            return best;
        }

        private Point Edge(int i) => Points[(i + 1) % Points.Length] - Points[i];

        // The line between the nearest points of two tiles that do not cross: of two edges, or of a corner and the inside of the other tile.
        private static Point Between(Tile a, Tile b)
        {
            var (least, line) = (double.PositiveInfinity, new Point(0, 0, 0));
            void Take(Point between)
            {
                if (between.Dot(between) < least)
                    (least, line) = (between.Dot(between), between);
            }

            for (var i = 0; i < a.Points.Length; i++)
            {
                for (var j = 0; j < b.Points.Length; j++)
                    Take(Segments(a.Points[i], a.Edge(i), b.Points[j], b.Edge(j)));
            }

            foreach (var (tile, other) in new[] { (a, b), (b, a) })
            {
                foreach (var point in tile.Points)
                {
                    if (other.Above(point))
                        Take((point - other.Points[0]).Dot(other.Normal) * other.Normal);
                }
            }

            return line;
        }

        // True when the centre or a corner of the other tile lies on this one.
        private bool Holds(Tile other)
        {
            if (Lies(other.Centre))
                return true;
            foreach (var point in other.Points)
            {
                if (Lies(point))
                    return true;
            }

            return false;
        }

        private bool Lies(Point point) => Math.Abs((point - Points[0]).Dot(Normal)) <= Rounding && Above(point);

        // True when the point is over the inside of the tile.
        private bool Above(Point point)
        {
            for (var i = 0; i < Points.Length; i++)
            {
                if (Edge(i).Cross(point - Points[i]).Dot(Normal) < 0)
                    return false;
            }

            return true;
        }

        // The line between the nearest points of the segments p + s u and q + t v.
        private static Point Segments(Point p, Point u, Point q, Point v)
        {
            var r = p - q;
            var (uu, uv, vv, ur, vr) = (u.Dot(u), u.Dot(v), v.Dot(v), u.Dot(r), v.Dot(r));
            var determinant = (uu * vv) - (uv * uv);
            var s = determinant > 1e-12 * uu * vv ? Math.Clamp(((uv * vr) - (vv * ur)) / determinant, 0, 1) : 0;
            var t = vv > 0 ? ((uv * s) + vr) / vv : 0;
            if (t is < 0 or > 1)
            {
                t = Math.Clamp(t, 0, 1);
                s = uu > 0 ? Math.Clamp(((uv * t) - ur) / uu, 0, 1) : 0;
            }

            return r + (s * u) - (t * v);
        }
    }
}

// The turns as pairs of a cosine and a sine of a length of one, with no angle and no call of a sine (ADR-0619 item 3).
internal static class Turns
{
    public static (double C, double S) Unit((double C, double S) turn)
    {
        var r = Math.Sqrt((turn.C * turn.C) + (turn.S * turn.S));
        return (turn.C / r, turn.S / r);
    }

    public static (double C, double S) Multiply((double C, double S) a, (double C, double S) b)
        => ((a.C * b.C) - (a.S * b.S), (a.C * b.S) + (a.S * b.C));

    // The turn a after the turn b is taken back: a times the conjugate of b.
    public static (double C, double S) Divide((double C, double S) a, (double C, double S) b)
        => ((a.C * b.C) + (a.S * b.S), (a.S * b.C) - (a.C * b.S));

    // True for a turn of more than a half turn, or of a half turn.
    public static bool Beyond((double C, double S) turn) => turn.S < 0 || (turn.S == 0 && turn.C < 0);

    // The chord of a turn of a length of one, with no cancellation for a small turn.
    public static double Chord((double C, double S) turn) => Math.Sqrt(((1 - turn.C) * (1 - turn.C)) + (turn.S * turn.S));

    // The half of a turn from 0 to 360 degrees: a turn from 0 to 180 degrees. A turn below 90 degrees uses s / (2 c') for the
    // sine, so a small turn keeps its bits.
    public static (double C, double S) Half((double C, double S) turn)
    {
        if (turn.C >= 0 && turn.S >= 0)
        {
            var c = Math.Sqrt((1 + turn.C) / 2);
            return (c, turn.S / (2 * c));
        }

        var cosine = Math.Sqrt(Math.Max(0, (1 + turn.C) / 2));
        return (Beyond(turn) ? -cosine : cosine, Math.Sqrt(Math.Max(0, (1 - turn.C) / 2)));
    }
}
