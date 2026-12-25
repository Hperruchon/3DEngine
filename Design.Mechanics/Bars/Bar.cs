using Design.Values;

namespace Design.Mechanics.Bars;

// A cut across a bar: its area, its second moment for the direction of the force, and the distance from its centre to the farthest
// fibre in this direction.
public sealed record BarSection(LowHigh AreaMm2, LowHigh SecondMomentMm4, LowHigh FarthestFibreMm)
{
    public static BarSection Rectangle(LowHigh widthMm, LowHigh thicknessMm)
    {
        var area = widthMm.Times(thicknessMm);
        return new(area, area.Times(thicknessMm).Times(thicknessMm).DividedBy(LowHigh.Exact(12)), thicknessMm.DividedBy(LowHigh.Exact(2)));
    }
}

// How far the free end moves because the bar bends and because it shears, and the stress of the farthest fibre at the held end. The
// person sees the sum of the two moves.
public readonly record struct EndBend(LowHigh BendingMm, LowHigh ShearMm, LowHigh HeldEndStressMPa);

// The laws of a straight bar (docs/design/sheets/resistance.md, A5 to A7), in mm, N and MPa. Outside the range of a law the answer
// has no number and the state "unknown", so no word can say "good".
public static class Bar
{
    // A calculated number on a limit is inside the limit (docs/design/registry.md, section 11.5).
    private const double OnTheLimit = 1e-9;

    private static readonly LowHigh NotKnown = new(null, null, null, ValueState.Unknown);

    // A bar with a perfect clamp at one end and a force across the other end. The sections go from the free end to the held end, at
    // equal distances. The bend is the sum of M m / (E I) plus 1.2 V v / (G A) over the sections (A6 item 2).
    //
    // Range (A7): the length is at least 3 times the thickness, and F L^2 / (E I) is at most 0.4 at each section. Two times the
    // farthest fibre is never less than the thickness, so it replaces the thickness here.
    //
    // The simple formula is the high side: a bar that bends brings its end nearer, so the force has a shorter arm. With the load
    // a = F L^2 / (E I), no slope is above p = 0.6 a in this range: a / 2 from the bend and at most a / 10 from the shear. Each move
    // is at least cos(p) (1 - p^2 / 6) of the simple formula, which is above 1 - a^2 / 4. This is the low side.
    public static EndBend Bend(LowHigh forceN, LowHigh lengthMm, LowHigh stiffnessMPa, LowHigh sideContraction, IReadOnlyList<BarSection> sections)
    {
        var last = sections.Count - 1;
        if (last < 4 || last % 4 != 0)
            throw new ArgumentException("The sum needs 5, 9, 13 or more sections, in steps of 4.");

        var moment = forceN.Times(lengthMm);
        var loads = sections.Select(section => moment.Times(lengthMm).DividedBy(stiffnessMPa).DividedBy(section.SecondMomentMm4).High).ToList();
        if (!(forceN.Low >= 0) || !loads.All(load => load <= 0.4 * (1 + OnTheLimit))
            || !sections.All(section => lengthMm.DividedBy(section.FarthestFibreMm).Low >= 6 * (1 - OnTheLimit)))
            return new(NotKnown, NotKnown, NotKnown);

        var load = LowHigh.Exact(loads.Max()!.Value);
        var arm = new LowHigh(LowHigh.Exact(1).Minus(load.Times(load).DividedBy(LowHigh.Exact(4))).Low, 1, 1, ValueState.Standard);

        // The place of a section is its number over the last number, so its square leaves the sum as a whole number.
        var bending = Sum(sections.Select((section, i) => LowHigh.Exact((double)i * i).DividedBy(section.SecondMomentMm4)).ToList());
        var shear = Sum(sections.Select(section => LowHigh.Exact(1).DividedBy(section.AreaMm2)).ToList());
        var perStiffness = moment.DividedBy(stiffnessMPa).Times(arm);
        return new(
            perStiffness.Times(lengthMm).Times(lengthMm).Times(bending).DividedBy(LowHigh.Exact((double)last * last)),
            // 1 / G = 2 (1 + side contraction) / E, and 1.2 x 2 = 12 / 5.
            perStiffness.Times(LowHigh.Exact(1).Plus(sideContraction)).Times(LowHigh.Exact(12)).DividedBy(LowHigh.Exact(5)).Times(shear),
            moment.Times(arm).Times(sections[last].FarthestFibreMm).DividedBy(sections[last].SecondMomentMm4));
    }

    // The integral over a length of 1, with the rule of Simpson. The rule is exact when the section stays the same. For another bar,
    // the sum with each second section gives the size of the error, about 15 times too large, and the sides move by it.
    private static LowHigh Sum(IReadOnlyList<LowHigh> numbers)
    {
        var (fine, coarse) = (Simpson(numbers, 1), Simpson(numbers, 2));
        return fine.Plus(new LowHigh(-Gap(fine.Low, coarse.Low), 0, Gap(fine.High, coarse.High), fine.State));
    }

    private static LowHigh Simpson(IReadOnlyList<LowHigh> numbers, int step)
    {
        var last = numbers.Count - 1;
        var sum = numbers[0].Plus(numbers[last]);
        for (var i = step; i < last; i += step)
            sum = sum.Plus(numbers[i].Times(LowHigh.Exact(i / step % 2 == 1 ? 4 : 2)));
        return sum.DividedBy(LowHigh.Exact(3.0 * last / step));
    }

    private static double? Gap(double? a, double? b) => a is { } one && b is { } other ? Math.Abs(one - other) : null;

    // How much longer a bar gets when a force pulls it along its length.
    public static LowHigh Lengthening(LowHigh forceN, LowHigh lengthMm, LowHigh stiffnessMPa, LowHigh areaMm2)
        => forceN.Times(lengthMm).DividedBy(stiffnessMPa.Times(areaMm2));

    // The length that the bar acts with. The body behind the held end gives way, so the bar acts as a longer one: at most half of its
    // thickness more (A5). A body thinner than two times the thickness has no law here.
    public static LowHigh HeldLength(LowHigh lengthMm, LowHigh thicknessMm, LowHigh bodyMm)
        => bodyMm.DividedBy(thicknessMm).Low >= 2 * (1 - OnTheLimit)
            ? lengthMm.Plus(thicknessMm.Times(new LowHigh(0, null, 0.5, ValueState.Chosen)))
            : NotKnown;

    // The stretch at the held end between two round inner corners, over the stretch of the simple formula (A5). It is at most 1.3 for
    // each radius of half the thickness or more. A smaller radius has no high side, so the word cannot be "good".
    public static LowHigh CornerFactor(LowHigh radiusMm, LowHigh thicknessMm)
        => new(1, null, radiusMm.DividedBy(thicknessMm).Low >= 0.5 * (1 - OnTheLimit) ? 1.3 : null, ValueState.Chosen);

    // The word of an effect that must stay below a limit (docs/design/registry.md, sections 3.2, 11.2 and 11.3). An effect that is
    // exactly on the limit depends. A number with no side and a supposed number prove nothing. The caller first divides a limit by
    // the margin of 1.2 when section 11.3 asks for it.
    public static Verdict Word(LowHigh effect, LowHigh limit)
    {
        var state = effect.State < limit.State ? effect.State : limit.State;
        if (state <= ValueState.Unconfirmed || HasNoNumber(effect) || HasNoNumber(limit))
            return Verdict.NotVerified;
        if (state > ValueState.Supposed && effect.High < limit.Low)
            return Verdict.Good;
        return state > ValueState.Supposed && effect.Low > limit.High ? Verdict.Refused : Verdict.Depends;
    }

    private static bool HasNoNumber(LowHigh number) => (number.Low ?? number.Value ?? number.High) is null;
}
