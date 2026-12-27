using Design.Contracts.Fasteners;

namespace Design.Core.Fasteners;

// ADR-0255 item 3 (row P19, TASK-0571, Q4 A of 2026-12-18): the table of the screws. Each size has its nominal diameter and the
// pitch of the ISO metric coarse thread (ISO 261). Each head has, for each size that its standard gives, the maximum diameter dk
// and the maximum height k of the head (ISO 4762 plain head, ISO 7380-1, ISO 10642 theoretical dk). ISO 7380-1 and ISO 10642 start
// at M3. The values are in millimetres. ADR-0255 gives the sources and says that a check against the purchased standard is open.
public static class ScrewTable
{
    public sealed record Size(string Name, double Diameter, double Pitch);

    public sealed record Head(double Diameter, double Height);

    // ADR-0875 item 1: the sizes with no sheet in the library. The other sizes come from the sheets.
    public static readonly IReadOnlyList<Size> Sizes =
    [
        new("M2", 2, 0.4),
        new("M2.5", 2.5, 0.45),
        .. new[] { "M3", "M4", "M5", "M6" }.Select(name => new Size(name, ScrewSizes.Nominal("iso-4762", "diameter", name)!.Value, ScrewSizes.Nominal("iso-4762", "pitch", name)!.Value)),
        new("M8", 8, 1.25),
        new("M10", 10, 1.5),
        new("M12", 12, 1.75),
    ];

    private static readonly IReadOnlyDictionary<(string Standard, string Size), Head> NoSheet = new Dictionary<(string, string), Head>
    {
        [(ScrewRecord.SocketHead, "M2")] = new(3.8, 2), [(ScrewRecord.SocketHead, "M2.5")] = new(4.5, 2.5), [(ScrewRecord.SocketHead, "M8")] = new(13, 8),
        [(ScrewRecord.SocketHead, "M10")] = new(16, 10), [(ScrewRecord.SocketHead, "M12")] = new(18, 12), [(ScrewRecord.ButtonHead, "M8")] = new(14, 4.4),
        [(ScrewRecord.ButtonHead, "M10")] = new(17.5, 5.5), [(ScrewRecord.ButtonHead, "M12")] = new(21, 6.6), [(ScrewRecord.Countersunk, "M8")] = new(17.92, 4.96),
        [(ScrewRecord.Countersunk, "M10")] = new(22.4, 6.2), [(ScrewRecord.Countersunk, "M12")] = new(26.88, 7.44),
    };

    // Item 3: the longest length that the table takes.
    public const double MaxLength = 300;

    public static Size? SizeOf(string name) => Sizes.FirstOrDefault(size => size.Name == name);

    // ADR-0256 item 3 (row K18, TASK-0572): the fine series of the clearance holes of ISO 273 for each size with no sheet.
    private static readonly IReadOnlyDictionary<string, double> ClearanceFine = new Dictionary<string, double>(StringComparer.Ordinal)
    {
        ["M2"] = 2.2, ["M2.5"] = 2.7, ["M8"] = 8.4, ["M10"] = 10.5, ["M12"] = 13,
    };

    internal static double ClearanceOf(string size)
        => ClearanceFine.TryGetValue(size, out var hole) ? hole : ScrewSizes.Nominal("iso-273", "hole", $"{size}, fine")!.Value;

    // The classes of a hole on the axis of a screw.
    public const string Clearance = "clearance";
    public const string Tapped = "tapped";
    public const string Overlap = "overlap";

    // ADR-0256 item 3: the class of a hole of the diameter for the size. A hole at least the fine clearance hole of ISO 273 is a
    // clearance hole. A hole from d - 1.5 P to d - 0.5 P, about the tap drill d - P, is a tapped hole. Each other hole is an
    // overlap: the screw cuts the material. The caller gives the fine clearance hole.
    public static string ClassOf(Size size, double hole, double clearance)
    {
        ArgumentNullException.ThrowIfNull(size);
        if (hole >= clearance)
            return Clearance;
        return hole >= size.Diameter - (1.5 * size.Pitch) && hole <= size.Diameter - (0.5 * size.Pitch) ? Tapped : Overlap;
    }

    // The head of the standard for the size, or null when the standard does not give the size.
    public static Head? HeadOf(string standard, string size)
    {
        if (NoSheet.TryGetValue((standard, size), out var head))
            return head;
        if (SheetOf(standard) is not { } sheet || SizeOf(size) is not { } known || ScrewSizes.Nominal(sheet, "head", size) is not { } diameter)
            return null;
        return new Head(diameter, standard == ScrewRecord.Countersunk ? ConeHeight(diameter, known.Diameter) : ScrewSizes.Nominal(sheet, "height", size)!.Value);
    }

    internal static string SheetOf(string standard) => standard switch
    {
        ScrewRecord.SocketHead => "iso-4762",
        ScrewRecord.ButtonHead => "iso-7380-1",
        _ => "iso-10642",
    };

    // The height of a head of 90 degrees. Decimal numbers give the height of the standard with no error of the last digit.
    internal static double ConeHeight(double head, double diameter) => (double)(((decimal)head - (decimal)diameter) / 2);
}
