using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0805 item 1 (row S3.1, TASK-1622): gives the mass of a body, in g. Each number is a decimal text, so it comes back as typed. No field at all
// removes the mass.
public sealed record SetBodyMassCommand : Command
{
    public override string Name => "SetBodyMass";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public string? Mass { get; init; }
    public string? MassLow { get; init; }
    public string? MassHigh { get; init; }
    public string? State { get; init; }
    public string? Source { get; init; }
}
