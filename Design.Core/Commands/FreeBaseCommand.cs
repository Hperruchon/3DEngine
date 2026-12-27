using Design.Contracts;

namespace Design.Core.Commands;

/// <summary>
/// Section 8 of forme-libre: the box or the cylinder becomes a free form with a start grid.
/// A cylinder takes its count around in CellsX, 0 in CellsY and its count of cells along the axis in CellsZ.
/// </summary>
public sealed record FreeBaseCommand : Command
{
    public override string Name => "FreeBase";
    public override int SchemaVersion => 1;

    public required Guid FeatureId { get; init; }
    public required long CellsX { get; init; }
    public required long CellsY { get; init; }
    public required long CellsZ { get; init; }
}
