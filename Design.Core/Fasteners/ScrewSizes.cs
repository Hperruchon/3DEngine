using System.Globalization;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Fasteners;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Values;
using Design.Values.Library;

namespace Design.Core.Fasteners;

// ADR-0875 (row B11.3, TASK-1736): the real sizes of a screw, on the side that is worst for the check. Head has the largest diameter and height, Bearing the
// smallest diameter of the face under it, Shortest and Longest the limits of the length, and Clearance the fine hole of ISO 273. The sheet of the project comes first,
// then the sheet of the library. Doubt says which size is missing, unconfirmed or against a rule. The nominal size of ScrewTable then takes its place, and the check never says pass.
internal sealed record ScrewSizes(ScrewTable.Head Head, double Bearing, double Shortest, double Longest, double Clearance, string? Doubt)
{
    private static readonly IReadOnlyList<DataSheetText.Content> Library =
        [.. SheetLibrary.Texts().Select(text => DataSheetText.Read(text).Sheet!).Where(sheet => sheet.Family == DataSheetRecord.Fastener)];

    // The value of a sheet of the library in mm: the value, or the only limit that the standard gives.
    internal static double? Nominal(string sheet, string key, string condition)
        => Library.First(item => item.Key == sheet).Values.FirstOrDefault(value => value.Key == key && value.Condition == condition) is { } found
            ? DataValues.Numbers(found, "mm") is var n ? n.Value ?? n.High ?? n.Low : null
            : null;

    public static ScrewSizes Of(Document document, ScrewRecord screw)
    {
        var size = ScrewTable.SizeOf(screw.Size)!;
        var nominal = ScrewTable.HeadOf(screw.Head, screw.Size)!;
        var countersunk = screw.Head == ScrewRecord.Countersunk;
        string? doubt = null;
        var name = ScrewTable.SheetOf(screw.Head);
        var values = Values(name);
        var holes = Values("iso-273");

        // The size has its diameter and its pitch in its name. Another number is another screw.
        Same("diameter", size.Diameter);
        if (screw.Head == ScrewRecord.SocketHead || values.Any(value => value.Key == "pitch"))
            Same("pitch", size.Pitch);
        var largest = Side(values, name, "head", size.Name, n => n.High) ?? nominal.Diameter;
        var smallest = countersunk ? largest : Side(values, name, "head", size.Name, n => n.Low) ?? nominal.Diameter;
        var height = countersunk ? ScrewTable.ConeHeight(largest, size.Diameter) : Side(values, name, "height", size.Name, n => n.High) ?? nominal.Height;
        var bearing = countersunk ? largest : Side(values, name, "bearingFace", size.Name, n => n.Low) ?? nominal.Diameter;
        var length = screw.Length.ToString("0.###", CultureInfo.InvariantCulture);
        var shortest = Side(values, name, "length", length, n => n.Low);
        var longest = Side(values, name, "length", length, n => n.High);
        var clearance = Side(holes, "iso-273", "hole", $"{size.Name}, fine", n => n.Low ?? n.Value) ?? ScrewTable.ClearanceOf(size.Name);
        if (!(largest > size.Diameter && bearing > size.Diameter && bearing <= smallest && smallest <= largest))
            doubt ??= $"The face under the head in the sheet '{name}' is not between the diameter of the screw and its smallest head.";
        if (largest < nominal.Diameter || height < nominal.Height)
            doubt ??= $"The largest head in the sheet '{name}' is smaller than the head of the standard, so it is not this screw.";
        if (shortest > screw.Length || longest < screw.Length || shortest > longest)
            doubt ??= $"The limits of the length '{length}' in the sheet '{name}' break a rule: the length must be between them.";
        if (!(clearance > size.Diameter))
            doubt ??= $"The hole of the sheet 'iso-273' for {size.Name} is not larger than the screw.";
        return new ScrewSizes(new ScrewTable.Head(largest, height), bearing, shortest ?? screw.Length, longest ?? screw.Length, clearance, doubt);

        // A sheet of the project went through no rule when a person typed one of its values, so the rules run here.
        IReadOnlyList<DataValue> Values(string key)
        {
            if (DataSheetResults.All(document).Where(item => item.Family == DataSheetRecord.Fastener && item.Key == key).MaxBy(item => item.Version) is not { } own)
                return Library.First(item => item.Key == key).Values;
            var typed = DataValues.InEffect(own).OrderBy(value => value.Key == "length" ? Number(value.Condition) : 0).ToList();
            try
            {
                var read = DataSheetText.Read(own.Text).Sheet!;
                if (read.Kind != (key == "iso-273" ? "hole" : "screw"))
                    doubt ??= $"The sheet '{key}' of the project is not a sheet of this kind: {read.Kind}.";
                FastenerRules.Check(read.Kind, null, read.Reference, typed, null);
            }
            catch (DataSheetText.FaultException fault)
            {
                doubt ??= $"The sheet '{key}' of the project breaks a rule. {fault.Message}";
            }

            return typed;
        }

        void Same(string key, double expected)
        {
            if (Side(values, name, key, size.Name, n => n.Value) is { } given && given != expected)
                doubt ??= $"The sheet '{name}' gives another {key} than {size.Name} has.";
        }

        // One side of one value. An absent side and a value that only one source gives leave a doubt.
        double? Side(IReadOnlyList<DataValue> from, string sheet, string key, string condition, Func<LowHigh, double?> side)
        {
            var found = from.FirstOrDefault(value => value.Key == key && value.Condition == condition);
            var numbers = found is null ? null : DataValues.Numbers(found, "mm");
            var number = numbers is null ? null : side(numbers);
            if (number is null)
                doubt ??= $"The sheet '{sheet}' does not give the limit of the {key} for '{condition}', so the check uses the nominal size.";
            else if (numbers!.State < ValueState.Chosen)
                doubt ??= $"The {key} for '{condition}' in the sheet '{sheet}' is not confirmed.";
            return number;
        }
    }

    private static double Number(string? text)
        => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : double.MaxValue;
}
