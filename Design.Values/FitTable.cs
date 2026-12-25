namespace Design.Values;

// The ranges of the gap between a hole or a slot and the part inside it (docs/design/annex.md, section 5; ADR-0298 item 5; row B1.1,
// TASK-0659). The cells are those of IS 919 part 1:1993 = ISO 286-1:1988, tables 1 and 2, in whole micrometres. The file
// Design.Tests/Fits/Cases/table.json was read in the standard before this code, and FitTableTests compares each cell with it.
//
// A range includes its upper size. The size is the diameter of the hole or the width of the slot.
public static class FitTable
{
    public const string SlideFine = "H7/g6";
    public const string TurnFine = "H8/f7";
    public const string Center = "H7/h6";
    public const string Press = "H7/p6";
    public const string Wide = "H11/c11";

    // A length past a limit by this value or less, in mm, is on the limit (docs/design/registry.md, section 11.5).
    public const double OnLimit = 0.000001;

    // Above this size the range of a class was read for H11/c11 only.
    private const int LargestClassSize = 250;

    // The widths of the grades 6 to 14, then the deviations f, g and p (row B7.2, TASK-1221: the 117 widths of the case FIT-106).
    private static readonly (int UpTo, int[] Widths, int? F, int? G, int? P)[] Grades =
    [
        (3, [6, 10, 14, 25, 40, 60, 100, 140, 250], -6, -2, 6),
        (6, [8, 12, 18, 30, 48, 75, 120, 180, 300], -10, -4, 12),
        (10, [9, 15, 22, 36, 58, 90, 150, 220, 360], -13, -5, 15),
        (18, [11, 18, 27, 43, 70, 110, 180, 270, 430], -16, -6, 18),
        (30, [13, 21, 33, 52, 84, 130, 210, 330, 520], -20, -7, 22),
        (50, [16, 25, 39, 62, 100, 160, 250, 390, 620], -25, -9, 26),
        (80, [19, 30, 46, 74, 120, 190, 300, 460, 740], -30, -10, 32),
        (120, [22, 35, 54, 87, 140, 220, 350, 540, 870], -36, -12, 37),
        (180, [25, 40, 63, 100, 160, 250, 400, 630, 1000], -43, -14, 43),
        (250, [29, 46, 72, 115, 185, 290, 460, 720, 1150], -50, -15, 50),
        (315, [32, 52, 81, 130, 210, 320, 520, 810, 1300], null, null, null),
        (400, [36, 57, 89, 140, 230, 360, 570, 890, 1400], null, null, null),
        (500, [40, 63, 97, 155, 250, 400, 630, 970, 1550], null, null, null),
    ];

    // The deviation c has smaller ranges.
    private static readonly (int UpTo, int C)[] WideDeviations =
    [
        (3, -60), (6, -70), (10, -80), (18, -95), (30, -110), (40, -120), (50, -130), (65, -140), (80, -150), (100, -170), (120, -180),
        (140, -200), (160, -210), (180, -230), (200, -240), (225, -260), (250, -280), (280, -300), (315, -330), (355, -360), (400, -400),
        (450, -440), (500, -480),
    ];

    // The range of the total gap for a class of this table and a size in mm, or null when the table has no value: the answer is then
    // "not verified". A size of 0 or less is no size.
    public static FitRange? Range(string fitClass, double size)
    {
        var parts = fitClass.Split('/');
        if (parts.Length != 2)
            throw new ArgumentException($"'{fitClass}' is not a class of the table.", nameof(fitClass));
        return Limits(parts[0], size) is { } hole && Limits(parts[1], size) is { } shaft
            ? new FitRange((hole.Lower - shaft.Upper) / 1000.0, (hole.Upper - shaft.Lower) / 1000.0)
            : null;
    }

    // The distance below which two parts with no function are near, for the largest side of the smaller part in mm: the largest gap of H11/c11
    // (docs/design/sheets/faits-a-confirmer.md, section 2.4; ADR-0303 item 1). Above 500 mm the class c does not exist, and its last range
    // holds. This distance only adds a message: it never proves that a gap is good.
    public static double NearDistance(double size) => (Range(Wide, size) ?? Range(Wide, Grades[^1].UpTo)!).Maximum;

    // The width of a grade for a size in mm, or null when the standard has no value: a size above 500 mm, and the grade 14 for a size of 1 mm or less
    // (note 3 of its table 1). A person can type another grade than 6 to 14, and it has no width here.
    public static double? Width(int grade, double size)
    {
        if (!double.IsFinite(size) || size <= 0 || grade is < 6 or > 14 || (grade == 14 && size <= 1 + OnLimit))
            return null;
        var row = Grades.FirstOrDefault(range => size <= range.UpTo + OnLimit);
        return row.UpTo == 0 ? null : row.Widths[grade - 6] / 1000.0;
    }

    // The limits of one part, in micrometres from the size, for example c11 at 8 mm: -170 to -80. Null when the table has no value.
    public static (int Lower, int Upper)? Limits(string part, double size)
    {
        if (!double.IsFinite(size) || size <= 0)
            throw new ArgumentOutOfRangeException(nameof(size), size, "The size of a fit is not above 0.");

        var row = Grades.FirstOrDefault(range => size <= range.UpTo + OnLimit);
        if (row.UpTo == 0 || (row.UpTo > LargestClassSize && part is not ("H11" or "c11")))
            return null;
        return part switch
        {
            "H7" => (0, row.Widths[1]),
            "H8" => (0, row.Widths[2]),
            "H11" => (0, row.Widths[5]),
            "h6" => Below(0, row.Widths[0]),
            "g6" => Below(row.G, row.Widths[0]),
            "f7" => Below(row.F, row.Widths[1]),
            "c11" => Below(WideDeviations.First(range => size <= range.UpTo + OnLimit).C, row.Widths[5]),
            // The deviation p is the lower limit of the shaft, because the shaft is larger than its size.
            "p6" => row.P is { } lower ? (lower, lower + row.Widths[0]) : null,
            _ => throw new ArgumentException($"'{part}' is not in the table.", nameof(part)),
        };
    }

    private static (int Lower, int Upper)? Below(int? upper, int width) => upper is { } top ? (top - width, top) : null;
}

// The smallest and the largest total gap that a function permits, in mm. A negative gap is a tightening.
public sealed record FitRange(double Minimum, double Maximum)
{
    // The word for a gap with a low and a high side, when the two parts have the limits of the drawing or of a catalogue
    // (docs/design/registry.md, section 11.2, item 2, and case FIT-107). A drawn gap has two equal sides. A making with
    // classes has another rule (MadeGap of Design.Making, ADR-0613).
    //
    // The word is for the range only. The caller looks for an overlap in one place, and a "press" in its range is "not verified" as long
    // as no calculation gives its hold (annex.md, section 4).
    public Verdict VerdictOf(LowHigh gap)
    {
        // Section 3.2: a value that waits for a second reader decides nothing, and a guess proves nothing.
        if (gap.Low is not { } low || gap.High is not { } high || gap.State <= ValueState.Unconfirmed)
            return Verdict.NotVerified;
        if (gap.State == ValueState.Supposed)
            return Verdict.Depends;
        return (Holds(low), Holds(high)) switch
        {
            (true, true) => Verdict.Good,
            (false, false) => Verdict.Refused,
            _ => Verdict.Depends,
        };
    }

    private bool Holds(double gap) => gap >= Minimum - FitTable.OnLimit && gap <= Maximum + FitTable.OnLimit;
}
