using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Fasteners;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0889. A copy of a body carries a copy of each piece on it. A screw with no nut, no insert and no material around it needs a nut.
public sealed class GetShoppingListQueryHandler : IQueryHandler
{
    public string QueryName => "GetShoppingList";
    public int SchemaVersion => 1;
    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();
    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["lines"] = new("array") };

    public Query Create(QueryInput input) => new GetShoppingListQuery { QueryId = input.QueryId };

    private sealed record Copy(HardwareRecord Piece, string? Key, BodyRecord? Body, DatumFrame? Frame);

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var bodies = LogOrder.Bodies(document).ToList();
        var roots = bodies.ToDictionary(body => body, body => Root(document, body));
        var pieces = document.Screws.Select(screw => (Piece: new HardwareRecord(screw.Id, HardwareRecord.Screw, Guid.Empty, screw.Size, screw.Length, screw.BodyId, screw.Hole, screw.Seat), Key: (string?)ScrewTable.SheetOf(screw.Head)))
            .Concat(((IDocumentView)document).Records<HardwareRecord>().Select(piece => (Piece: piece, DataSheetResults.Find(document, piece.SheetId)?.Key)))
            .ToDictionary(one => one.Piece.Id);

        var copies = new List<Copy>();
        foreach (var (piece, key) in GetSheetsQueryHandler.InLogOrder(document, pieces))
        {
            ct.ThrowIfCancellationRequested();
            var on = bodies.Where(body => GroupResults.Identity(body) == piece.BodyId || GroupResults.Identity(roots[body]) == piece.BodyId).ToList();
            if (on.Count == 0)
            {
                copies.Add(new Copy(piece, key, null, null));
                continue;
            }

            // The place on a body is slow to find, so it is found one time and moved to each copy. A mirrored copy finds its own.
            var first = on.Find(body => body.Mirror is null) ?? on[0];
            var place = HardwareResults.Place(document, first, piece).Frame;
            copies.AddRange(on.Select(body => new Copy(piece, key, body,
                body == first || place is null ? place
                : body.Mirror is null ? JointTree.Through(Placements.Of(body), JointTree.InBody(Placements.Of(first), place))
                : HardwareResults.Place(document, body, piece).Frame)));
        }

        var lines = Lines(document, copies.Where(copy => copy.Body is not null), ShoppingLine.Listed)
            .Concat(Lines(document, copies.Where(copy => copy.Body is null), ShoppingLine.Unknown))
            .Concat(bodies.Where(body => (roots[body].RoleOrPrint == BodyRecord.Bought || MadePart.Of(document, roots[body], null).Bought)).GroupBy(body => roots[body])
                .Select(same => new ShoppingLine(ShoppingLine.Part, null, same.Key.Name, null, null, same.Count(), ShoppingLine.Listed)))
            .Concat(Nuts(document, backend, bodies, copies, ct));
        return Task.FromResult(QueryHandlerResult.Success(new ShoppingListInfo([.. lines])));
    }

    private static IEnumerable<ShoppingLine> Lines(Document document, IEnumerable<Copy> copies, string state) => copies
        .GroupBy(copy => (copy.Piece.Kind, copy.Key, copy.Piece.Size, copy.Piece.Length))
        .Select(same => new ShoppingLine(same.Key.Kind, same.Key.Key, same.Select(copy => DataSheetResults.Find(document, copy.Piece.SheetId)?.Name).FirstOrDefault(name => name is not null), same.Key.Size, same.Key.Length, same.Count(), state));

    private static BodyRecord Root(Document document, BodyRecord body) => MakingResults.SourceOf(document, body) ?? body;

    private static IEnumerable<ShoppingLine> Nuts(Document document, IGeometryBackend backend, List<BodyRecord> bodies, List<Copy> copies, CancellationToken ct)
    {
        var solids = bodies.Select(body => (Body: body, MeasureTarget.SolidOf(document, body).Solid, Box: BoxOf(backend, body))).ToList();
        var holders = copies.Where(copy => copy.Piece.Kind is "nut" or "insert" && copy.Body is not null).ToList();
        var needs = new List<(string Size, string State)>();
        foreach (var screw in copies.Where(copy => copy.Piece.Kind == HardwareRecord.Screw && copy.Body is not null))
        {
            ct.ThrowIfCancellationRequested();
            if (screw.Key?.StartsWith("thread-forming", StringComparison.Ordinal) == true)
                continue;
            if (holders.FindIndex(holder => Holds(screw, holder)) is >= 0 and var held)
            {
                holders.RemoveAt(held);
                continue;
            }

            if (Threaded(document, backend, solids, screw) is { } threaded)
            {
                if (!threaded)
                    needs.Add((screw.Piece.Size, ShoppingLine.Missing));
            }
            else
                needs.Add((screw.Piece.Size, ShoppingLine.Unknown));
        }

        // A nut with no place can be the nut of a screw: then no nut of this size is surely missing.
        return needs.Select(need => holders.Any(holder => holder.Frame is null && holder.Piece.Size == need.Size) ? need with { State = ShoppingLine.Unknown } : need)
            .GroupBy(need => need)
            .Select(same => new ShoppingLine("nut", null, null, same.Key.Size, null, same.Count(), same.Key.State));
    }

    private static bool Holds(Copy screw, Copy holder)
    {
        if (screw.Frame is not { } a || holder.Frame is not { } b || screw.Piece.Length is not { } length || screw.Piece.Size != holder.Piece.Size)
            return false;
        var (axis, way) = (Of(a.Normal), At(b.Origin) - At(a.Origin));
        var along = way.Dot(axis);
        return Length(axis.Cross(Of(b.Normal))) <= CheckScrewsQueryHandler.Parallel
            && Length(way - (axis * along)) <= CheckScrewsQueryHandler.OnAxis
            && along.ToDouble() >= -CheckScrewsQueryHandler.OnAxis && along.ToDouble() <= length + CheckScrewsQueryHandler.OnAxis;
    }

    // True when material stands around the thread, false when no body touches the screw, null when the design does not decide.
    private static bool? Threaded(Document document, IGeometryBackend backend, List<(BodyRecord Body, KernelSolid? Solid, Aabb? Box)> solids, Copy screw)
    {
        if (screw.Frame is not { } frame || screw.Piece.Length is not { } length || ScrewTable.SizeOf(screw.Piece.Size) is not { } size)
            return null;
        var (origin, axis) = (At(frame.Origin), Of(frame.Normal));
        var side = Of(frame.U) * Rational.FromDouble(size.Diameter / 2);
        var end = (origin + (axis * Rational.FromDouble(length))).ToDoubles();
        var zone = new UnreadBodies.Zone(origin.ToDoubles(), end, size.Diameter / 2);
        var (left, centre, right) = (false, false, false);
        foreach (var (body, solid, box) in solids)
        {
            if (solid is null)
            {
                if (UnreadBodies.CanBeIn(document, backend, body, zone))
                    return null;
                continue;
            }

            if (box is { } around && zone.IsApart(around))
                continue;
            left |= Stands(solid, origin - side);
            centre |= Stands(solid, origin);
            right |= Stands(solid, origin + side);
        }

        return (left, centre, right) switch
        {
            (true, false, true) => true,
            (false, false, false) => false,
            _ => null,
        };

        bool Stands(KernelSolid solid, Vector3R from) => CheckScrewsQueryHandler.Material(solid, new CheckScrewsQueryHandler.Line(from, axis))
            .Any(part => Math.Min(part.To, length) - Math.Max(part.From, 0) > CheckScrewsQueryHandler.OnAxis);
    }

    // Null: the body has no box here, so each screw reads it.
    private static Aabb? BoxOf(IGeometryBackend backend, BodyRecord body)
        => body.HasExactSolid() && backend.TryGet<IGeometryQuery>() is { } query ? Placements.Box(backend, query, body) : null;

    private static Vector3R At(DatumPoint point) => Vector3R.FromDoubles(point.X, point.Y, point.Z);

    private static Vector3R Of(DatumAxis axis) => Vector3R.FromDoubles(axis.X, axis.Y, axis.Z);

    private static double Length(Vector3R way) => Math.Sqrt(way.Dot(way).ToDouble());
}
