using Design.Contracts.Wiring;

namespace Design.Core.HistoryKinds;

internal sealed class WirePathKind : RecordKind<WirePathRecord>
{
    public override string Name => "wire-path";
    public override string IdField => "wirePathId";
    public override string Decisions => "ADR-0834 item 1";

    public override bool Same(WirePathRecord before, WirePathRecord after)
        => before with { ConnectionIds = after.ConnectionIds, Points = after.Points } == after
            && before.ConnectionIds.SequenceEqual(after.ConnectionIds) && before.Points.SequenceEqual(after.Points);

    protected override Dictionary<string, object?> CreatedFields(WirePathRecord path) => new()
    {
        ["wirePathId"] = path.Id,
        ["connectionIds"] = path.ConnectionIds,
        ["points"] = path.Points,
        ["bendRadius"] = path.BendRadius,
        ["slack"] = path.Slack,
    };
}
