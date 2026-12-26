namespace Design.Contracts.Wiring;

// ADR-0813 item 2 (row S5.6, TASK-1635): a person looked at the order of the pins of one plug. OwnerId is a component, with a connector of its sheet, or a cable,
// with no connector. SheetId is the sheet at that time: with another sheet the look proves nothing.
public sealed record PinOrderRecord(Guid Id, Guid OwnerId, string? ConnectorId, Guid SheetId, string Method, string Date, string? Note) : IDesignRecord
{
    public const string Sheet = "sheet";
    public const string Marking = "marking";
    public const string Meter = "meter";
}
