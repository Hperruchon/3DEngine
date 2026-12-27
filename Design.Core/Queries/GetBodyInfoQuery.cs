using Design.Contracts;

namespace Design.Core.Queries;

// The identifier, the kind, the name and the visibility of a live body (ADR-0028 item 2).
public sealed record GetBodyInfoQuery : Query
{
    public override string Name => "GetBodyInfo";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
}

// The result of GetBodyInfo. Name is null when the body has no name. Distance is the distance in
// effect of the extrude whose handle is the body, or null for each other body (ADR-0049 item 7).
// ADR-0191 item 8 (phase P11.0, TASK-0474): the placement of the body, null at the identity, so a client that moves a body
// with the absolute PlaceBody reads where the body is.
// ADR-0197 item 2 (phase P14, TASK-0494): Role is print, context, excluded or bought.
// ADR-0262 item 1 (phase P20a, TASK-0578): Source is the source of an instance, or null.
// ADR-0274 item 1 (phase P0.240, TASK-0607): Origin is the first body of the chain of consumers, or null, so a client that
// reads GetBodies first shows an unnamed body and orders the bodies as the window does.
// ADR-0617 item 9 (row B6.6, TASK-1227): Mirrored is true when the shape is the mirror of the shape of its source.
public sealed record BodyInfo(Guid BodyId, string Kind, string? Name, bool Visible, double? Distance = null, BodyPlacement? Placement = null, string Role = BodyRecord.Print, Guid? Source = null, BodyOrigin? Origin = null, bool Mirrored = false);
