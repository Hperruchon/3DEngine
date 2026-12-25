using Design.Contracts;
using Design.Contracts.Requirements;

namespace Design.Core.HistoryKinds;

// The intended contacts that no joint declares (ADR-0254 item 3).
internal sealed class ContactKind : RecordKind<IntendedContactRecord>
{
    public override string Name => "contact";

    public override string Decisions => "ADR-0254 item 3";

    // A record of this kind never changes.
    public override bool CommandChanges => false;

    protected override Dictionary<string, object?> CreatedFields(IntendedContactRecord contact) => new()
    {
        ["contactId"] = contact.Id,
        ["bodyA"] = contact.BodyA,
        ["bodyB"] = contact.BodyB,
        ["note"] = contact.Note,
    };
}
