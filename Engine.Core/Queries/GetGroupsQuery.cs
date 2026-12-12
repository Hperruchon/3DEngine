using Engine.Contracts;

namespace Engine.Core.Queries;

// ADR-0235 item 8 (phase P18, TASK-0547): the groups of bodies of the Document, as GetRequirements gives the requirements.
public sealed record GetGroupsQuery : Query
{
    public override string Name => "GetGroups";
    public override int SchemaVersion => 1;
}

// One group: its record, and Bodies, the live body of each member in the order of Members: null for a member that is a group or
// whose body no live body continues.
public sealed record GroupEntry(Guid Id, string Name, bool Rigid, IReadOnlyList<Guid> Members, IReadOnlyList<Guid?> Bodies, IReadOnlyList<Guid> Joints);

// The result of GetGroups: each group in the order of the log of its AddGroup.
public sealed record GroupsInfo(IReadOnlyList<GroupEntry> Groups);
