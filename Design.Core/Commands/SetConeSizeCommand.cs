using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0313 item 1 (row B2.16): the new size of a cone in effect, with the fields of CreateCone.
public sealed record SetConeSizeCommand : Command
{
    public override string Name => "SetConeSize";
    public override int SchemaVersion => 1;

    public required Guid ConeId { get; init; }
    public required double Radius { get; init; }
    public required double Height { get; init; }
}
