using Design.Core;
using Design.Core.Data;
using Design.Values;
using Design.Values.Library;

namespace Design.Tests.Data;

// ADR-0873 (row B11.2, TASK-1731): the sheets of the screws, nuts, washers, inserts and tools.
public sealed class FastenerSheetTests
{
    // One bad sheet for each rule. The first value is on line 2 of the text, and the second is on line 3.
    [Theory]
    [InlineData("screw", "head|M5|8.28|8.72", "diameter|M5|5|4", "Line 3")]
    [InlineData("nut", "flats|M5|7.78|8", "corners|M5|8.55|", "Line 3, the key 'corners'")]
    [InlineData("nut", "flats|M4|6.78|7", "corners|M5|8.79|", "Line 3, the key 'corners'")]
    [InlineData("screw", "diameter|M5|5|5", "head|M5, smallest|5|", "Line 3, the key 'head'")]
    [InlineData("screw", "diameter|M4|4|4", "head|M5|8.28|8.72", "Line 3, the key 'head'")]
    [InlineData("screw", "length|10|9.71|10.29", "length|8|7.71|8.29", "Line 3, the key 'length'")]
    [InlineData("insert", "hole|M4|5.6|", "wall|M4|2.1|", "needs the maker")]
    [InlineData("rivet", "hole|M4|5.6|", "wall|M4|2.1|", "The kind 'rivet'")]
    public void A_Bad_Sheet_Is_Refused_With_Its_Line(string kind, string first, string second, string words)
    {
        var (sheet, code, fault) = DataSheetText.Read(
            $$"""{"format":1,"family":"fastener","kind":"{{kind}}","key":"k","version":1,"name":"N","values":[""" + $"\n{Line(first)},\n{Line(second)}]}}");
        Assert.Null(sheet);
        Assert.Equal(DiagnosticCodes.DataSheetInvalid, code);
        Assert.Contains(words, fault, StringComparison.Ordinal);

        static string Line(string value)
        {
            var part = value.Split('|');
            var high = part[3].Length > 0 ? $"\"high\":\"{part[3]}\"," : "";
            return $$"""{"key":"{{part[0]}}","condition":"{{part[1]}}","low":"{{part[2]}}",{{high}}"unit":"mm","state":"standard","source":"T","date":"2026-12-24"}""";
        }
    }

    // The tables of section 4.1 of docs/design/sheets/vis-montage.md, typed a second time by size. A column is "low value high" of one value.
    [Theory]
    [InlineData("iso-4762", "head", "5.32 5.50 5.68|6.78 7.00 7.22|8.28 8.50 8.72|9.78 10.00 10.22", ValueState.Standard)]
    [InlineData("iso-4762", "keyDepth", "1.3 - -|2 - -|2.5 - -|3 - -", ValueState.Standard)]
    [InlineData("iso-7380-1", "head", "- - 5.7|- - 7.6|- - 9.5|- - 10.5", ValueState.Standard)]
    [InlineData("iso-7380-1", "keyDepth", "1.04 - -|1.3 - -|1.56 - -|2.08 - -", ValueState.Standard)]
    [InlineData("iso-10642", "keyDepth", "1.1 - -|1.4 - -|1.75 - -|2.2 - -", ValueState.Unconfirmed)] // DAT-117: 1.75 of M5 is below 1.8, and it is not confirmed.
    [InlineData("iso-4017", "height", "- - 2.2|- - 3|- - 3.74|- - 4.24", ValueState.Unconfirmed)]
    [InlineData("iso-4032", "flats", "5.32 - 5.50|6.78 - 7.00|7.78 - 8.00|9.78 - 10.00", ValueState.Standard)]
    [InlineData("iso-4032", "corners", "6.01 - -|7.66 - -|8.79 - -|11.05 - -", ValueState.Standard)]
    [InlineData("iso-4032", "height", "2.15 - 2.4|2.9 - 3.2|4.4 - 4.7|4.9 - 5.2", ValueState.Standard)]
    [InlineData("iso-7089", "outside", "- 7 -|- 9 -|- 10 -|- 12 -", ValueState.Standard)]
    [InlineData("iso-7089", "outside, smallest", "6.64 - -|8.64 - -|9.64 - -|11.57 - -", ValueState.Unconfirmed)]
    [InlineData("iso-273", "hole, medium", "- 3.4 -|- 4.5 -|- 5.5 -|- 6.6 -", ValueState.Standard)]
    [InlineData("insert-ruthex-rx", "hole", "- 4.0 -|- 5.6 -|- 6.4 -|- 8.0 -", ValueState.Sheet)] // DAT-118: two makers, two holes.
    [InlineData("insert-ruthex-rx", "wall", "1.6 - -|2.1 - -|2.6 - -|3.3 - -", ValueState.Sheet)]
    [InlineData("insert-albany-county", "hole", "- 4.0 -|- 5.3 -|- 6.4 -|- 7.6 -", ValueState.Sheet)]
    [InlineData("insert-albany-county", "wall", "0.95 - -|1.25 - -|1.45 - -|1.55 - -", ValueState.Sheet)]
    [InlineData("iso-2936", "armShort", "- - 18|- - 20.5|- - 23|- - 29|- - 33", ValueState.Standard)]
    [InlineData("iso-2936", "armLong", "- - 52|- - 58.5|- - 66|- - 74|- - 85", ValueState.Standard)]
    public void A_Table_Reads_Back(string key, string column, string cells, ValueState state)
    {
        var sheet = SheetLibrary.Texts().Select(text => DataSheetText.Read(text).Sheet!).Single(one => one.Key == key);
        string[] sizes = key == "iso-2936" ? ["2", "2.5", "3", "4", "5"] : ["M3", "M4", "M5", "M6"];
        var (name, qualifier) = column.Split(',') is [var a, var b] ? (a, "," + b) : (column, "");
        var read = sizes.Select(size => sheet.Values.Single(value => value.Key == name && value.Condition == size + qualifier)).ToList();
        Assert.Equal(cells, string.Join('|', read.Select(value => $"{value.Low ?? "-"} {value.Value ?? "-"} {value.High ?? "-"}")));
        Assert.All(read, value => Assert.Equal(state, ValueStates.Read(value.State)));
    }
}
