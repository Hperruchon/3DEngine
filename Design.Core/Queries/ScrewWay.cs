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

    // One screw: its place, or the reason why it has none, and the space of its head and of its shank there.
    internal sealed record Space(Guid Id, ScrewPlace.Place? Place, string? Fault, AxisCylinder? Head, AxisCylinder? Shank, ScrewSizes Sizes)
    {
        public bool CanMeet(AxisCylinder? other) => other is { } way && Head is { } head && Shank is { } shank && (ToolWay.CanMeet(way, head) || ToolWay.CanMeet(way, shank));
    }

    // Each screw of the Document.
    public static IReadOnlyList<Space> Spaces(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var spaces = new List<Space>();
        foreach (var screw in document.Screws)
        {
            var (place, fault) = GroupResults.Body(document, screw.BodyId) is { } body
                ? ScrewPlace.Of(document, body, screw.Hole, screw.Seat)
                : (null, $"No live body continues the body '{screw.BodyId}' of the screw.");
            var sizes = ScrewSizes.Of(document, screw);
            if (place is null)
            {
                spaces.Add(new Space(screw.Id, null, fault, null, null, sizes));
                continue;
            }

            var head = sizes.Head;
            var (o, n) = (place.Frame.Origin, place.Frame.Normal);
            var (from, to) = screw.Head == ScrewRecord.Countersunk ? (0, head.Height) : (-head.Height, 0.0);
            var axis = new AxisCylinder((o.X, o.Y, o.Z), (n.X, n.Y, n.Z), from + Touch, to - Touch, (head.Diameter / 2) - Touch);
            spaces.Add(new Space(screw.Id, place, null, axis, axis with { To = sizes.Longest - Touch, Radius = (ScrewTable.SizeOf(screw.Size)!.Diameter / 2) - Touch }, sizes));
        }

        return spaces;
    }

    // Another screw that can share space with this one, or null (ADR-0305 item 3).
    public static Guid? InTheSpaceOf(Guid screw, IReadOnlyList<Space> spaces)
    {
        ArgumentNullException.ThrowIfNull(spaces);
        var own = spaces.First(space => space.Id == screw);
        return spaces.FirstOrDefault(other => other != own && (other.CanMeet(own.Head) || other.CanMeet(own.Shank)))?.Id;
    }

    // The first screw on a body of the order with no proved way out, or null.
    public static Guid? Held(Document document, IGeometryBackend backend, IReadOnlyList<CheckAssemblyOrderQueryHandler.Part> parts, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(parts);
        var spaces = Spaces(document);
        var ways = new List<(Guid Id, AxisCylinder Way)>();
        foreach (var screw in document.Screws)
        {
            ct.ThrowIfCancellationRequested();
            var body = GroupResults.Body(document, screw.BodyId);
            if (body is not null && !parts.Any(part => part.Id == body.Handle.Id))
                continue;

            // A screw that has no place, or that its own check finds in the material of a body, never comes in.
            var check = CheckScrewsQueryHandler.Check(document, backend, screw, spaces, ct);
            if (body is null || check.Fault is not null || !check.HeadSeated || check.TipBlocked || check.Bodies.Any(crossing => crossing.Class == ScrewTable.Overlap)
                || spaces.First(space => space.Id == screw.Id).Head is not { } head)
                return screw.Id;
            var far = parts.SelectMany(part => part.Solid.Polygons).SelectMany(polygon => polygon.Vertices).Min(vertex => head.At(vertex.ToDoubles()));
            ways.Add((screw.Id, head with { From = Math.Min(far, head.From) - 1, To = -Touch }));
        }

        foreach (var (id, way) in ways)
        {
            ct.ThrowIfCancellationRequested();
            if (parts.Any(part => part.Solid.Polygons.Any(polygon => way.Entered([.. polygon.Vertices.Select(vertex => vertex.ToDoubles())], polygon.Plane.Normal.ToDoubles()) is not null))
                || spaces.Any(other => other.Id != id && other.CanMeet(way)))
                return id;
        }

        return null;
    }
}
