using Design.Values;

namespace Design.Mechanics.Bars;

// The laws of a thin zone that more than one edge holds, and of a bar in compression (docs/design/sheets/resistance.md, A2 items 4, 6 and 7), in
// mm, N and MPa. The force is spread evenly on the face. The bend is the one of the middle, for the ends of what holds the zone. Outside the range
// of a law the answer has no number, so nothing can look sure.
//
// The app does not know if an edge can turn. The low side is an edge that cannot turn ("held"), and the high side one that turns freely ("resting").
public static class Plate
{
    // A long plate is not longer than this for the series: at 10 its factor is within 0.01 % of the one of an endless plate.
    private const double LongestRatio = 10;

    // The number of terms of the series: enough for 0.01 % at the longest ratio. A test compares it with a second way.
    private const int LongTerms = 199, ShortTerms = 39;

    // A held plate or bar bends at least 1/5 of a resting one (A7: "they differ by 5 for a spread load"). The other 3 % cover the free edges of a wide
    // plate (1 %) and the pull in a zone that bends by half of its thickness (0.8 % for the held one, which then bends by a tenth of it).
    private static readonly LowHigh HeldPart = new(0.97 / 5, null, 1, ValueState.Standard);

    // Above half of the thickness the plate also carries as a skin, and the law is too soft (Timoshenko, Theory of Plates and Shells, chapter 13).
    private const double LargestBend = 0.5;

    // A plate is thin when its short side is at least 10 thicknesses. A bar has the 5 of A7, because its sum has the shear.
    public const double ThinPlate = 10, ThinBar = 5;

    // Of HolderBend.
    private const double WidestHolder = 5, NearTheZone = 1.2;

    private static readonly LowHigh PiSquared = new(Math.BitDecrement(Math.PI * Math.PI), Math.PI * Math.PI, Math.BitIncrement(Math.PI * Math.PI), ValueState.Standard);

    // The factor a of w = a q b^4 / D, for four resting edges and a ratio of the long side to the short side b. The orders m and n are odd, so the
    // sine of m pi / 2 is a sign.
    public static LowHigh RestingFactor(double ratio)
    {
        var r = Math.Min(ratio, LongestRatio);
        double sum = 0;
        for (var m = LongTerms; m > 0; m -= 2)
            for (var n = ShortTerms; n > 0; n -= 2)
            {
                var part = m / r * (m / r) + (double)n * n;
                var term = 1 / (m * (double)n * part * part);
                sum += (m + n) % 4 == 2 ? term : -term;
            }
        var factor = 16 * sum / (Math.PI * Math.PI * Math.PI * Math.PI * Math.PI * Math.PI);
        return new(factor * 0.9999, factor, factor * 1.0001, ValueState.Standard);
    }

    // The bend of a plate with material on its four sides. HolderMm is how far the holders bend themselves.
    //
    // The shear adds at most q b^2 / (8 x 5/6 x G h): the plate that shears as a membrane is softest when it is endless.
    public static LowHigh PanelBend(LowHigh forceN, LowHigh longMm, LowHigh shortMm, LowHigh thicknessMm, LowHigh stiffnessMPa, LowHigh sideContraction, LowHigh holderMm)
    {
        if (!(shortMm.DividedBy(thicknessMm).Low >= ThinPlate * (1 - Bar.OnTheLimit)) || !Contraction(sideContraction) || longMm.DividedBy(shortMm) is not { Low: { } least, High: { } most })
            return Bar.NotKnown;
        var factor = new LowHigh(RestingFactor(least).Low, null, RestingFactor(most).High, ValueState.Standard);
        var perSide = forceN.DividedBy(longMm).DividedBy(stiffnessMPa);
        var bend = factor.Times(perSide).Times(Cube(shortMm)).Times(LowHigh.Exact(12)).Times(Flat(sideContraction)).DividedBy(Cube(thicknessMm));
        return Between(bend, Shear(perSide.Times(shortMm).DividedBy(thicknessMm), sideContraction), holderMm, thicknessMm);
    }

    // The bend of a zone with two opposite sides that have material and two free sides. A wide one is stiffer than a bar by the side contraction.
    public static LowHigh BridgeBend(LowHigh forceN, LowHigh lengthMm, LowHigh widthMm, LowHigh thicknessMm, LowHigh stiffnessMPa, LowHigh sideContraction, LowHigh holderMm)
    {
        if (!(lengthMm.DividedBy(thicknessMm).Low >= ThinBar * (1 - Bar.OnTheLimit)) || !Contraction(sideContraction))
            return Bar.NotKnown;
        var section = widthMm.Times(Cube(thicknessMm)).DividedBy(LowHigh.Exact(12));
        var bend = SupportedBend(forceN, lengthMm, stiffnessMPa, section, spread: true, held: false);
        var wide = new LowHigh(bend.Times(Flat(sideContraction)).Low, null, bend.High, Bar.Weakest(bend.State, sideContraction.State));
        return Between(wide, Shear(forceN.Times(lengthMm).DividedBy(stiffnessMPa).DividedBy(widthMm).DividedBy(thicknessMm), sideContraction), holderMm, thicknessMm);
    }

    // How far a holder bends between its own ends, as a bar with half of the force in its middle. The largest load on one side of a plate is below
    // this one. A holder that is wide against its span bends more near the zone than far from it, so only 1/5 of the span counts as its width. A series of a
    // plate with a load over 1/10 of its free edge gives 1.09 times the bend of such a bar. The factor is 1.2, because a shorter load bends it a little more.
    public static LowHigh HolderBend(LowHigh forceN, LowHigh spanMm, LowHigh widthMm, LowHigh heightMm, LowHigh stiffnessMPa, LowHigh sideContraction)
    {
        var half = forceN.DividedBy(LowHigh.Exact(2));
        var most = spanMm.DividedBy(LowHigh.Exact(WidestHolder));
        var width = widthMm.High <= most.Low ? widthMm : most.High <= widthMm.Low ? most : new LowHigh(Math.Min(widthMm.Low ?? 0, most.Low ?? 0), null, most.High, Bar.Weakest(widthMm.State, most.State));
        var section = width.Times(Cube(heightMm)).DividedBy(LowHigh.Exact(12));
        return SupportedBend(half, spanMm, stiffnessMPa, section, spread: false, held: false)
            .Plus(Shear(half.Times(LowHigh.Exact(2)).Times(spanMm).DividedBy(stiffnessMPa).DividedBy(width).DividedBy(heightMm), sideContraction))
            .Times(LowHigh.Exact(NearTheZone));
    }

    // The bend in the middle of a bar with two supports, with no shear: F L^3 / (E I) times 5/384 or 1/384 for a spread force, and 1/48 or 1/192 for a
    // force in the middle.
    public static LowHigh SupportedBend(LowHigh forceN, LowHigh lengthMm, LowHigh stiffnessMPa, LowHigh secondMomentMm4, bool spread, bool held)
    {
        var (times, over) = (spread, held) switch { (true, false) => (5, 384), (true, true) => (1, 384), (false, false) => (1, 48), _ => (1, 192) };
        return forceN.Times(Cube(lengthMm)).DividedBy(stiffnessMPa).DividedBy(secondMomentMm4).Times(LowHigh.Exact(times)).DividedBy(LowHigh.Exact(over));
    }

    // The force along a bar at which a straight one goes out to the side (Euler): ends times pi^2 E I / L^2, in its thin direction. Ends is 1 for two
    // ends that turn freely, 4 for two held ends, and 1/4 for one held end and one free end. The shear takes a little from the low side: at
    // most 2.4 (1 + side contraction) times the shortening. The bar shortens before it buckles. If it shortens more than the material can carry, the
    // material gives way first, and Euler has no answer.
    public static LowHigh BucklingForce(LowHigh lengthMm, LowHigh widthMm, LowHigh thicknessMm, LowHigh stiffnessMPa, double ends, LowHigh stretchLimit)
    {
        var (wide, thin) = widthMm.Low < thicknessMm.Low ? (thicknessMm, widthMm) : (widthMm, thicknessMm);
        var force = LowHigh.Exact(ends).Times(PiSquared).Times(stiffnessMPa).Times(wide).Times(Cube(thin)).DividedBy(LowHigh.Exact(12)).DividedBy(lengthMm.Times(lengthMm));
        var shorter = Bar.Lengthening(force, lengthMm, stiffnessMPa, wide.Times(thin)).DividedBy(lengthMm);
        if (!(shorter.High <= stretchLimit.Low) || stretchLimit.State <= ValueState.Unconfirmed)
            return Bar.NotKnown;
        var sheared = force.DividedBy(LowHigh.Exact(1).Plus(shorter.Times(LowHigh.Exact(3.6))));
        return new(sheared.Low, force.Value, force.High, Bar.Weakest(force.State, stretchLimit.State));
    }

    private static LowHigh Between(LowHigh resting, LowHigh shear, LowHigh holder, LowHigh thickness)
    {
        var most = resting.Plus(shear).Plus(holder);
        return most.High is { } high && resting.Times(HeldPart).Low is >= 0 and var low && high <= LargestBend * thickness.Low * (1 + Bar.OnTheLimit)
            ? new(low, null, high, most.State)
            : Bar.NotKnown;
    }

    // F L / (8 x 5/6 x G A), with 1 / G = 2 (1 + side contraction) / E. The argument is F L / (E A).
    private static LowHigh Shear(LowHigh stretch, LowHigh sideContraction)
        => stretch.Times(LowHigh.Exact(1).Plus(sideContraction)).Times(LowHigh.Exact(3)).DividedBy(LowHigh.Exact(10));

    private static LowHigh Flat(LowHigh sideContraction) => LowHigh.Exact(1).Minus(sideContraction.Times(sideContraction));

    private static bool Contraction(LowHigh sideContraction) => sideContraction.Low >= 0 && sideContraction.High <= 0.5;

    private static LowHigh Cube(LowHigh number) => number.Times(number).Times(number);
}
