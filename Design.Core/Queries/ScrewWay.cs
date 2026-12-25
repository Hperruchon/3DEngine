using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Fasteners;
using Design.Core.Features;

namespace Design.Core.Queries;

// ADR-0305 item 5 (row B1.5, TASK-0667): the screws in the order of assembly. The order moves bodies, and a screw is no body. When each screw can go
// out straight along its axis past each body and each other screw, the screws leave before the first step, and the order of the bodies is
// true with the screws too. When one screw cannot, the order is not decided.
internal static class ScrewWay
{
    private const double Touch = CheckToolAccessQueryHandler.Touch;

    // The space of the head of one screw from far outside to its seat, and a block about the whole screw in its place.
    private sealed record Place(Guid Id, AxisCylinder Way, IReadOnlyList<ToolWay.Piece> Block);

    // The first screw on a body of the order with no proved way out, or null.
    public static Guid? Held(Document document, IGeometryBackend backend, IReadOnlyList<CheckAssemblyOrderQueryHandler.Part> parts, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(parts);
        var places = new List<Place>();
        foreach (var screw in document.Screws)
        {
            ct.ThrowIfCancellationRequested();
            var body = GroupResults.Body(document, screw.BodyId);
            if (body is not null && !parts.Any(part => part.Id == body.Handle.Id))
                continue;

            // A screw that has no place, or that its own check finds in the material of a body, never comes in.
            var check = CheckScrewsQueryHandler.Check(document, backend, screw, ct);
            if (body is null || check.Fault is not null || !check.HeadSeated || check.TipBlocked || check.Bodies.Any(crossing => crossing.Class == ScrewTable.Overlap)
                || ScrewPlace.Of(document, body, screw.Hole, screw.Seat).Place is not { } place)
                return screw.Id;
            var head = ScrewTable.HeadOf(screw.Head, screw.Size)!;
            var (o, n) = (place.Frame.Origin, place.Frame.Normal);
            var axis = new AxisCylinder((o.X, o.Y, o.Z), (n.X, n.Y, n.Z), 0, 0, (head.Diameter / 2) - Touch);
            var far = parts.SelectMany(part => part.Solid.Polygons).SelectMany(polygon => polygon.Vertices).Min(vertex => axis.At(vertex.ToDoubles()));
            var top = screw.Head == ScrewRecord.Countersunk ? 0 : -head.Height;
            places.Add(new Place(screw.Id, axis with { From = Math.Min(far, top) - 1, To = -Touch }, [.. ToolWay.BlockFaces(axis with { From = top, To = screw.Length })]));
        }

        return places.FirstOrDefault(screw =>
        {
            ct.ThrowIfCancellationRequested();
            return parts.Any(part => part.Solid.Polygons.Any(polygon => screw.Way.Entered([.. polygon.Vertices.Select(vertex => vertex.ToDoubles())], polygon.Plane.Normal.ToDoubles()) is not null))
                || places.Any(other => other != screw && other.Block.Any(piece => screw.Way.Entered(piece.Points, piece.Normal) is not null));
        })?.Id;
    }
}
