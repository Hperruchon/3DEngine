using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Fasteners;
using Design.Core.Features;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0256 (row K18, TASK-0572): the check of a screw. For each live body the query reads the line of the axis of the screw: the
// holes on the axis (the cylinders of the design whose axis is the axis of the screw) and the parts of the line in the material.
// The crossings of the line with the faces of the solid are exact; only the frame of the screw and the projections of the
// results are doubles. ADR-0305 item 3 (row B1.5, TASK-0667): the query reads also the space of the head and of the shank beside the axis,
// in doubles. The query writes nothing to the log.
public sealed class CheckScrewsQueryHandler : IQueryHandler
{
    public string QueryName => "CheckScrews";
    public int SchemaVersion => 1;

    // ADR-0256 item 2: a hole is on the axis when its axis is parallel with 1 - |cos| at most 1e-6 and at most 1e-3 mm from it.
    public const double Parallel = 1e-6;
    public const double OnAxis = 1e-3;

    // ADR-0256 item 4: the tolerance of the end of a hole and the start of the material at its bottom, in mm.
    public const double Bottom = 1e-6;

    // ADR-0305 item 3: a face that enters the head or the shank by at most this length, in mm, touches it.
    private const double Touch = CheckToolAccessQueryHandler.Touch;

    // R-0111 (P0.512, TASK-1231): the flat pieces of a round wall go into the space of a countersunk head by less than this part of the radius of the
    // head. A deeper piece is in the way for sure. The flat pieces go in between, so there the check does not know.
    private const double Flats = 0.01;

    public const string Pass = "pass";
    public const string Fail = "fail";
    public const string Undecided = "undecided";

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["screwId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["screws"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckScrewsQuery
    {
        QueryId = input.QueryId,
        ScrewId = input.Parameters.GetValueOrDefault("screwId") as Guid?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var check = (CheckScrewsQuery)query;
        var screws = GetSheetsQueryHandler.InLogOrder(document, document.Screws.ToDictionary(screw => screw.Id)).ToList();
        if (check.ScrewId is { } id)
        {
            screws = screws.Where(screw => screw.Id == id).ToList();
            if (screws.Count == 0)
                return Task.FromResult(QueryHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.ScrewNotFound, $"No screw with id '{id}' exists in the document.")));
        }

        var spaces = ScrewWay.Spaces(document);
        return Task.FromResult(QueryHandlerResult.Success(new ScrewChecksInfo([.. screws.Select(screw => Check(document, backend, screw, spaces, ct))])));
    }

    internal static ScrewCheck Check(Document document, IGeometryBackend backend, ScrewRecord screw, IReadOnlyList<ScrewWay.Space> spaces, CancellationToken ct)
    {
        var size = ScrewTable.SizeOf(screw.Size)!;
        var head = ScrewTable.HeadOf(screw.Head, screw.Size)!;
        var own = spaces.First(space => space.Id == screw.Id);
        if (own.Place is not { } place)
            return new ScrewCheck(screw.Id, Undecided, [], 0, false, false, own.Fault);

        // Item 1: the shank and the head along the axis. A countersunk head is under the seat, so its shank starts at k.
        var countersunk = screw.Head == ScrewRecord.Countersunk;
        var (start, end) = (countersunk ? head.Height : 0, screw.Length);
        var (headFrom, headTo) = countersunk ? (0.0, head.Height) : (-head.Height, 0.0);
        var o = place.Frame.Origin;
        var n = place.Frame.Normal;
        var line = new Line(Vector3R.FromDoubles(o.X, o.Y, o.Z), Vector3R.FromDoubles(n.X, n.Y, n.Z));

        // ADR-0401 item 2: a body with no exact solid that can be where the screw is.
        var zone = new UnreadBodies.Zone(At(o, n, headFrom), At(o, n, Math.Max(headTo, end)), Math.Max(head.Diameter, size.Diameter) / 2);
        var unread = new List<Guid>();

        var crossings = new List<ScrewCrossing>();
        var (headBlocked, tipBlocked, held, open) = (false, false, false, false);
        var turn = size.Pitch - FitTable.OnLimit;
        double? room = null;
        foreach (var other in LogOrder.Bodies(document))
        {
            ct.ThrowIfCancellationRequested();
            var (solid, _) = MeasureTarget.SolidOf(document, other);
            if (solid is null)
            {
                if (UnreadBodies.CanBeIn(document, backend, other, zone))
                    unread.Add(other.Handle.Id);
                continue;
            }

            var holes = Holes(document, other.Handle.Id, solid, line, o, n);
            foreach (var hole in holes)
            {
                var (diameter, a, b) = (hole.Diameter, Math.Max(hole.From, start), Math.Min(hole.To, end));
                if (b <= a)
                    continue;
                var crossing = new ScrewCrossing(other.Handle.Id, ScrewTable.ClassOf(size, diameter), diameter, a, b);
                crossings.Add(crossing);

                // ADR-0305 item 3: a thread holds with one whole turn or more in one hole, where the wall of the hole goes around the axis. A hole
                // that is open on one side can hold or not.
                held |= crossing.Class == ScrewTable.Tapped && hole.Closed.Any(part => Math.Min(part.To, end) - Math.Max(part.From, start) >= turn);
                open |= crossing.Class == ScrewTable.Tapped && b - a >= turn;
            }

            // ADR-0305 item 3: the space of a head above the seat, and of the shank. A hole on the axis that is as wide as the head has room for it.
            // A tapped hole gives its room one turn before and after it too, for the cone where the thread starts.
            if (countersunk)
            {
                room = Least(room, ConeRoom(document, other.Handle.Id, solid, o, n, head, size.Diameter));
            }
            else
            {
                var rooms = holes.Where(hole => hole.Diameter >= head.Diameter - Touch).Select(hole => (hole.From, hole.To, hole.Inner));
                headBlocked |= Entered(solid, o, n, headFrom, headTo, head.Diameter / 2, [.. rooms]) is not null;
            }

            var around = holes.Select(hole => ScrewTable.ClassOf(size, hole.Diameter) == ScrewTable.Tapped
                ? (hole.From - size.Pitch, hole.To + size.Pitch, hole.Inner) : (hole.From, hole.To, hole.Inner));
            var side = Entered(solid, o, n, start, end, size.Diameter / 2, [.. around]);

            foreach (var (from, to) in Material(solid, line))
            {
                if (Math.Min(to, headTo) > Math.Max(from, headFrom))
                    headBlocked = true;
                var (a, b) = (Math.Max(from, start), Math.Min(to, end));
                if (b <= a)
                    continue;

                // Item 4: material that starts where a hole of the same body ends is the bottom of a blind hole.
                if (holes.Any(hole => Math.Abs(hole.To - from) <= Bottom))
                    tipBlocked = true;
                else
                    crossings.Add(new ScrewCrossing(other.Handle.Id, ScrewTable.Overlap, null, a, b));
                side = null;
            }

            if (side is var (low, high))
                crossings.Add(new ScrewCrossing(other.Handle.Id, ScrewTable.Overlap, null, low, high));
        }

        // R-0111: material in the cone of a countersunk head keeps the head out of its place. A cone that is far from each wall goes lower than the
        // seat, and the place of the tip is then not known.
        headBlocked |= room < -Flats * head.Diameter / 2;
        var deep = countersunk && !(room <= size.Pitch / 2);
        var unsure = countersunk && (room < -Touch || deep);

        crossings.Sort((x, y) => x.From.CompareTo(y.From));
        var engagement = crossings.Where(crossing => crossing.Class == ScrewTable.Tapped).Sum(crossing => crossing.To - crossing.From);
        var seated = place.HoleDiameter < head.Diameter && !headBlocked;

        // ADR-0401 item 2: a fault that the check sees stays a fault. The thread can be in a body that the check does not read.
        var crossed = ScrewWay.InTheSpaceOf(screw.Id, spaces);
        var outcome = !seated || tipBlocked || crossings.Any(crossing => crossing.Class == ScrewTable.Overlap) || (!held && !open && unread.Count == 0) ? Fail
            : unread.Count > 0 || !held || unsure || crossed is not null ? Undecided
            : Pass;
        var why = UnreadBodies.Text(unread)
            ?? (crossed is { } near ? $"The screw '{near}' can be in the space of this screw." : null)
            ?? (seated && unsure ? deep
                ? "The countersink is wider than the head, so the check does not know how deep the head goes."
                : "The head touches the material around it, so the check cannot say that the head goes into its place." : null)
            ?? (!held && open ? "The tapped hole is open on a side, so the check cannot say that the thread holds." : null);
        return new ScrewCheck(screw.Id, outcome, crossings, engagement, seated, tipBlocked, why);
    }

    private static (double X, double Y, double Z) At(Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n, double t)
        => (o.X + (t * n.X), o.Y + (t * n.Y), o.Z + (t * n.Z));

    internal readonly record struct Line(Vector3R Origin, Vector3R Direction)
    {
        public Rational At(Vector3R p) => (p - Origin).Dot(Direction);
    }

    // ADR-0305 item 3: the part along the axis, from From to To, in which a face of the solid enters the cylinder of the radius about the axis,
    // or null. In each room the radius is at most the inner radius of its hole, because the wall of the hole itself is no obstacle. The ends
    // are the ends of the faces that enter, so the part can be longer than the true one.
    private static (double Low, double High)? Entered(
        KernelSolid solid, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n, double from, double to, double radius, IReadOnlyList<(double From, double To, double Inner)> rooms)
    {
        var cuts = rooms.SelectMany(room => new[] { room.From, room.To }).Where(at => at > from && at < to).Concat([from, to]).Distinct().Order().ToList();
        (double Low, double High)? found = null;
        for (var i = 0; i + 1 < cuts.Count; i++)
        {
            var middle = (cuts[i] + cuts[i + 1]) / 2;
            var free = rooms.Where(room => room.From < middle && middle < room.To).Select(room => room.Inner).Append(radius).Min();
            var space = new AxisCylinder((o.X, o.Y, o.Z), (n.X, n.Y, n.Z), cuts[i] + Touch, cuts[i + 1] - Touch, free - Touch);
            foreach (var piece in solid.Polygons)
            {
                if (space.Entered([.. piece.Vertices.Select(vertex => vertex.ToDoubles())], piece.Plane.Normal.ToDoubles()) is var (_, low, high))
                    found = found is var (first, last) ? (Math.Min(first, low), Math.Max(last, high)) : (low, high);
            }
        }

        return found;
    }

    private static double? Least(double? a, double? b) => a is { } x && b is { } y ? Math.Min(x, y) : a ?? b;

    // R-0111: the least room between a body and the cone of a countersunk head, from the seat to the shank, or null when the body has no face there. A
    // round wall about the axis has its true radius, and each other face is its flat pieces.
    private static double? ConeRoom(
        Document document, Guid body, KernelSolid solid, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n, ScrewTable.Head head, double shank)
    {
        var walls = KernelProjection.Curves(document, body)
            .Where(entry => entry.Value.Kind is Drawing.SideCurveKind.Cylinder or Drawing.SideCurveKind.Cone && About(entry.Value, o, n))
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        var slope = (head.Diameter - shank) / 2 / head.Height;
        var cone = new AxisCylinder((o.X, o.Y, o.Z), (n.X, n.Y, n.Z), Touch, head.Height, (head.Diameter / 2) - (slope * Touch));
        double? least = null;
        foreach (var piece in solid.Polygons)
        {
            var points = piece.Vertices.Select(vertex => vertex.ToDoubles()).ToList();
            if (piece.Tag is { } tag && walls.TryGetValue(tag, out var wall))
            {
                var (low, high) = (Math.Max(points.Min(cone.At), cone.From), Math.Min(points.Max(cone.At), cone.To));
                if (low <= high)
                    least = Least(least, Math.Min(Wall(wall, low), Wall(wall, high)));
            }
            else
            {
                least = Least(least, cone.ConeRoom(points, piece.Plane.Normal.ToDoubles(), shank / 2));
            }
        }

        return least;

        double Wall(Drawing.SideCurve wall, double at)
        {
            var radius = wall.Radius.ToDouble();
            if (wall.Kind == Drawing.SideCurveKind.Cone)
            {
                var (from, to) = (cone.At(wall.Base.ToDoubles()), cone.At((wall.Base + wall.Axis).ToDoubles()));
                radius *= (to - at) / (to - from);
            }

            return radius - (head.Diameter / 2) + (slope * at);
        }
    }

    // Item 2: true when the axis of the round face is the axis of the screw.
    private static bool About(Drawing.SideCurve curve, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n)
    {
        var a = GetConnectorsQueryHandler.Unit(curve.Axis);
        if (1 - Math.Abs((a.X * n.X) + (a.Y * n.Y) + (a.Z * n.Z)) > Parallel)
            return false;
        var (bx, by, bz) = curve.Base.ToDoubles();
        var (wx, wy, wz) = (bx - o.X, by - o.Y, bz - o.Z);
        var along = (wx * n.X) + (wy * n.Y) + (wz * n.Z);
        return (wx * wx) + (wy * wy) + (wz * wz) - (along * along) <= OnAxis * OnAxis;
    }

    // Item 2: one hole of a body on the axis: its part along the axis, its diameter, and the least distance of its flat pieces from the axis. Closed
    // are the parts in which its wall goes around the axis (ADR-0305 item 3).
    private sealed record Hole(double From, double To, double Diameter, double Inner, IReadOnlyList<(double From, double To)> Closed);

    // Item 2: each hole of the body on the axis. A wall that a slot cuts in two along the axis gives two holes.
    private static List<Hole> Holes(
        Document document, Guid body, KernelSolid solid, Line line, Contracts.Sketch.DatumPoint o, Contracts.Sketch.DatumAxis n)
    {
        var holes = new List<Hole>();
        var axis = new AxisCylinder((o.X, o.Y, o.Z), (n.X, n.Y, n.Z), 0, 0, 0);
        foreach (var (tag, curve) in KernelProjection.Curves(document, body))
        {
            if (curve.Kind != Drawing.SideCurveKind.Cylinder || !About(curve, o, n))
                continue;
            // ADR-0305 item 3.3: a round face that turns outward is a bar or a round edge, and no hole.
            var wall = solid.Polygons.Where(polygon => polygon.Tag == tag && (polygon.Vertices[0] - curve.Base).Dot(polygon.Plane.Normal).Sign < 0).ToList();
            if (wall.Count == 0)
                continue;
            var inner = wall.Min(polygon =>
            {
                var points = polygon.Vertices.Select(vertex => vertex.ToDoubles()).ToList();
                return points.Select((point, i) => axis.NearestOf(point, points[(i + 1) % points.Count]).Distance).Min();
            });
            holes.AddRange(Parts(wall, line).Select(part => new Hole(part.From, part.To, 2 * curve.Radius.ToDouble(), inner, part.Closed)));
        }

        return holes;
    }

    // ADR-0305 item 3: the parts of the axis beside which the wall has a face, each with its closed parts. Between two places of a vertex the cut of the wall across the
    // axis has the same form: it is closed when each end of each of its segments is the end of another one.
    internal static IEnumerable<(double From, double To, IReadOnlyList<(double From, double To)> Closed)> Parts(IReadOnlyList<KernelPolygon> wall, Line line)
    {
        const double same = 1e-7;
        var pieces = wall.Select(polygon => polygon.Vertices.Select(vertex => (At: line.At(vertex).ToDouble(), Point: vertex.ToDoubles())).ToList()).ToList();
        var levels = pieces.SelectMany(piece => piece.Select(vertex => vertex.At)).Distinct().Order().ToList();
        var parts = new List<(double From, double To, List<(double From, double To)> Closed)>();
        for (var i = 0; i + 1 < levels.Count; i++)
        {
            var (from, to) = (levels[i], levels[i + 1]);
            if (to - from <= same)
                continue;
            var ends = pieces.SelectMany(piece => Cut(piece, (from + to) / 2)).ToList();
            if (ends.Count == 0)
                continue;
            if (parts.Count == 0 || from - parts[^1].To > same)
                parts.Add((from, to, []));
            parts[^1] = parts[^1] with { To = to };
            if (!ends.All(end => ends.Count(other => Math.Abs(other.X - end.X) + Math.Abs(other.Y - end.Y) + Math.Abs(other.Z - end.Z) <= same) > 1))
                continue;
            var closed = parts[^1].Closed;
            if (closed.Count > 0 && from - closed[^1].To <= same)
                closed[^1] = closed[^1] with { To = to };
            else
                closed.Add((from, to));
        }

        return parts.Select(part => (part.From, part.To, (IReadOnlyList<(double, double)>)part.Closed));
    }

    // The two points where the border of the convex piece goes through the height, or none.
    private static IEnumerable<(double X, double Y, double Z)> Cut(List<(double At, (double X, double Y, double Z) Point)> piece, double height)
    {
        for (var i = 0; i < piece.Count; i++)
        {
            var (a, b) = (piece[i], piece[(i + 1) % piece.Count]);
            if (a.At < height == b.At < height)
                continue;
            var s = (height - a.At) / (b.At - a.At);
            yield return (a.Point.X + (s * (b.Point.X - a.Point.X)), a.Point.Y + (s * (b.Point.Y - a.Point.Y)), a.Point.Z + (s * (b.Point.Z - a.Point.Z)));
        }
    }

    // Item 3: each part of the line in the material of the solid. The line crosses each convex piece that it meets in its plane,
    // in or on the border; a piece parallel to the line gives no crossing. Two pieces with the same crossing and the same side
    // (one edge of two pieces) give one crossing. At one place the line enters before it leaves, so a touch at an edge gives a
    // part of no length, which the walk drops.
    internal static List<(double From, double To)> Material(KernelSolid solid, Line line)
    {
        var crossings = new SortedSet<(Rational At, int Side)>(Comparer<(Rational At, int Side)>.Create((x, y) =>
        {
            var at = x.At.CompareTo(y.At);
            return at != 0 ? at : x.Side.CompareTo(y.Side);
        }));
        foreach (var polygon in solid.Polygons)
        {
            var dn = polygon.Plane.Normal.Dot(line.Direction);
            if (dn.Sign == 0)
                continue;
            var t = (polygon.Plane.Offset - polygon.Plane.Normal.Dot(line.Origin)) / dn;
            if (Inside(polygon, line.Origin + (line.Direction * t)))
                crossings.Add((t, dn.Sign));
        }

        var parts = new List<(double, double)>();
        Rational? enter = null;
        foreach (var (at, side) in crossings)
        {
            if (side < 0)
                enter ??= at;
            else if (enter is { } from)
            {
                if (at > from)
                    parts.Add((from.ToDouble(), at.ToDouble()));
                enter = null;
            }
        }

        return parts;
    }

    // True when the point p of the plane of the convex piece is in it or on its border.
    private static bool Inside(KernelPolygon piece, Vector3R p)
    {
        var (positive, negative) = (false, false);
        var vertices = piece.Vertices;
        for (var i = 0; i < vertices.Count; i++)
        {
            var side = (vertices[(i + 1) % vertices.Count] - vertices[i]).Cross(p - vertices[i]).Dot(piece.Plane.Normal).Sign;
            positive |= side > 0;
            negative |= side < 0;
            if (positive && negative)
                return false;
        }

        return true;
    }
}
