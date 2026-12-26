using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0813 item 9 (row S5.6, TASK-1635): the words of the electric parts and of their connections.
public sealed record CheckElectricQuery : Query
{
    public override string Name => "CheckElectric";
    public override int SchemaVersion => 1;
}

// A number that a sheet or a person must give. The key is the one of the sheet, such as "ohmHigh", or "length", "wireSheet" and "voltage" for the wiring.
// Subject is the component, the connection or the cable, or null for the length of each wire that has none.
public sealed record ElectricInput(string Key, Guid? Subject);

// One line of the check. Kind is also the key of its text. Verdict is "good", "depends", "refused" or "not-verified". SubjectKind is "component", "connection",
// "cable" or "project". Situation says for what the word holds, such as "all-blocked". Value is what the calculation gives, and Low and High are what is permitted.
// When LimitOf is present, Limit is the highest value of this number, which nobody knows, with which the line passes. Inputs holds what limits the word.
public sealed record ElectricLine(
    string Kind, string Verdict, Guid? Subject, string SubjectKind, string? Pin, string? Situation, double? Value, double? Low, double? High, double? Limit, ElectricInput? LimitOf, string? Unit,
    IReadOnlyList<ElectricInput> Inputs);

// The verdict is the one of the worst line, and "not-verified" when there is no line. The key changes when a number of the calculation changes.
public sealed record ElectricReport(string Verdict, IReadOnlyList<ElectricLine> Lines, string AmbientCelsius, bool AmbientIsDefault, string Key);
