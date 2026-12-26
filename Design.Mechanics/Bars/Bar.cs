using Design.Values;

namespace Design.Mechanics.Bars;

// A cut across a bar: the area that resists the shear, the second moment for the direction of the force, and the distance from the
// centre to the farthest fibre in this direction. A rectangle makes one here, and Section makes one of any other shape. The width and the
// thickness say how fast the bar changes.
public sealed class BarSection
{
    public LowHigh ShearAreaMm2 { get; }

    public LowHigh SecondMomentMm4 { get; }

    public LowHigh FarthestFibreMm { get; }

    internal LowHigh WidthMm { get; }

    internal LowHigh ThicknessMm { get; }

    internal BarSection(LowHigh shearAreaMm2, LowHigh secondMomentMm4, LowHigh farthestFibreMm, LowHigh widthMm, LowHigh thicknessMm)
        => (ShearAreaMm2, SecondMomentMm4, FarthestFibreMm, WidthMm, ThicknessMm) = (shearAreaMm2, secondMomentMm4, farthestFibreMm, widthMm, thicknessMm);

    // 5/6 of the area of a rectangle resists the shear. This is the factor 1.2 of the sheet.
    public static BarSection Rectangle(LowHigh widthMm, LowHigh thicknessMm)
    {
        var area = widthMm.Times(thicknessMm);
        return new(
            area.Times(LowHigh.Exact(5)).DividedBy(LowHigh.Exact(6)),
            area.Times(thicknessMm).Times(thicknessMm).DividedBy(LowHigh.Exact(12)),
            thicknessMm.DividedBy(LowHigh.Exact(2)),
            widthMm,
            thicknessMm);
    }

    // The first section, with the sides of each section near it. So a neck between two planes of the sum is in the sum.
    internal static BarSection Around(IReadOnlyList<BarSection> near)
    {
        LowHigh Sides(Func<BarSection, LowHigh> number)
        {
            var all = near.Select(number).ToList();
            return new(all.Any(one => one.Low is null) ? null : all.Min(one => one.Low), all[0].Value,
                all.Any(one => one.High is null) ? null : all.Max(one => one.High), all.Min(one => one.State));
        }
        return new(Sides(one => one.ShearAreaMm2), Sides(one => one.SecondMomentMm4), Sides(one => one.FarthestFibreMm), near[0].WidthMm, near[0].ThicknessMm);
    }
}

// How far the free end moves because the bar bends and because it shears, and the largest stress of a fibre along the bar. The person
// sees the sum of the two moves. The stress has no factor for a corner.
public readonly record struct EndBend(LowHigh BendingMm, LowHigh ShearMm, LowHigh StressMPa);

// The laws of a straight bar (docs/design/sheets/resistance.md, A5 to A7), in mm, N and MPa. Outside the range of a law the answer
// has no number and the state "unknown", so no word can say "good".
public static class Bar
{
    // A calculated number on a limit is inside the limit (docs/design/registry.md, section 11.5).
    internal const double OnTheLimit = 1e-9;

    internal static readonly LowHigh NotKnown = new(null, null, null, ValueState.Unknown);

    // A bar with a perfect clamp at one end and a force across the other end. The sections go from the free end to the held end, at
    // equal distances. Between two sections the bar must stay between these two: the caller looks for a neck that no section shows.
    // A wide bar is stiffer than its material by at most 1 / (1 - side contraction^2). The caller puts this in the high stiffness (A5).
    //
    // Range (A7): the length is at least 3 times the thickness, and F L^2 / (E I) is at most 0.4 at each section. Two times the
    // farthest fibre is never less than the thickness, so it replaces the thickness here.
    //
    // The thickness and the width change by at most 1 for each 6 of the length, as the bar of STR-13 with the shortest length. At a
    // shoulder the corners of the thick part carry nothing, so the bar is softer than the sum. A wedge with this slope is 0.83 % softer
    // in the exact plane solution, and a row of ribs in this range 1.9 % above a high side with 2 % (plane elements of the review). So the
    // high side of a bar that changes has 4 % more. Such a bar needs 41 sections (A6): fewer sections can hide a shoulder.
    //
    // The simple formula is the high side: a bar that bends brings its end nearer, so the force has a shorter arm. The low side needs
    // the largest slope p: half of the largest load F L^2 / (E I) from the bend, and at most 3 F / (E x shear area) from the shear,
    // because no side contraction is above 0.5. Each result is at least cos(p) (1 - p^2 / 6) of the simple formula, which is at least
    // 1 - 2 p^2 / 3.
    public static EndBend Bend(LowHigh forceN, LowHigh lengthMm, LowHigh stiffnessMPa, LowHigh sideContraction, IReadOnlyList<BarSection> sections)
    {
        if (sections.Count < 2)
            throw new ArgumentException("A bar needs a section at each end.");

        var moment = forceN.Times(lengthMm);
        var loads = sections.Select(section => moment.Times(lengthMm).DividedBy(stiffnessMPa).DividedBy(section.SecondMomentMm4)).ToList();
        var shears = sections.Select(section => forceN.Times(LowHigh.Exact(3)).DividedBy(stiffnessMPa).DividedBy(section.ShearAreaMm2)).ToList();
        var slenders = sections.Select(section => lengthMm.DividedBy(section.FarthestFibreMm)).ToList();
        var changes = sections.Zip(sections.Skip(1), Change).ToList();
        if (!(forceN.Low >= 0) || !loads.All(load => load.High <= 0.4 * (1 + OnTheLimit)) || !shears.All(shear => shear.High >= 0)
            || !slenders.All(slender => slender.Low >= 6 * (1 - OnTheLimit))
            || !changes.All(change => change * 6 * (sections.Count - 1) <= lengthMm.Low * (1 + OnTheLimit))
            || (changes.Max() > 0 && sections.Count < 41))
            return new(NotKnown, NotKnown, NotKnown);

        // The range needs each input, so each result has the weakest state of all inputs.
        var state = loads.Concat(shears).Concat(slenders).Min(number => number.State);
        var slope = LowHigh.Exact(loads.Max(load => load.High)!.Value).DividedBy(LowHigh.Exact(2)).Plus(LowHigh.Exact(shears.Max(shear => shear.High)!.Value));
        var arm = new LowHigh(LowHigh.Exact(1).Minus(slope.Times(slope).Times(LowHigh.Exact(2)).DividedBy(LowHigh.Exact(3))).Low, 1, changes.Max() > 0 ? 1.04 : 1, state);

        // The sums over the pieces between two sections, for a bar with the length 1. The square of the distance to the free end, over
        // one piece, has the integral ((i + 1)^3 - i^3) / 3, in pieces. The largest stress of a piece is at most its larger arm with its
        // larger fibre.
        var pieces = sections.Count - 1;
        var bends = sections.Select(section => LowHigh.Exact(1).DividedBy(section.SecondMomentMm4)).ToList();
        var slips = sections.Select(section => LowHigh.Exact(1).DividedBy(section.ShearAreaMm2)).ToList();
        var fibres = sections.Select(section => section.FarthestFibreMm.DividedBy(section.SecondMomentMm4)).ToList();
        var (bending, slip, stress) = (LowHigh.Exact(0), LowHigh.Exact(0), LowHigh.Exact(0));
        for (var i = 0; i < pieces; i++)
        {
            bending = bending.Plus(Between(bends[i], bends[i + 1]).Times(LowHigh.Exact(3.0 * i * i + 3 * i + 1)));
            slip = slip.Plus(Between(slips[i], slips[i + 1]));
            var atEnd = fibres[i + 1].Times(LowHigh.Exact(i + 1));
            stress = Larger(stress, new(atEnd.Low, atEnd.Value, Between(fibres[i], fibres[i + 1]).Times(LowHigh.Exact(i + 1)).High, atEnd.State));
        }

        var perStiffness = moment.DividedBy(stiffnessMPa).Times(arm);
        return new(
            perStiffness.Times(lengthMm).Times(lengthMm).Times(bending).DividedBy(LowHigh.Exact(3.0 * pieces * pieces * pieces)),
            // 1 / G = 2 (1 + side contraction) / E.
            sideContraction.Low >= 0 && sideContraction.High <= 0.5
                ? perStiffness.Times(LowHigh.Exact(1).Plus(sideContraction)).Times(LowHigh.Exact(2)).Times(slip).DividedBy(LowHigh.Exact(pieces))
                : NotKnown,
            moment.Times(arm).Times(stress).DividedBy(LowHigh.Exact(pieces)));
    }

    // The largest change of the thickness and of the width from one section to the next, on the low sides and on the high sides.
    private static double? Change(BarSection a, BarSection b)
    {
        double?[] changes =
        [
            a.ThicknessMm.Low - b.ThicknessMm.Low, a.ThicknessMm.High - b.ThicknessMm.High,
            a.WidthMm.Low - b.WidthMm.Low, a.WidthMm.High - b.WidthMm.High,
        ];
        return changes.Contains(null) ? null : changes.Max(change => Math.Abs(change!.Value));
    }

    // A number of the bar between two sections: from the smaller one to the larger one. The typical number is the mean.
    private static LowHigh Between(LowHigh a, LowHigh b)
    {
        var mean = a.Plus(b).DividedBy(LowHigh.Exact(2));
        return new(a.Low is { } one && b.Low is { } other ? Math.Min(one, other) : null, mean.Value, Larger(a, b).High, mean.State);
    }

    // A side or a value that one number does not have is missing in the result.
    private static LowHigh Larger(LowHigh a, LowHigh b)
    {
        static double? Max(double? one, double? other) => one is { } x && other is { } y ? Math.Max(x, y) : null;
        return new(Max(a.Low, b.Low), Max(a.Value, b.Value), Max(a.High, b.High), Weakest(a.State, b.State));
    }

    internal static ValueState Weakest(ValueState a, ValueState b) => a < b ? a : b;

    // How much longer a bar gets when a force pulls it along its length, or how much shorter when the same force presses it and it stays straight. The
    // force has no sign, so a negative one has no answer.
    public static LowHigh Lengthening(LowHigh forceN, LowHigh lengthMm, LowHigh stiffnessMPa, LowHigh areaMm2)
        => forceN.Low >= 0 ? forceN.Times(lengthMm).DividedBy(stiffnessMPa.Times(areaMm2)) : NotKnown;

    // The length that the bar acts with. The body behind the held end gives way, so the bar acts as a longer one: at most half of its
    // thickness more (A5). A body thinner than two times the thickness has no law here.
    public static LowHigh HeldLength(LowHigh lengthMm, LowHigh thicknessMm, LowHigh bodyMm)
    {
        var body = bodyMm.DividedBy(thicknessMm);
        return body.Low >= 2 * (1 - OnTheLimit)
            ? lengthMm.Plus(thicknessMm.Times(new LowHigh(0, null, 0.5, Weakest(body.State, ValueState.Chosen))))
            : NotKnown;
    }

    // The stretch at the held end between two round inner corners, over the stretch of the simple formula (A5). It is at most 1.3 for a
    // radius from half of the thickness to the thickness. Another radius has no high side, so the word cannot be "good": a small one
    // has a higher peak, and a large one makes the part that bends shorter.
    public static LowHigh CornerFactor(LowHigh radiusMm, LowHigh thicknessMm)
    {
        var radius = radiusMm.DividedBy(thicknessMm);
        var known = radius.Low >= 0.5 * (1 - OnTheLimit) && radius.High <= 1 + OnTheLimit;
        return new(0, null, known ? 1.3 : null, Weakest(radius.State, ValueState.Chosen));
    }

    // The word of an effect that must stay below a limit (docs/design/registry.md, sections 3.2, 11.2 and 11.3). An effect that is
    // exactly on the limit depends. A number with no side and a supposed number prove nothing. When section 11.3 asks for the margin of
    // 1.2, the caller first divides the low side of the limit by it, and not the high side: a refusal has no margin.
    public static Verdict Word(LowHigh effect, LowHigh limit)
    {
        var state = Weakest(effect.State, limit.State);
        if (state <= ValueState.Unconfirmed || HasNoNumber(effect) || HasNoNumber(limit))
            return Verdict.NotVerified;
        if (state > ValueState.Supposed && effect.High < limit.Low)
            return Verdict.Good;
        return state > ValueState.Supposed && effect.Low > limit.High ? Verdict.Refused : Verdict.Depends;
    }

    private static bool HasNoNumber(LowHigh number) => (number.Low ?? number.Value ?? number.High) is null;
}
