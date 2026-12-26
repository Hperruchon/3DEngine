using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0813 item 3 (row S5.6, TASK-1635): sets the air and the wanted minutes of the electric check.
public sealed record SetElectricConditionsCommand : Command
{
    public override string Name => "SetElectricConditions";
    public override int SchemaVersion => 1;

    public required string AmbientCelsius { get; init; }
    public string? WantedMinutes { get; init; }
}
