using Design.Contracts.Sizes;

namespace Design.Core.HistoryKinds;

// The formula of one field of a step (ADR-0878).
internal sealed class SizeLinkKind : RecordKind<SizeLinkRecord>
{
    public override string Name => "size-link";

    public override string IdField => "linkId";

    public override bool OneForEachThing => true;

    public override string Decisions => "ADR-0878";

    protected override Dictionary<string, object?> CreatedFields(SizeLinkRecord link) => new()
    {
        [IdField] = link.Id,
        ["targetId"] = link.TargetId,
        ["field"] = link.Field,
        ["formula"] = link.Formula,
    };
}
