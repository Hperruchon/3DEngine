using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0226 item 6 (phase P13a, TASK-0538): removes a requirement. A new text or a new value is a removal and an addition.
public sealed record RemoveRequirementCommand : Command
{
    public override string Name => "RemoveRequirement";
    public override int SchemaVersion => 1;

    public required Guid RequirementId { get; init; }
}
