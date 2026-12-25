using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Fasteners;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0264 (row K20, TASK-0580): the access of a tool to a screw, in the Document or in one pose (item 3). The cylinder of the tool starts at the top of the head (the seat
// for a countersunk head) and goes away from the seat. A body blocks the tool when a convex piece of its solid comes into the
// cylinder by more than the tolerance. The query clips each piece between the two ends of the cylinder and measures the distance
// of the clipped piece from the axis, in doubles with + - * / and sqrt only. The query writes nothing to the log.
public sealed class CheckToolAccessQueryHandler : IQueryHandler
{
    public string QueryName => "CheckToolAccess";
    public int SchemaVersion => 1;

    // ADR-0264 item 2: a piece that comes into the cylinder by at most this distance, in mm, touches it and does not block it.
    public const double Touch = 1e-6;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["screwId"] = new("guid", Required: true),
            ["diameter"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["length"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["pose"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["screwId"] = new("guid"),
            ["outcome"] = new("string"),
            ["obstacles"] = new("array"),
            ["fault"] = new("string"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckToolAccessQuery
    {
        QueryId = input.QueryId,
        ScrewId = (Guid)input.Parameters["screwId"]!,
        Diameter = (double)input.Parameters["diameter"]!,
        Length = (double)input.Parameters["length"]!,
        Pose = input.Parameters.GetValueOrDefault("pose") as string,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var check = (CheckToolAccessQuery)query;
        if (document.Screws.FirstOrDefault(screw => screw.Id == check.ScrewId) is not { } screw)
            return Failure(DiagnosticCodes.ScrewNotFound, $"No screw with id '{check.ScrewId}' exists in the document.");
        if (!double.IsFinite(check.Diameter) || !double.IsFinite(check.Length) || check.Diameter <= 0 || check.Length <= 0)
            return Failure(DiagnosticCodes.GeomInvalidParam, "CheckToolAccess requires a diameter and a length above 0, each finite (ADR-0264 item 1).");

        // Item 3: the state to check is one pose, which CheckPoses reads and places.
        var placed = new Dictionary<Guid, BodyPlacement>();
        if (!string.IsNullOrEmpty(check.Pose))
        {
            if (check.Pose.Contains('|', StringComparison.Ordinal))
                return Failure(DiagnosticCodes.CheckPoseInvalid, "CheckToolAccess takes one pose, with no '|' (ADR-0264 item 3).");
            var (poses, poseError) = CheckPosesQueryHandler.Parse(document, check.Pose);
            if (poses is null)
                return Task.FromResult(QueryHandlerResult.Failure(poseError!));
            placed = CheckPosesQueryHandler.Place(document, poses[0]);
        }

        var body = GroupResults.Body(document, screw.BodyId);
        var (place, fault) = body is null
            ? (null, $"No live body continues the body '{screw.BodyId}' of the screw.")
            : ScrewPlace.Of(document, body, screw.Hole, screw.Seat);
        if (place is null)
            return Success(new ToolAccessInfo(screw.Id, CheckScrewsQueryHandler.Undecided, [], fault));

        // Item 1: the axis goes into the hole, so the tool is at the distances from -top - length to -top.
        var top = screw.Head == ScrewRecord.Countersunk ? 0 : ScrewTable.HeadOf(screw.Head, screw.Size)!.Height;
        var o = place.Frame.Origin;
        var n = place.Frame.Normal;
        var (origin, direction) = ((o.X, o.Y, o.Z), (n.X, n.Y, n.Z));

        // Item 3: a pose that moves the body of the screw moves its axis with it.
        if (placed.TryGetValue(body!.Handle.Id, out var moved))
        {
            var back = Placements.Inverse(Placements.Of(body));
            var (lx, ly, lz) = Placements.Apply(back, o.X, o.Y, o.Z);
            var (ax, ay, az) = Placements.Direction(back, n.X, n.Y, n.Z);
            origin = Placements.Apply(moved, lx, ly, lz);
            direction = Placements.Direction(moved, ax, ay, az);
        }

        var axis = new Axis(origin, direction, -top - check.Length + Touch, -top - Touch, (check.Diameter / 2) - Touch);

        // ADR-0401 item 2: a body with no exact solid that can be where the tool is.
        var zone = new UnreadBodies.Zone(axis.Point(axis.From), axis.Point(axis.To), axis.Radius);
        var unread = new List<Guid>();

        var obstacles = new List<ToolObstacle>();
        foreach (var other in LogOrder.Bodies(document))
        {
            ct.ThrowIfCancellationRequested();
            var record = placed.TryGetValue(other.Handle.Id, out var posed) ? other with { Placement = Placements.Stored(posed) } : other;
            var (solid, _) = MeasureTarget.SolidOf(document, record);
            if (solid is null)
            {
                if (UnreadBodies.CanBeIn(document, backend, record, zone))
                    unread.Add(other.Handle.Id);
                continue;
            }

            double? nearest = null;
            foreach (var piece in solid.Polygons)
            {
                if (Inside(axis, piece) is { } at && (nearest is null || at > nearest))
                    nearest = at;
            }

            if (nearest is { } t)
                obstacles.Add(new ToolObstacle(other.Handle.Id, -top - t));
        }

        obstacles.Sort((x, y) => x.Distance.CompareTo(y.Distance));
        var outcome = obstacles.Count > 0 ? CheckScrewsQueryHandler.Fail : unread.Count > 0 ? CheckScrewsQueryHandler.Undecided : CheckScrewsQueryHandler.Pass;
        return Success(new ToolAccessInfo(screw.Id, outcome, obstacles, UnreadBodies.Text(unread)));
    }

    // The axis of the tool: a point, the direction with the length 1, the range of distances along it and the radius.
    private readonly record struct Axis((double X, double Y, double Z) Origin, (double X, double Y, double Z) Direction, double From, double To, double Radius)
    {
        public double At((double X, double Y, double Z) p)
            => ((p.X - Origin.X) * Direction.X) + ((p.Y - Origin.Y) * Direction.Y) + ((p.Z - Origin.Z) * Direction.Z);

        public (double X, double Y, double Z) Point(double at) => (Origin.X + (at * Direction.X), Origin.Y + (at * Direction.Y), Origin.Z + (at * Direction.Z));
    }

    // Item 2: the largest distance along the axis (the nearest to the head) of a point of the piece in the cylinder, or null when
    // no point of the piece is in it. The piece is clipped between the two ends; a point of the clipped piece is in the cylinder
    // when its distance from the axis is below the radius.
    private static double? Inside(Axis axis, KernelPolygon piece)
    {
        var points = piece.Vertices.Select(vertex => vertex.ToDoubles()).ToList();
        points = Clip(points, p => axis.At(p) - axis.From);
        points = Clip(points, p => axis.To - axis.At(p));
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
            Take(Radial(axis, a), axis.At(a));
            var (s, at) = Nearest(axis, a, b);
            Take(s, at);
        }

        var (nx, ny, nz) = piece.Plane.Normal.ToDoubles();
        var d = (nx * axis.Direction.X) + (ny * axis.Direction.Y) + (nz * axis.Direction.Z);
        if (d != 0)
        {
            var p0 = points[0];
            var t = ((nx * (p0.X - axis.Origin.X)) + (ny * (p0.Y - axis.Origin.Y)) + (nz * (p0.Z - axis.Origin.Z))) / d;
            var c = (axis.Origin.X + (t * axis.Direction.X), axis.Origin.Y + (t * axis.Direction.Y), axis.Origin.Z + (t * axis.Direction.Z));
            if (Contains(points, (nx, ny, nz), c))
                Take(0, t);
        }

        return best;
    }

    // The distance of the point from the axis.
    private static double Radial(Axis axis, (double X, double Y, double Z) p)
    {
        var t = axis.At(p);
        var (x, y, z) = (p.X - axis.Origin.X - (t * axis.Direction.X), p.Y - axis.Origin.Y - (t * axis.Direction.Y), p.Z - axis.Origin.Z - (t * axis.Direction.Z));
        return Math.Sqrt((x * x) + (y * y) + (z * z));
    }

    // The distance from the axis of the point of the edge a b nearest to it, and the place of that point along the axis.
    private static (double Distance, double At) Nearest(Axis axis, (double X, double Y, double Z) a, (double X, double Y, double Z) b)
    {
        // The part of a and of b off the axis: the edge off the axis is a + s (b - a), with s from 0 to 1.
        var (ta, tb) = (axis.At(a), axis.At(b));
        var (ax, ay, az) = (a.X - axis.Origin.X - (ta * axis.Direction.X), a.Y - axis.Origin.Y - (ta * axis.Direction.Y), a.Z - axis.Origin.Z - (ta * axis.Direction.Z));
        var (bx, by, bz) = (b.X - axis.Origin.X - (tb * axis.Direction.X), b.Y - axis.Origin.Y - (tb * axis.Direction.Y), b.Z - axis.Origin.Z - (tb * axis.Direction.Z));
        var (ex, ey, ez) = (bx - ax, by - ay, bz - az);
        var ee = (ex * ex) + (ey * ey) + (ez * ez);
        var s = ee == 0 ? 0 : Math.Clamp(-((ax * ex) + (ay * ey) + (az * ez)) / ee, 0, 1);
        var (x, y, z) = (ax + (s * ex), ay + (s * ey), az + (s * ez));
        return (Math.Sqrt((x * x) + (y * y) + (z * z)), ta + (s * (tb - ta)));
    }

    // The convex polygon with the part where the side function is below 0 removed.
    private static List<(double X, double Y, double Z)> Clip(List<(double X, double Y, double Z)> points, Func<(double X, double Y, double Z), double> side)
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

    // True when the point p of the plane of the convex polygon is in it or on its border.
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

        return !(positive && negative);
    }

    private static Task<QueryHandlerResult> Success(ToolAccessInfo info) => Task.FromResult(QueryHandlerResult.Success(info));

    private static Task<QueryHandlerResult> Failure(string code, string message)
        => Task.FromResult(QueryHandlerResult.Failure(new ErrorDetail(code, message)));
}
