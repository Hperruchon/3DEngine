using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0255 items 1 to 4 (row P19, TASK-0571): adds a screw to a body. The hole is the side of a cylinder (HoleFeatureId,
// HoleElement and an optional HoleItemId, as GetConnectors names a face) and the seat a plane face of the same body. Size, Length
// and Head come from the table of item 3.
public sealed record AddScrewCommand : Command
{
    public override string Name => "AddScrew";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public required Guid HoleFeatureId { get; init; }
    public required string HoleElement { get; init; }
    public Guid? HoleItemId { get; init; }
    public required Guid SeatFeatureId { get; init; }
    public required string SeatElement { get; init; }
    public Guid? SeatItemId { get; init; }
    public required string Size { get; init; }
    public required double Length { get; init; }
    public required string Head { get; init; }
}
