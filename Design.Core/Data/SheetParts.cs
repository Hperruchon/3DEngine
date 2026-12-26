namespace Design.Core.Data;

// ADR-0812 item 5 (row S5.5, TASK-1634): the parts of the sheet of a component that are not values. Each number is a decimal text in the unit that the member has, and
// null is a number that is not known. State and Source are for the numbers of the same line, and a line with a number has the two.
public sealed record SheetParts(IReadOnlyList<SheetConnector> Connectors, IReadOnlyList<SheetPin> Pins, IReadOnlyList<SheetLink> Links, IReadOnlyList<SheetTable> Tables);

// One plug. PinIds is in the order of the plug, seen from ViewSide: "mating" or "wire".
public sealed record SheetConnector(
    string Id, string? Name, string? Family, IReadOnlyList<string> PinIds, string? ViewSide, string? ContactOhmMax, string? ContactAmpMax, bool? Removable, string? State, string? Source);

// One pin. ConnectorId is the plug that has the pin in its list, or null for a wire that leaves the part. AmpsMaxAll is for all the pins together.
public sealed record SheetPin(
    string Id, string? Number, string? Name, string Role, string? ConnectorId, string? VoltsMin, string? VoltsMax, string? AmpsMax, string? AmpsMaxAll, string? LowInMax, string? HighInMin,
    string? LowOutMax, string? HighOutMin, string? PullUpOhm, string? AddressDefault, IReadOnlyList<string> AddressChoices, string? State, string? Source);

// The current goes through the part from one pin to another one.
public sealed record SheetLink(string FromPin, string ToPin, string? Ohm, string? AmpMax, string? State, string? Source);

// A cell of a row is a decimal text in the unit of its column, or an empty text for a number that is not known.
public sealed record SheetTable(string Key, IReadOnlyList<SheetColumn> Columns, IReadOnlyList<IReadOnlyList<string>> Rows, string State, string Source);

public sealed record SheetColumn(string Key, string Unit);
