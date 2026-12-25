using Design.Contracts;
using Design.Contracts.Groups;

namespace Design.Core.HistoryKinds;

// The groups of bodies. ADR-0235 item 5: the record of a group is small, so its event carries it.
internal sealed class GroupKind : RecordKind<GroupRecord>
{
    public override string Name => "group";

    public override string Decisions => "ADR-0235 item 5";

    // A record of this kind never changes.
    public override bool CommandChanges => false;

    protected override Dictionary<string, object?> CreatedFields(GroupRecord group) => new()
    {
        ["groupId"] = group.Id,
        ["name"] = group.Name,
        ["members"] = group.Members,
        ["rigid"] = group.Rigid,
        ["joints"] = group.Joints,
    };
}
