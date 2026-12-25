using Design.Contracts.Data;
using Design.Contracts.Making;
using Design.Core.Queries;
using Design.Values;

namespace Design.Core.Data;

// ADR-0604 item 10 (row B5.4, TASK-1207): which values of a material a body can use. A sheet of a printed material has values with the condition
// "full" and values with the condition "part", which is a filling of 25 % or more. No measure exists below 25 %.
internal static class PrintValues
{
    private const string Part = "part";

    private static readonly DecimalText Least = DecimalText.Read("25")!;

    public static (string? Condition, string? Missing) Of(DataSheetRecord? sheet, string? filling)
    {
        if (sheet is null)
            return (null, MakingMissing.NoMaterial);
        var values = DataValues.InEffect(sheet);
        if (values.Count == 0)
            return (null, MakingMissing.EmptySheet);

        // A filling that is not known uses the values of "part". It can be below 25 %, so registry.md, section 12.1, limits the word of a thick part.
        var isLow = filling is not null and not MakingRecord.Full && Least.IsAbove(DecimalText.Read(filling)!);
        var condition = filling == MakingRecord.Full ? MakingRecord.Full : Part;
        if (values.Any(value => value.Condition == condition))
            return isLow ? (null, MakingMissing.LowFilling) : (condition, null);

        // A material that nobody prints has none of the two conditions, so its filling changes nothing.
        return (null, values.Any(value => value.Condition is MakingRecord.Full or Part) ? MakingMissing.OtherFilling : null);
    }
}
