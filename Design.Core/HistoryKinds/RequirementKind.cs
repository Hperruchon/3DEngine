using Design.Contracts;
using Design.Contracts.Requirements;

namespace Design.Core.HistoryKinds;

// The requirements. ADR-0226 item 5: the record of a requirement is small, so its events carry it.
internal sealed class RequirementKind : RecordKind<RequirementRecord>
{
    public override string Name => "requirement";

    public override string Decisions => "ADR-0226 item 5";

    protected override Dictionary<string, object?> CreatedFields(RequirementRecord requirement) => new()
    {
        ["requirementId"] = requirement.Id,
        ["text"] = requirement.Text,
        ["value"] = requirement.Value,
        ["unit"] = requirement.Unit,
        ["references"] = requirement.References,
        ["status"] = requirement.Status,
        ["verification"] = requirement.Verification,
        // ADR-0254 item 1 (row P13b, TASK-0570): "requirement" or "assumption".
        ["kind"] = requirement.Kind,
        // ADR-0307 item 1 (row B2.4, TASK-0671): null for a requirement with no measure or no source.
        ["measure"] = requirement.Measure,
        ["source"] = requirement.Source,
    };
}
