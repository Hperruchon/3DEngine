using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0255 item 2 (row P19, TASK-0571): removes a screw. No body changes.
public sealed record RemoveScrewCommand : Command
{
    public override string Name => "RemoveScrew";
    public override int SchemaVersion => 1;

    public required Guid ScrewId { get; init; }
}
