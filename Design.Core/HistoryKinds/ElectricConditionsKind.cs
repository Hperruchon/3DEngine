using Design.Contracts.Wiring;

namespace Design.Core.HistoryKinds;

internal sealed class ElectricConditionsKind : RecordKind<ElectricConditionsRecord>
{
    public override string Name => "electric-conditions";
    public override string IdField => "conditionsId";

    public override bool CommandRemoves => false;
    public override string Decisions => "ADR-0813 item 3";

    protected override Dictionary<string, object?> CreatedFields(ElectricConditionsRecord record) => new()
    {
        ["conditionsId"] = record.Id,
        ["ambientCelsius"] = record.AmbientCelsius,
        ["wantedMinutes"] = record.WantedMinutes,
    };
}
