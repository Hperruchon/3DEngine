using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0617 item 1 (row B6.6, TASK-1227): the mirror of a body. "new" gives a copy that follows its source as an instance does. "joined" gives one body
// with its two halves.
public sealed record MirrorBodyCommand : Command, IMirrorPlane
{
    public const string NewPart = "new";
    public const string Joined = "joined";

    public override string Name => "MirrorBody";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }

    public required string Mode { get; init; }

    public string? Plane { get; init; }

    public Guid? DatumId { get; init; }

    public Guid? FeatureId { get; init; }

    public string? Element { get; init; }

    public Guid? ItemId { get; init; }
}
