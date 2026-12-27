using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0197 item 2 (phase P14, TASK-0494): sets the role of a live body: print, context, excluded or bought (ADR-0876 item 5). The role changes no geometry.
public sealed record SetBodyRoleCommand : Command
{
    public override string Name => "SetBodyRole";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public required string Role { get; init; }
}
