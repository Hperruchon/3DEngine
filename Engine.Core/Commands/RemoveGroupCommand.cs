using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0235 item 6 (phase P18, TASK-0547): removes a group of bodies and the joints that its AddGroup made. No body moves.
// BodyGroupId is the parameter groupId; Command.GroupId is the group of the commands of a proposal.
public sealed record RemoveGroupCommand : Command
{
    public override string Name => "RemoveGroup";
    public override int SchemaVersion => 1;

    public required Guid BodyGroupId { get; init; }
}
