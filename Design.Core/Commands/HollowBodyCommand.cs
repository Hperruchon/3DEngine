using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0607 item 1 (row B4.1, TASK-1210): the space and the walls of a box or of a cylinder, as one step of the log. OpenFaces is one text with the
// name of each open face and "|" between two names. A name is that of the first command of the body: "+x", "-x", "+y", "-y", "+z", "-z" for a box
// and "+z", "-z" for a cylinder. Keep says which part of the body stays: "outside", and the space is the body less the walls, or "inside", and the
// body becomes the space with the walls around it. The command consumes the body and makes a new body. The record holds the inputs only.
public sealed record HollowBodyCommand : Command
{
    public const string Inside = "inside";
    public const string Outside = "outside";

    public override string Name => "HollowBody";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public required double Thickness { get; init; }
    public required string OpenFaces { get; init; }
    public required string Keep { get; init; }
}
