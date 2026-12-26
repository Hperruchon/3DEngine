using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Making;
using Design.Contracts.Mechanics;

namespace Design.Core.Commands;

// ADR-0810 items 2 and 3 (row S7.5, TASK-1632): the contact shape of a body.
internal static class ContactShapeResults
{
    public static CommandHandlerResult Invalid(string message) => MechanicsResults.Failure(DiagnosticCodes.ContactShapeInvalid, message + " (ADR-0810 item 2)");

    // The record of a live body, or the record of its source for an instance that has none, as MakingResults.Of gives the making. OfSource says which one.
    // IsCurrent is false when the numbers were given for another shape than the one of the body now, and when the body has a fault.
    public static (ContactShapeRecord? Shape, bool OfSource, bool IsCurrent) Of(Document document, BodyRecord body)
    {
        if (Own(document, body) is { } own)
            return (own, false, IsCurrent(own, body));
        if (MakingResults.SourceOf(document, body) is not { } source || Own(document, source) is not { } shared)
            return (null, false, true);
        var current = IsCurrent(shared, source) && body.OwnFault() is null;
        if (body.Mirror is not { } mirror)
            return (shared, true, current);

        // The plane of the mirror goes through the origin of the shape, so the mirror of a point is the mirror of a direction.
        var centre = shared.Centre is { } point ? Mirrors.Direction(new BodyDirection(point.X, point.Y, point.Z), mirror) : null;
        return (shared with
        {
            Centre = centre is null ? null : new(centre.X, centre.Y, centre.Z),
            Axis = shared.Axis is { } axis ? Mirrors.Direction(axis, mirror) : null,
        }, true, current);
    }

    public static ContactShapeRecord? Own(Document document, BodyRecord body) => (ContactShapeRecord?)document.FindRecord(typeof(ContactShapeRecord), MakingResults.OriginOf(body));

    private static bool IsCurrent(ContactShapeRecord shape, BodyRecord body) => shape.Geometry is null || (shape.Geometry == body.GeometryKey && body.OwnFault() is null);
}
