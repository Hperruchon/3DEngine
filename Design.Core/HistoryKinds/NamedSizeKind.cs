using Design.Contracts.Sizes;

namespace Design.Core.HistoryKinds;

// A named size (ADR-0878).
internal sealed class NamedSizeKind : RecordKind<NamedSizeRecord>
{
    public override string Name => "named-size";

    public override string IdField => "namedSizeId";

    public override string Decisions => "ADR-0878";

    protected override Dictionary<string, object?> CreatedFields(NamedSizeRecord size) => new()
    {
        [IdField] = size.Id,
        ["name"] = size.Name,
        ["formula"] = size.Formula,
        ["kind"] = size.Kind,
    };
}
