using Design.Contracts.Data;

namespace Design.Core.Data;

// ADR-0604 item 4 (row B2.1, TASK-1205): the closed list of the keys of each family of data sheets. A family with no line here is refused: the
// row that brings the first sheet of a family adds its lines, and the reader of the members that only this family has.
internal static class DataKeys
{
    // The numbers that a key takes.
    internal enum Range
    {
        AboveZero,
        ZeroOrMore,
        Each,
    }

    // Unit is one unit of the dimension of the key. The range is for the number in this unit. Unit is null for a key whose value is a text.
    internal sealed record Rule(string? Unit, Range Range = Range.AboveZero);

    private static readonly Dictionary<string, Dictionary<string, Rule>> Families = new(StringComparer.Ordinal)
    {
        [DataSheetRecord.Material] = new(StringComparer.Ordinal)
        {
            ["density"] = new("kg/m3"),
            ["stiffnessInPlane"] = new("MPa"),
            ["stiffnessAcross"] = new("MPa"),
            ["stiffnessBending"] = new("MPa"),
            ["strengthInPlane"] = new("MPa"),
            ["strengthAcross"] = new("MPa"),
            ["strengthSlip"] = new("MPa"),
            ["sideContraction"] = new("1"),
            ["loadFactor"] = new("1"),
            ["partFactor"] = new("1"),
            ["strainMany"] = new("1"),
            ["strainBreak"] = new("1"),
            ["moistureLow"] = new("1", Range.ZeroOrMore),
            ["moistureHigh"] = new("1", Range.ZeroOrMore),
            ["shrinkTangential"] = new("1", Range.ZeroOrMore),
            ["shrinkRadial"] = new("1", Range.ZeroOrMore),
            ["shrinkAlong"] = new("1", Range.ZeroOrMore),
            // In kelvins, so a temperature below the freezing point of water is permitted.
            ["softening"] = new("K"),
            ["useUpTo"] = new("K"),
            // Some materials become shorter when they are warm.
            ["expansion"] = new("1/K", Range.Each),
            ["colour"] = new(null),
        },
        // Row B5.4 (TASK-1207): the catch needs the friction before the ground of S7.5.
        [DataSheetRecord.SurfacePair] = new(StringComparer.Ordinal)
        {
            ["friction"] = new("1", Range.ZeroOrMore),
            ["bounce"] = new("1", Range.ZeroOrMore),
        },
    };

    public static IEnumerable<string> FamilyNames => Families.Keys;

    public static IEnumerable<string> Of(string family) => Families[family].Keys;

    // The rule of a key, or null for a key that the family does not have.
    public static Rule? Of(string family, string key) => Families[family].GetValueOrDefault(key);
}
