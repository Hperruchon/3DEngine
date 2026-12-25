using Design.Contracts;
using Design.Contracts.Fasteners;

namespace Design.Core.HistoryKinds;

// The screws (ADR-0255 item 2).
internal sealed class ScrewKind : RecordKind<ScrewRecord>
{
    public override string Name => "screw";

    public override string Decisions => "ADR-0255 item 2";

    // A record of this kind never changes.
    public override bool CommandChanges => false;

    protected override Dictionary<string, object?> CreatedFields(ScrewRecord screw) => new()
    {
        ["screwId"] = screw.Id,
        ["size"] = screw.Size,
        ["length"] = screw.Length,
        ["head"] = screw.Head,
        ["bodyId"] = screw.BodyId,
        ["hole"] = screw.Hole,
        ["seat"] = screw.Seat,
    };
}
