namespace Design.Core.Data;

// ADR-0812 item 5 (row S5.5, TASK-1634): the parts of the sheet of a component that are not values. Each number is a decimal text in the unit that the member has, and
// null is a number that is not known. State and Source are for the numbers of the same line, and a line with a number has the two.
public sealed record SheetParts(IReadOnlyList<SheetConnector> Connectors, IReadOnlyList<SheetPin> Pins, IReadOnlyList<SheetLink> Links, IReadOnlyList<SheetTable> Tables, IReadOnlyList<SheetForm> Shape);

// One plug. PinIds is in the order of the plug, seen from ViewSide: "mating" or "wire".
public sealed record SheetConnector(
    string Id, string? Name, string? Family, IReadOnlyList<string> PinIds, string? ViewSide, string? ContactOhmMax, string? ContactAmpMax, bool? Removable, string? State, string? Source)
{
    public SheetPlug? Plug { get; init; }
}

// ADR-0828 item 1 (row S5.12, TASK-1661): the mounted plug, in mm, in the frame of the part. X, Y and Z are the centre of its end at the part. Out is its way out and Up is the side
// of its height, each one of "+x", "-x", "+y", "-y", "+z" and "-z". Length is along the way out. A null is not known.
public sealed record SheetPlug(string? X, string? Y, string? Z, string? Out, string? Up, string? Length, string? Width, string? Height);

// One pin. ConnectorId is the plug that has the pin in its list, or null for a wire that leaves the part. AmpsMaxAll is for all the pins together.
public sealed record SheetPin(
    string Id, string? Number, string? Name, string Role, string? ConnectorId, string? VoltsMin, string? VoltsMax, string? AmpsMax, string? AmpsMaxAll, string? LowInMax, string? HighInMin,
    string? LowOutMax, string? HighOutMin, string? PullUpOhm, string? AddressDefault, IReadOnlyList<string> AddressChoices, string? State, string? Source);

// The current goes through the part from one pin to another one.
public sealed record SheetLink(string FromPin, string ToPin, string? Ohm, string? AmpMax, string? State, string? Source);

// A cell of a row is a decimal text in the unit of its column, or an empty text for a number that is not known. Condition is the voltage of the curve of a stepper, such as "24 V".
public sealed record SheetTable(string Key, IReadOnlyList<SheetColumn> Columns, IReadOnlyList<IReadOnlyList<string>> Rows, string State, string Source, string? Condition = null);

public sealed record SheetColumn(string Key, string Unit);

// ADR-0409 item 1 (row S5.11, TASK-0825): one form of the shape of the part, in mm, in the frame of the part. X, Y and Z are its centre. A box has three sizes. A cylinder has an
// axis ("x", "y" or "z"), a diameter and a height. A hole has an axis and a diameter: it goes through all the part, so it has no height and no place along its axis.
public sealed record SheetForm(
    string Form, string? X, string? Y, string? Z, string? SizeX, string? SizeY, string? SizeZ, string? Axis, string? Diameter, string? Height, string State, string Source)
{
    public const string Box = "box";
    public const string Cylinder = "cylinder";
    public const string Hole = "hole";
}
