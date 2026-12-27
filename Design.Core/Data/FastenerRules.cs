using System.Globalization;
using Design.Contracts.Data;

namespace Design.Core.Data;

// ADR-0873 (row B11.2, TASK-1731): the rules between the values of a sheet of screws, nuts, washers, inserts or clearance holes. A wrong number of a
// table gives a hole or a pocket that does not fit, so the reader refuses the sheet with the line of the value.
// SetDataValue does not pass here: ScrewSizes runs the rules on the values that a person typed, with no lines (ADR-0875).
internal static class FastenerRules
{
    private static readonly string[] Kinds = ["screw", "nut", "washer", "insert", "hole"];

    // The smallest corners of a hexagon are 1.155 x its flats when it is perfect. The standards permit a little less, and never less than this.
    private const double CornersOfFlats = 1.10;

    public static void Check(string? kind, string? maker, string? reference, IReadOnlyList<DataValue> values, IReadOnlyList<int>? lines)
    {
        if (!Kinds.Contains(kind))
            throw new DataSheetText.FaultException($"The kind '{kind}' of a fastener is not one of: {string.Join(", ", Kinds)}.");
        if (kind == "insert" && (string.IsNullOrWhiteSpace(maker) || string.IsNullOrWhiteSpace(reference)))
            throw new DataSheetText.FaultException("An insert has no standard, so its sheet needs the maker and the reference of the model.");
        var previous = -1;
        for (var i = 0; i < values.Count; i++)
        {
            switch (values[i].Key)
            {
                case "corners" when !(Smallest(values[i]) >= CornersOfFlats * Of(values[i], "flats", Smallest).Min()):
                    throw Fault(i, "the smallest corners must be at least 1.10 x the smallest flats of the same size, and the sheet must give those flats.");
                case "head" when !(Smallest(values[i]) > Of(values[i], "diameter", Largest).Max()):
                    throw Fault(i, "the smallest head must be larger than the diameter of the same size, and the sheet must give that diameter.");
                case "length" when kind == "screw":
                    if (previous >= 0 && !(Smallest(values[i]) > Smallest(values[previous]) && Largest(values[i]) > Largest(values[previous])))
                        throw Fault(i, "each length must be larger than the length before it.");
                    previous = i;
                    break;
            }
        }

        // The numbers of another key of the same size. With no number, Min and Max give null. A comparison with null is false, so a sheet without that number is refused.
        IEnumerable<double?> Of(DataValue value, string key, Func<DataValue, double?> side) =>
            values.Where(other => other.Key == key && Size(other) == Size(value)).Select(side);

        DataSheetText.FaultException Fault(int i, string rule) =>
            new($"{(lines is null ? "The" : $"Line {lines[i].ToString(CultureInfo.InvariantCulture)}, the")} key '{values[i].Key}' with the condition '{values[i].Condition}': {rule}");
    }

    // "M4, fine" has the size "M4".
    private static string? Size(DataValue value) => value.Condition?.Split(',')[0].Trim();

    private static double? Smallest(DataValue value) => DataValues.Numbers(value, "mm") is var n ? n.Low ?? n.Value ?? n.High : null;

    private static double? Largest(DataValue value) => DataValues.Numbers(value, "mm") is var n ? n.High ?? n.Value ?? n.Low : null;
}
