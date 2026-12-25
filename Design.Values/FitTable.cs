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

    // The widths of the grades 6, 7, 8 and 11 and the deviations f, g and p. Above 250 mm only the grade 11 was read.
    private static readonly (int UpTo, int? It6, int? It7, int? It8, int It11, int? F, int? G, int? P)[] Grades =
    [
        (3, 6, 10, 14, 60, -6, -2, 6),
        (6, 8, 12, 18, 75, -10, -4, 12),
        (10, 9, 15, 22, 90, -13, -5, 15),
        (18, 11, 18, 27, 110, -16, -6, 18),
        (30, 13, 21, 33, 130, -20, -7, 22),
        (50, 16, 25, 39, 160, -25, -9, 26),
        (80, 19, 30, 46, 190, -30, -10, 32),
        (120, 22, 35, 54, 220, -36, -12, 37),
        (180, 25, 40, 63, 250, -43, -14, 43),
        (250, 29, 46, 72, 290, -50, -15, 50),
        (315, null, null, null, 320, null, null, null),
        (400, null, null, null, 360, null, null, null),
        (500, null, null, null, 400, null, null, null),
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

    // The limits of one part, in micrometres from the size, for example c11 at 8 mm: -170 to -80. Null when the table has no value.
    public static (int Lower, int Upper)? Limits(string part, double size)
    {
        if (!double.IsFinite(size) || size <= 0)
            throw new ArgumentOutOfRangeException(nameof(size), size, "The size of a fit is not above 0.");

        var row = Grades.FirstOrDefault(range => size <= range.UpTo + OnLimit);
        if (row.UpTo == 0)
            return null;
        return part switch
        {
            "H7" => Hole(row.It7),
            "H8" => Hole(row.It8),
            "H11" => Hole(row.It11),
            "h6" => Below(0, row.It6),
            "g6" => Below(row.G, row.It6),
            "f7" => Below(row.F, row.It7),
            "c11" => Below(WideDeviations.First(range => size <= range.UpTo + OnLimit).C, row.It11),
            // The deviation p is the lower limit of the shaft, because the shaft is larger than its size.
            "p6" => row.P is { } lower && row.It6 is { } width ? (lower, lower + width) : null,
            _ => throw new ArgumentException($"'{part}' is not in the table.", nameof(part)),
        };
    }

    private static (int Lower, int Upper)? Hole(int? width) => width is { } known ? (0, known) : null;

    private static (int Lower, int Upper)? Below(int? upper, int? width) => upper is { } top && width is { } known ? (top - known, top) : null;
}

// The smallest and the largest total gap that a function permits, in mm. A negative gap is a tightening.
public sealed record FitRange(double Minimum, double Maximum)
{
    // The word for a gap with a low and a high side, when the two parts have the limits of the drawing or of a catalogue
    // (docs/design/registry.md, section 11.2, item 2, and case FIT-107). A drawn gap has two equal sides. A making with classes has
    // another rule, which its row writes (B7.2).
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
