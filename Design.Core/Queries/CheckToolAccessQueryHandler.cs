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
// cylinder by more than the tolerance (AxisCylinder), or when the axis of the cylinder goes through its material (ADR-0305 item 4). A tool
// with a free place needs a free way to it too (ToolWay). The query writes nothing to the log.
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

        var axis = new AxisCylinder(origin, direction, -top - check.Length + Touch, -top - Touch, (check.Diameter / 2) - Touch);

        // ADR-0401 item 2: a body with no exact solid that can be where the tool is.
        var zone = new UnreadBodies.Zone(axis.Point(axis.From), axis.Point(axis.To), axis.Radius);
        var unread = new List<Guid>();

        var obstacles = new List<ToolObstacle>();
        var line = new CheckScrewsQueryHandler.Line(Vector3R.FromDoubles(origin.X, origin.Y, origin.Z), Vector3R.FromDoubles(direction.X, direction.Y, direction.Z));
        var pieces = new List<ToolWay.Piece>();
        foreach (var other in LogOrder.Bodies(document))
        {
            ct.ThrowIfCancellationRequested();
            var record = placed.TryGetValue(other.Handle.Id, out var posed) ? other with { Placement = Placements.Stored(posed) } : other;
            var (solid, _) = MeasureTarget.SolidOf(document, record);
            if (solid is null)
            {
                // The box of a body beside the tool is a block on its way to the place.
                if (UnreadBodies.Box(document, backend, record) is { } box && zone.IsApart(box))
                    pieces.AddRange(ToolWay.Faces(box));
                else
                    unread.Add(other.Handle.Id);
                continue;
            }

            double? nearest = null;
            foreach (var polygon in solid.Polygons)
            {
                var piece = new ToolWay.Piece([.. polygon.Vertices.Select(vertex => vertex.ToDoubles())], polygon.Plane.Normal.ToDoubles());
                pieces.Add(piece);
                if (axis.Entered(piece.Points, piece.Normal) is var (at, _, _) && (nearest is null || at > nearest))
                    nearest = at;
            }

            // ADR-0305 item 4: a cylinder full of material has no face in it.
            foreach (var (from, to) in CheckScrewsQueryHandler.Material(solid, line))
            {
                var at = Math.Min(to, axis.To);
                if (at > Math.Max(from, axis.From) && (nearest is null || at > nearest))
                    nearest = at;
            }

            if (nearest is { } t)
                obstacles.Add(new ToolObstacle(other.Handle.Id, -top - t));
        }

        obstacles.Sort((x, y) => x.Distance.CompareTo(y.Distance));
        if (obstacles.Count > 0 || unread.Count > 0)
            return Success(new ToolAccessInfo(screw.Id, obstacles.Count > 0 ? CheckScrewsQueryHandler.Fail : CheckScrewsQueryHandler.Undecided, obstacles, UnreadBodies.Text(unread)));

        // ADR-0305 item 4: the place of the tool is free. With no straight way to it, nobody knows if the tool can come.
        var way = ToolWay.IsFree(axis, pieces, ct);
        return Success(way
            ? new ToolAccessInfo(screw.Id, CheckScrewsQueryHandler.Pass, [], null)
            : new ToolAccessInfo(screw.Id, CheckScrewsQueryHandler.Undecided, [], NoWay));
    }

    // ADR-0305 item 4: the text for a person when the place of the tool is free and no straight way to it is.
    internal const string NoWay = "The place of the tool is free, but the check finds no straight way for the tool to come there.";

    private static Task<QueryHandlerResult> Success(ToolAccessInfo info) => Task.FromResult(QueryHandlerResult.Success(info));

    private static Task<QueryHandlerResult> Failure(string code, string message)
        => Task.FromResult(QueryHandlerResult.Failure(new ErrorDetail(code, message)));
}
