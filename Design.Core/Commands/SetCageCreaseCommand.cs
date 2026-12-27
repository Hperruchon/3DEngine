using Design.Contracts;

namespace Design.Core.Commands;

/// <summary>
/// Section 8 of forme-libre: the crease of edges of the cage.
/// Edges is a list of pairs of points, as "3:8,8:9". Crease is 0 to 4, or 255 for a sharp edge.
/// </summary>
public sealed record SetCageCreaseCommand : Command
{
    public override string Name => "SetCageCrease";
    public override int SchemaVersion => 1;

    public required Guid FeatureId { get; init; }
    public required string Edges { get; init; }
    public required long Crease { get; init; }
}
