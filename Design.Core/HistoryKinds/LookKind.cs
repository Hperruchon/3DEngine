using Design.Contracts.Look;

namespace Design.Core.HistoryKinds;

// The look of each body (ADR-0874 item 1).
internal sealed class LookKind : RecordKind<LookRecord>
{
    public override string Name => "look";

    public override string IdField => "bodyId";

    public override bool OneForEachThing => true;

    public override string Decisions => "ADR-0874 item 1";

    protected override Dictionary<string, object?> CreatedFields(LookRecord look) => new()
    {
        [IdField] = look.BodyId,
        ["colour"] = look.Colour,
        ["texture"] = look.Texture,
    };
}
