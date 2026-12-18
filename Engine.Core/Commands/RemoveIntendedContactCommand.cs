using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0254 item 2 (row P13b, TASK-0570): removes an intended contact. No body changes.
public sealed record RemoveIntendedContactCommand : Command
{
    public override string Name => "RemoveIntendedContact";
    public override int SchemaVersion => 1;

    public required Guid ContactId { get; init; }
}
