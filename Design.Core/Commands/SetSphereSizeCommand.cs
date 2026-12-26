using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0313 item 1 (row B2.16): the new size of a sphere in effect, with the field of CreateSphere.
public sealed record SetSphereSizeCommand : Command
{
    public override string Name => "SetSphereSize";
    public override int SchemaVersion => 1;

    public required Guid SphereId { get; init; }
    public required double Radius { get; init; }
}
