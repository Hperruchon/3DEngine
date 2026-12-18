using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0262 item 2 (phase P20a, TASK-0578): makes an instance of a live body. The instance is a new body with the shape of its
// source in the frame of the source, at its own placement: the turn of the quaternion (Qw, Qx, Qy, Qz) and the offset
// (Dx, Dy, Dz), as PlaceBody gives them. The instance has no geometry of its own; it follows each change of the shape of its
// source. The log holds the seven numbers and no angle (CLAUDE.md, determinism rule 2).
public sealed record AddInstanceCommand : Command
{
    public override string Name => "AddInstance";
    public override int SchemaVersion => 1;

    public required Guid SourceId { get; init; }
    public required double Qw { get; init; }
    public required double Qx { get; init; }
    public required double Qy { get; init; }
    public required double Qz { get; init; }
    public required double Dx { get; init; }
    public required double Dy { get; init; }
    public required double Dz { get; init; }

    // The placement that the command gives.
    public BodyPlacement Placement => new(Qw, Qx, Qy, Qz, Dx, Dy, Dz);
}
