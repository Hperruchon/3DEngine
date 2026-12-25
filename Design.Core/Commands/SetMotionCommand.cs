using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0808 item 1 (row S3.3, TASK-1627): replaces each field of a motion. A field that is absent goes away.
// Orders is a JSON list, in the form of OrderText. HeldBodyIds is a list of bodies with a comma between them.
public sealed record SetMotionCommand : Command
{
    public override string Name => "SetMotion";
    public override int SchemaVersion => 1;

    public required Guid MotionId { get; init; }
    public required string MotionName { get; init; }
    public required string Orders { get; init; }
    public required string HeldBodyIds { get; init; }
    public required double WeightX { get; init; }
    public required double WeightY { get; init; }
    public required double WeightZ { get; init; }
    public double? AcceptedDelay { get; init; }
    public double? AllowedGap { get; init; }
    public string? AllowedTurn { get; init; }
}
