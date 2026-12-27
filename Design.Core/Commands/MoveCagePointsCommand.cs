using Design.Contracts;

namespace Design.Core.Commands;

/// <summary>
/// Section 8 of forme-libre: the points of the cage move together, in mm.
/// Points is a list of numbers, as "3,8,9": an edge or a face of the cage is the list of its points. Mirror is "", "x", "y" or "xy".
/// </summary>
public sealed record MoveCagePointsCommand : Command
{
    public override string Name => "MoveCagePoints";
    public override int SchemaVersion => 1;

    public required Guid FeatureId { get; init; }
    public required string Points { get; init; }
    public required double Dx { get; init; }
    public required double Dy { get; init; }
    public required double Dz { get; init; }
    public string Mirror { get; init; } = "";
}
