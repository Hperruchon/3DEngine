using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0226 item 6 (phase P13a, TASK-0538): sets the status of a requirement. Date, Result and Note are for the status
// "verified" only (item 4).
public sealed record SetRequirementStatusCommand : Command
{
    public override string Name => "SetRequirementStatus";
    public override int SchemaVersion => 1;

    public required Guid RequirementId { get; init; }
    public required string Status { get; init; }
    public string? Date { get; init; }
    public string? Result { get; init; }
    public string? Note { get; init; }
}
