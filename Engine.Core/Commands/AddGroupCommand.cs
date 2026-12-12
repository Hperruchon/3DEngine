using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0235 items 1 to 3 (phase P18, TASK-0547): adds a group of bodies. MemberIds holds the identifiers of two or more live bodies
// or groups, separated by commas, as CheckInterference takes its bodies. Rigid is true by default.
public sealed record AddGroupCommand : Command
{
    public override string Name => "AddGroup";
    public override int SchemaVersion => 1;

    public required string GroupName { get; init; }
    public required string MemberIds { get; init; }
    public bool Rigid { get; init; } = true;
}
