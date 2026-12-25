namespace Design.Contracts.Data;

// ADR-0604 item 1 (row B2.1, TASK-1205): one value of a data sheet, as a person typed it. Value is the typical or the only number, and Low and
// High are the two sides that are sure. Each number is a decimal text, so it comes back exactly. Text is a value that is not a number. A member
// that is not known is null, and never 0. State is one of the nine words of Design.Values, and Source says where the value comes from.
public sealed record DataValue(
    string Key, string? Value, string? Low, string? High, string? Text, string Unit, string? Condition, string State, string Source, string? Date);
