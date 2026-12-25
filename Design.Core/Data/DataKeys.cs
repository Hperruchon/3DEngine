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

        // A tolerance grade of ISO 286 from 6 to 14. The app has the widths of these grades only.
        Grade,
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
        // ADR-0610 item 3 (row B7.1, TASK-1216): the keys of a print. The four measured numbers are the errors of the sizes that a person measured, so
        // they can be below 0. B15.1 brings the keys of the other processes.
        [DataSheetRecord.Process] = new(StringComparer.Ordinal)
        {
            ["gradeBestInside"] = new("1", Range.Grade),
            ["gradeBestOutside"] = new("1", Range.Grade),
            ["gradeWorstInside"] = new("1", Range.Grade),
            ["gradeWorstOutside"] = new("1", Range.Grade),
            ["insideLow"] = new("mm", Range.Each),
            ["insideHigh"] = new("mm", Range.Each),
            ["outsideLow"] = new("mm", Range.Each),
            ["outsideHigh"] = new("mm", Range.Each),
            ["firstLayer"] = new("mm"),
            ["layer"] = new("mm"),
            ["line"] = new("mm"),
            ["minWall"] = new("mm"),
            ["lipDrop"] = new("mm", Range.ZeroOrMore),
            ["plateX"] = new("mm"),
            ["plateY"] = new("mm"),
            ["plateZ"] = new("mm"),
            ["cornerX"] = new("mm"),
            ["cornerY"] = new("mm"),
        },
    };

    // ADR-0610 item 4 (row B7.1, TASK-1216): the features of the list "errors" of a process. A length has a half width in mm, and a bend has one in
    // degrees.
    private static readonly Dictionary<string, Rule> Features = new(StringComparer.Ordinal)
    {
        ["outside"] = new("mm"),
        ["inside"] = new("mm"),
        ["hole"] = new("mm"),
        ["thickness"] = new("mm"),
        ["depth"] = new("mm"),
        ["bendToEdge"] = new("mm"),
        ["angle"] = new("deg"),
    };

    public static IEnumerable<string> FeatureNames => Features.Keys;

    // The rule of a feature, or null for one that is not in the list.
    public static Rule? Feature(string? name) => name is null ? null : Features.GetValueOrDefault(name);

    public static IEnumerable<string> FamilyNames => Families.Keys;

    public static IEnumerable<string> Of(string family) => Families[family].Keys;

    // The rule of a key, or null for a key that the family does not have.
    public static Rule? Of(string family, string key) => Families[family].GetValueOrDefault(key);
}
