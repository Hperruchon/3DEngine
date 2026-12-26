namespace Design.Contracts.Wiring;

// ADR-0813 item 3 (row S5.6, TASK-1635): the conditions of the electric check, one record in a project. The two numbers are decimal texts: the air in degrees Celsius,
// and the minutes that a battery must last, or null when nobody asks for a time.
public sealed record ElectricConditionsRecord(Guid Id, string AmbientCelsius, string? WantedMinutes) : IDesignRecord;
