using Design.Contracts.Fasteners;

namespace Design.Core.HistoryKinds;

internal sealed class FasteningKind : RecordKind<FasteningRecord>
{
    public override string Name => "fastening";

    public override string Decisions => "ADR-0881 item 1";

    // A record of this kind never changes: SetFastening changes the pieces, and SetHole the holes.
    public override bool CommandChanges => false;

    protected override Dictionary<string, object?> CreatedFields(FasteningRecord fastening) => new()
    {
        ["fasteningId"] = fastening.Id,
        ["hold"] = fastening.Hold,
        ["headBodyId"] = fastening.HeadBodyId,
        ["holdBodyId"] = fastening.HoldBodyId,
        ["hardwareIds"] = fastening.HardwareIds,
        ["cutIds"] = fastening.CutIds,
    };
}
