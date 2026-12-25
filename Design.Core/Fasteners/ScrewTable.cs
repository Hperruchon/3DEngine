namespace Design.Core.Fasteners;

// ADR-0255 item 3 (row P19, TASK-0571, Q4 A of 2026-12-18): the table of the screws. Each size has its nominal diameter and the
// pitch of the ISO metric coarse thread (ISO 261). Each head has, for each size that its standard gives, the maximum diameter dk
// and the maximum height k of the head (ISO 4762 plain head, ISO 7380-1, ISO 10642 theoretical dk). ISO 7380-1 and ISO 10642 start
// at M3. The values are in millimetres. ADR-0255 gives the sources and says that a check against the purchased standard is open.
public static class ScrewTable
{
    public sealed record Size(string Name, double Diameter, double Pitch);

    public sealed record Head(double Diameter, double Height);

    public static readonly IReadOnlyList<Size> Sizes =
    [
        new("M2", 2, 0.4),
        new("M2.5", 2.5, 0.45),
        new("M3", 3, 0.5),
        new("M4", 4, 0.7),
        new("M5", 5, 0.8),
        new("M6", 6, 1),
        new("M8", 8, 1.25),
        new("M10", 10, 1.5),
        new("M12", 12, 1.75),
    ];

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, Head>> Heads =
        new Dictionary<string, IReadOnlyDictionary<string, Head>>(StringComparer.Ordinal)
        {
            [Contracts.Fasteners.ScrewRecord.SocketHead] = new Dictionary<string, Head>(StringComparer.Ordinal)
            {
                ["M2"] = new(3.8, 2), ["M2.5"] = new(4.5, 2.5), ["M3"] = new(5.5, 3), ["M4"] = new(7, 4), ["M5"] = new(8.5, 5),
                ["M6"] = new(10, 6), ["M8"] = new(13, 8), ["M10"] = new(16, 10), ["M12"] = new(18, 12),
            },
            [Contracts.Fasteners.ScrewRecord.ButtonHead] = new Dictionary<string, Head>(StringComparer.Ordinal)
            {
                ["M3"] = new(5.7, 1.65), ["M4"] = new(7.6, 2.2), ["M5"] = new(9.5, 2.75), ["M6"] = new(10.5, 3.3),
                ["M8"] = new(14, 4.4), ["M10"] = new(17.5, 5.5), ["M12"] = new(21, 6.6),
            },
            [Contracts.Fasteners.ScrewRecord.Countersunk] = new Dictionary<string, Head>(StringComparer.Ordinal)
            {
                ["M3"] = new(6.72, 1.86), ["M4"] = new(8.96, 2.48), ["M5"] = new(11.2, 3.1), ["M6"] = new(13.44, 3.72),
                ["M8"] = new(17.92, 4.96), ["M10"] = new(22.4, 6.2), ["M12"] = new(26.88, 7.44),
            },
        };

    // Item 3: the longest length that the table takes.
    public const double MaxLength = 300;

    public static Size? SizeOf(string name) => Sizes.FirstOrDefault(size => size.Name == name);

    // ADR-0256 item 3 (row K18, TASK-0572): the fine series of the clearance holes of ISO 273 for each size.
    private static readonly IReadOnlyDictionary<string, double> ClearanceFine = new Dictionary<string, double>(StringComparer.Ordinal)
    {
        ["M2"] = 2.2, ["M2.5"] = 2.7, ["M3"] = 3.2, ["M4"] = 4.3, ["M5"] = 5.3, ["M6"] = 6.4, ["M8"] = 8.4, ["M10"] = 10.5, ["M12"] = 13,
    };

    // The classes of a hole on the axis of a screw.
    public const string Clearance = "clearance";
    public const string Tapped = "tapped";
    public const string Overlap = "overlap";

    // ADR-0256 item 3: the class of a hole of the diameter for the size. A hole at least the fine clearance hole of ISO 273 is a
    // clearance hole. A hole from d - 1.5 P to d - 0.5 P, about the tap drill d - P, is a tapped hole. Each other hole is an
    // overlap: the screw cuts the material.
    public static string ClassOf(Size size, double hole)
    {
        ArgumentNullException.ThrowIfNull(size);
        if (hole >= ClearanceFine[size.Name])
            return Clearance;
        return hole >= size.Diameter - (1.5 * size.Pitch) && hole <= size.Diameter - (0.5 * size.Pitch) ? Tapped : Overlap;
    }

    // The head of the standard for the size, or null when the standard does not give the size.
    public static Head? HeadOf(string standard, string size)
        => Heads.TryGetValue(standard, out var heads) && heads.TryGetValue(size, out var head) ? head : null;
}
