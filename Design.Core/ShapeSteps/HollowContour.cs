using Design.Contracts.Sketch;
using Design.Core.Sketch;
using static System.FormattableString;

namespace Design.Core.ShapeSteps;

// ADR-0608 items 1 to 3 (row B4.2, TASK-1211): the contour of an extrude, and the same contour at a distance from it. A line moves along its outward
// normal, and an arc keeps its centre, so the radius on one side of a wall is the radius on the other side less or plus the wall. This class uses
// + - * / and Math.Sqrt only (CLAUDE.md, determinism rules 1 to 4).
internal sealed class HollowContour
{
    // The largest sine of the angle between two sides that touch on one line.
    private const double Tangent = 1e-6;

    // The smallest value of 1 + cos of the turn at a sharp corner: the corner of the other side of the wall is at most 20 walls away.
    private const double LeastCorner = 0.005;

    private readonly record struct Pair(double X, double Y)
    {
        public double Size => Math.Sqrt(Dot(this));

        public static Pair operator +(Pair a, Pair b) => new(a.X + b.X, a.Y + b.Y);

        public static Pair operator -(Pair a, Pair b) => new(a.X - b.X, a.Y - b.Y);

        public static Pair operator *(Pair a, double k) => new(a.X * k, a.Y * k);

        public double Dot(Pair b) => (X * b.X) + (Y * b.Y);

        public double Cross(Pair b) => (X * b.Y) - (Y * b.X);
    }

    // One side in the counter-clockwise order of the contour: a line, or an arc when Radius is not null. Outward is true when the centre of the arc is on the side of the matter.
    private sealed record Side(Guid Item, Pair From, Pair To, Pair Centre, double? Radius, bool Outward)
    {
        // The unit direction out of the matter at a point of the side.
        public Pair Normal(Pair at)
        {
            if (Radius is { } r)
                return (at - Centre) * (Outward ? 1 / r : -1 / r);
            var along = To - From;
            return new Pair(along.Y, -along.X) * (1 / along.Size);
        }

        // The radius at a distance outside the contour. It is zero or less when the arc is gone.
        public double Moved(double distance) => Outward ? Radius!.Value + distance : Radius!.Value - distance;

        public double Distance(Side other)
        {
            var least = Math.Min(Math.Min(Distance(other.From), Distance(other.To)), Math.Min(other.Distance(From), other.Distance(To)));
            foreach (var (a, b) in Near(other))
            {
                if (Holds(a) && other.Holds(b))
                    least = Math.Min(least, (a - b).Size);
            }

            return least;
        }

        // The pairs of points, one of each side, where the distance can be the smallest one inside the two sides: across the line, along the line of the two centres, and a common point.
        private IEnumerable<(Pair A, Pair B)> Near(Side other)
        {
            if (Radius is null && other.Radius is null)
            {
                var (d, e) = (To - From, other.To - other.From);
                if (d.Cross(e) is not 0 and var turn)
                {
                    var common = From + (d * ((other.From - From).Cross(e) / turn));
                    yield return (common, common);
                }

                yield break;
            }

            if (Radius is null)
            {
                foreach (var (a, b) in other.Near(this))
                    yield return (b, a);
                yield break;
            }

            var r = Radius.Value;
            var foot = other.Radius is null ? other.Foot(Centre) : other.Centre;
            var way = foot - Centre;
            var far = way.Size;
            var unit = far > 0 ? way * (1 / far) : other.Radius is null ? (other.To - other.From) * (1 / (other.To - other.From).Size) : new Pair(1, 0);
            if (far > 0 && other.Radius is null)
            {
                yield return (Centre + (unit * r), foot);
                yield return (Centre - (unit * r), foot);
            }

            // The common points: at the part s of the way from the centre, and at the height h on its two sides.
            var across = new Pair(-unit.Y, unit.X);
            if (other.Radius is not { } q)
            {
                if (r >= far)
                {
                    var h = Math.Sqrt((r * r) - (far * far));
                    var line = far > 0 ? across : unit;
                    yield return (foot + (line * h), foot + (line * h));
                    yield return (foot - (line * h), foot - (line * h));
                }

                yield break;
            }

            if (far == 0)
                yield break;
            foreach (var a in new[] { r, -r })
            {
                foreach (var b in new[] { q, -q })
                    yield return (Centre + (unit * a), other.Centre + (unit * b));
            }

            var s = ((far * far) + (r * r) - (q * q)) / (2 * far);
            if ((r * r) >= (s * s))
            {
                var h = Math.Sqrt((r * r) - (s * s));
                foreach (var point in new[] { Centre + (unit * s) + (across * h), Centre + (unit * s) - (across * h) })
                    yield return (point, point);
            }
        }

        private double Distance(Pair point)
        {
            var ends = Math.Min((point - From).Size, (point - To).Size);
            if (Radius is { } r)
                return Holds(point) ? Math.Abs((point - Centre).Size - r) : ends;
            var foot = Foot(point);
            return Holds(foot) ? (point - foot).Size : ends;
        }

        private Pair Foot(Pair point)
        {
            var along = To - From;
            return From + (along * ((point - From).Dot(along) / along.Dot(along)));
        }

        // True when a point of the line is between the two ends, or when the arc has a point in the direction of the point.
        private bool Holds(Pair point)
        {
            if (Radius is null)
                return (point - From).Dot(To - From) >= 0 && (point - To).Dot(From - To) >= 0;
            var (a, b, p) = Outward ? (From - Centre, To - Centre, point - Centre) : (To - Centre, From - Centre, point - Centre);
            return a.Cross(b) > 0 ? a.Cross(p) >= 0 && p.Cross(b) >= 0 : !(b.Cross(p) > 0 && p.Cross(a) > 0);
        }
    }

    private readonly IReadOnlyList<Side> _sides;

    private HollowContour(SketchRecord sketch, IReadOnlyList<Side> sides) => (Sketch, _sides) = (sketch, sides);

    // The contour itself, with no line of a reference.
    public SketchRecord Sketch { get; }

    public double Largest => Sketch.Points.Max(point => Math.Max(Math.Abs(point.X), Math.Abs(point.Y))) + (Sketch.Circles.Count == 1 ? Sketch.Circles[0].Radius : 0);

    // The contour of a sketch, or the reason that its form is not permitted.
    public static (HollowContour? Contour, string? Reason) Read(SketchRecord sketch)
    {
        ArgumentNullException.ThrowIfNull(sketch);
        var construction = sketch.References.Select(reference => reference.Line).OfType<Guid>().ToHashSet();
        sketch = sketch with { Lines = [.. sketch.Lines.Where(line => !construction.Contains(line.Id))], References = [], Constraints = [] };
        var (loop, reason) = SketchProfile.FindWithItems(sketch);
        if (loop is null)
            return (null, reason);
        if (sketch.Circles.Count == 1)
            return (new HollowContour(sketch, []), null);

        var count = loop.Count;
        var starts = Enumerable.Range(0, count).Where(i => loop[i].Item != loop[(i + count - 1) % count].Item).ToList();
        if (starts.Count < 2)
            return (null, "The contour is one arc that ends at its start. Draw a circle.");
        var position = sketch.Points.ToDictionary(point => point.Id, point => new Pair(point.X, point.Y));
        var arcs = sketch.Arcs.ToDictionary(arc => arc.Id);
        var sides = new List<Side>();
        for (var i = 0; i < starts.Count; i++)
        {
            var (first, next) = (loop[starts[i]], loop[starts[(i + 1) % starts.Count]]);
            var (from, to) = (new Pair(first.X, first.Y), new Pair(next.X, next.Y));
            sides.Add(arcs.TryGetValue(first.Item, out var arc)
                ? new Side(first.Item, from, to, position[arc.Center], (position[arc.Start] - position[arc.Center]).Size, from == position[arc.Start])
                : new Side(first.Item, from, to, default, null, false));
        }

        for (var i = 0; i < sides.Count; i++)
        {
            var (a, b) = (sides[(i + sides.Count - 1) % sides.Count], sides[i]);
            var (n, m) = (a.Normal(b.From), b.Normal(b.From));
            if ((a.Radius ?? b.Radius) is not null && !(n.Dot(m) > 0 && Math.Abs(n.Cross(m)) <= Tangent))
                return (null, $"The sides '{a.Item}' and '{b.Item}' of the contour meet at a corner, and one of them is an arc. An arc must touch its two neighbours with no corner.");
        }

        return (new HollowContour(sketch, sides), null);
    }

    // The contour at the distance outside this one, or inside it for a negative distance. Lost holds the radius of each arc that is a sharp corner
    // there. Fault says why the walls have no such contour.
    public (SketchRecord? Sketch, IReadOnlyList<double> Lost, string? Fault) Offset(double distance, double least)
    {
        var wall = Math.Abs(distance);
        if (Sketch.Circles.Count == 1)
        {
            var circle = Sketch.Circles[0];
            return circle.Radius + distance >= least
                ? (Sketch with { Circles = [circle with { Radius = circle.Radius + distance }] }, [], null)
                : (null, [], Invariant($"The walls of {wall} mm leave no space in the circle with the radius {circle.Radius} mm."));
        }

        // An arc under this radius is a corner: the difference is the rounding of the numbers only.
        var none = least * 1e-6;
        bool Lost(Side side) => side.Radius is not null && side.Moved(distance) <= none;
        if (_sides.FirstOrDefault(side => side.Radius is not null && side.Moved(distance) is var r && r > none && r < least) is { } small)
            return (null, [], Invariant($"The arc '{small.Item}' with the radius {small.Radius:0.######} mm leaves a radius under {least} mm on the other side of the wall of {wall} mm."));
        var kept = Enumerable.Range(0, _sides.Count).Where(i => !Lost(_sides[i])).ToList();
        const string Small = "The walls of the contour do not fit: a side is too short for the thickness.";
        if (kept.Count < 2)
            return (null, [], Small);

        // The corner before each side that stays.
        var corners = new List<Pair>();
        for (var k = 0; k < kept.Count; k++)
        {
            var (before, at) = (kept[(k + kept.Count - 1) % kept.Count], kept[k]);
            var gone = (at - before + _sides.Count) % _sides.Count - 1;
            var (a, b) = (_sides[before], _sides[at]);
            var (n, m) = (a.Normal(a.To), b.Normal(b.From));
            if ((gone == 0 && a.Radius is null && b.Radius is null) || (gone == 1 && a.Radius is null && b.Radius is null))
            {
                var open = 1 + n.Dot(m);
                if (open < LeastCorner)
                    return (null, [], $"The corner of the sides '{a.Item}' and '{b.Item}' is too narrow for a wall.");
                var lost = _sides[(before + 1) % _sides.Count];
                var (from, far) = gone == 0 ? (b.From, distance) : (lost.Centre, lost.Outward ? lost.Radius!.Value + distance : distance - lost.Radius!.Value);
                corners.Add(from + ((n + m) * (far / open)));
            }
            else if (gone == 0)
            {
                var arc = a.Radius is not null ? a : b;
                corners.Add(arc.Centre + ((b.From - arc.Centre) * (arc.Moved(distance) / arc.Radius!.Value)));
            }
            else
            {
                return (null, [], $"The arc after the side '{a.Item}' is smaller than the wall, and it has no line on its two sides.");
            }
        }

        var moved = kept.Select((index, k) => _sides[index] with { From = corners[k], To = corners[(k + 1) % corners.Count], Radius = _sides[index].Radius is null ? null : _sides[index].Moved(distance) }).ToList();
        for (var k = 0; k < moved.Count; k++)
        {
            var (old, now) = (_sides[kept[k]], moved[k]);
            if ((now.To - now.From).Size < least || (old.Radius is null && (old.To - old.From).Dot(now.To - now.From) <= 0))
                return (null, [], $"The side '{now.Item}' of the contour is too short for walls of {Invariant($"{wall}")} mm.");
        }

        // The other side of each wall is at the thickness at least from each side of the contour, and its own parts stay apart.
        var enough = (wall * (1 - 1e-9)) - (Largest * 1e-13);
        foreach (var now in moved)
        {
            if (_sides.FirstOrDefault(side => side.Distance(now) < enough) is { } near)
                return (null, [], $"The walls of the sides '{now.Item}' and '{near.Item}' of the contour come together: the contour is too narrow there for walls of {Invariant($"{wall}")} mm.");
        }

        for (var i = 0; i < moved.Count; i++)
        {
            for (var j = i + 2; j < moved.Count; j++)
            {
                if ((i > 0 || j < moved.Count - 1) && moved[i].Distance(moved[j]) < least)
                    return (null, [], $"The walls of the sides '{moved[i].Item}' and '{moved[j].Item}' of the contour leave no space between them.");
            }
        }

        var sketch = Record(moved);
        return SketchProfile.FindWithItems(sketch) is { Loop: null, Reason: var why } ? (null, [], $"The walls of the contour do not fit. {why}") : (sketch, [.. _sides.Where(Lost).Select(side => side.Radius!.Value)], null);
    }

    // The sides as a sketch with the names of the lines and the arcs of the contour. The points have their own names here only.
    private SketchRecord Record(List<Side> sides)
    {
        static Guid Name(int index, short kind) => new(index, kind, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var points = new List<SketchPoint>();
        var (lines, arcs) = (new List<SketchLine>(), new List<SketchArc>());
        for (var k = 0; k < sides.Count; k++)
        {
            var side = sides[k];
            var (from, to) = (Name(k, 1), Name((k + 1) % sides.Count, 1));
            points.Add(new SketchPoint(from, side.From.X, side.From.Y));
            if (side.Radius is null)
            {
                lines.Add(new SketchLine(side.Item, from, to));
                continue;
            }

            points.Add(new SketchPoint(Name(k, 2), side.Centre.X, side.Centre.Y));
            arcs.Add(side.Outward ? new SketchArc(side.Item, Name(k, 2), from, to) : new SketchArc(side.Item, Name(k, 2), to, from));
        }

        return Sketch with { Points = points, Lines = lines, Arcs = arcs };
    }
}
