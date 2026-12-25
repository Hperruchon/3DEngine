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
        if (filling == MakingRecord.Full)
            return (MakingRecord.Full, null);

        // A filling that is not known uses the values of a filling of 25 % or more: their low side is the weaker one (registry.md, section 12.1).
        return filling is not null && Least.IsAbove(DecimalText.Read(filling)!)
            ? (null, DataValues.InEffect(sheet).Any(value => value.Condition is MakingRecord.Full or Part) ? MakingMissing.LowFilling : null)
            : (Part, null);
    }
}
