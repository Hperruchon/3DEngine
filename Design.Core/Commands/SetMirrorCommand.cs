using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0617 item 7 (row B6.6, TASK-1227): another plane for a mirror. The plane has the three forms of MirrorBody.
public sealed record SetMirrorCommand : Command, IMirrorPlane
{
    public override string Name => "SetMirror";
    public override int SchemaVersion => 1;

    public required Guid MirrorId { get; init; }

    public string? Plane { get; init; }

    public Guid? DatumId { get; init; }

    public Guid? FeatureId { get; init; }

    public string? Element { get; init; }

    public Guid? ItemId { get; init; }
}
