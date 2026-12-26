using Design.Values;

namespace Design.Mechanics.Bars;

// The answer to "does this thin part hold": how far the bar moves where the force acts, how much its fibres stretch, the word, the value that
// decides when the word is "depends", and each limit that the bar does not keep when the word is "not verified".
public sealed record HeldBarAnswer(LowHigh BendMm, LowHigh Stretch, Verdict Verdict, string? Decides, IReadOnlyList<string> Limits);

// A bar that one end holds, with a force across it (docs/design/sheets/resistance.md, A5 to A7; ADR-0803), in mm, N and MPa. The laws are in
// Bar and the cuts in Section. This file checks the limits of the laws, and then it says the word.
//
// A choice of this row, with no source, has the word "choice" beside it.
public sealed record HeldBar
{
    // The limits, and the values that can decide.
    public const string TooLarge = "too-large", Short = "short", Wide = "wide", Hole = "hole", NotStraight = "not-straight", Beside = "beside",
        Askew = "askew", Shoulder = "shoulder", LargeBend = "large-bend", Sideways = "sideways", ThinWall = "thin-wall";
    public const string Holder = "holder", Corner = "corner", Filling = "filling", Length = "length", Force = "force", Stiffness = "stiffness",
        Thickness = "thickness";

    // A print with a filling that is not known can be hollow inside when it is thicker than this (registry.md, section 12.1).
    public const double ClosedThicknessMm = 2.4;

    private const double Margin = 1.2;

    // Newtons for 1 mm3 of 1 kg/m3, and 10 % more for the errors of the sizes (choice).
    private const double WeightPerDensity = 1.1 * (FreeFall.Gravity / 1e9);

    // The size, and half of its range IT14 (ISO 286-1), as the sheet uses it for a print that is not known.
    private static readonly (double UpTo, double Error)[] Errors =
    [
        (3, 0.125), (6, 0.15), (10, 0.18), (18, 0.215), (30, 0.26), (50, 0.31), (80, 0.37), (120, 0.435), (180, 0.5), (250, 0.575), (315, 0.65),
        (400, 0.7), (500, 0.775),
    ];

    // From the place of the force to the held end, at equal distances. The force acts at the place (0, 0) of each section. Each list starts with
    // the section at its place, and holds the sections up to the places beside it.
    public required IReadOnlyList<IReadOnlyList<Section>> Sections { get; init; }

    // From the force to the first round corner at the held end, or to the held end when no corner is round.
    public required double LengthMm { get; init; }

    // From there to the body that holds the bar.
    public required double CornersMm { get; init; }

    // The smallest and the largest radius of the corners. Null when a corner is sharp or has a shape with no law.
    public required (double Least, double Most)? RadiusMm { get; init; }

    // True when one side of the bar goes straight on along the body, so only the other side has a corner.
    public required bool OneCorner { get; init; }

    // False when the held face is the end of the bar, so the drawing does not show what holds it.
    public required bool HolderIsDrawn { get; init; }

    // The bend of the body between the bar and the held face, as a part of the bend of the bar.
    public required double HolderBend { get; init; }

    // The sum, over the material that the held end carries, of each volume times its distance to the held end.
    public required double CarriedMm4 { get; init; }

    public required LowHigh ForceN { get; init; }

    public required LowHigh DensityKgPerM3 { get; init; }

    public required LowHigh StiffnessMPa { get; init; }

    public required LowHigh SideContraction { get; init; }

    // Low: no damage below it. High: it breaks above it.
    public required LowHigh StretchLimit { get; init; }

    public required bool FillingIsKnown { get; init; }

    // The sheet gives 1.3 for a bar between two corners. With one corner, our plane calculation gives 1.31 to 1.37 for a radius of half of the
    // thickness, so the factor is 1.4 (choice).
    private double CornerMost => OneCorner ? 1.4 : 1.3;

    // The smallest and the largest radius that a person can draw at the held end, so that the made one is between half of the thickness and the
    // thickness. Null for a bar that is too thin for one.
    public static (double From, double To)? Corners(double thicknessMm)
    {
        var (from, to, before) = (default(double?), default(double?), 0.0);
        foreach (var (upTo, error) in Errors)
        {
            var (low, high) = (thicknessMm / 2 + error, Math.Min(thicknessMm - error, upTo));
            from ??= low <= upTo ? low : null;
            to = high > before ? high : to;
            before = upTo;
        }
        return from <= to ? (from.Value, to.Value) : null;
    }

    // The largest size with an error in the table, and the size that is made. A larger one has no numbers.
    public static double LargestMm => Errors[^1].UpTo;

    public static LowHigh MadeSize(double sizeMm)
        => sizeMm > LargestMm ? Bar.NotKnown : new(sizeMm - Error(sizeMm), sizeMm, sizeMm + Error(sizeMm), ValueState.Chosen);

    private static double Error(double sizeMm) => Errors.First(error => sizeMm <= error.UpTo * (1 + Bar.OnTheLimit)).Error;

    public HeldBarAnswer Answer()
    {
        var all = Sections.SelectMany(group => group).Distinct().ToList();
        var held = Sections[^1][0];
        var limits = Shapes(all).ToList();
        if (limits.Count > 0)
            return new(Bar.NotKnown, Bar.NotKnown, Verdict.NotVerified, null, limits);

        // One error for the whole bar: the table has steps, and a step of the error is no step of the bar.
        var (wide, high) = (Error(all.Max(section => section.WidthMm)), Error(all.Max(section => section.ThicknessMm)));
        var bars = all.ToDictionary(section => section, section => section.Made(wide, high));
        var made = Sections.Select(group => BarSection.Around([.. group.Select(section => bars[section])])).ToList();
        var force = WithWeight(all, held);
        var length = new LowHigh(LengthMm - Error(LengthMm), LengthMm, LengthMm + CornersMm + Error(LengthMm), ValueState.Chosen);

        // The held end gives way (A5): on the soft side half of the thickness more and 0.9 of the force. On the stiff side the bar cannot
        // contract across. Our plane calculation gives 0.36 to 0.40 thicknesses more, and up to 0.67 when one side of the bar is also the side
        // of the body. With the 0.9, the soft side holds both (ADR-0803).
        var thick = LowHigh.Exact(held.ThicknessMm);
        var soft = new LowHigh(0.9, 1, LowHigh.Exact(1).DividedBy(LowHigh.Exact(1).Minus(SideContraction.Times(SideContraction))).High, ValueState.Chosen);
        var bend = Bar.Bend(force, Bar.HeldLength(length, thick, thick.Times(LowHigh.Exact(2))), StiffnessMPa.Times(soft), SideContraction, made);
        var stress = Bar.Bend(force, length, StiffnessMPa, SideContraction, made).StressMPa;
        var corner = RadiusMm is { } radius && HolderIsDrawn
            ? Bar.CornerFactor(new(Math.Max(0, radius.Least - Error(radius.Least)), null, radius.Most + Error(radius.Most), ValueState.Chosen), thick)
            : new(0, null, null, ValueState.Chosen);
        var plain = stress.DividedBy(StiffnessMPa);

        if (bend.BendingMm.High is null || bend.ShearMm.High is null || plain.High is null)
        {
            // The made sizes are past a limit of the law, and the drawn sizes are not.
            var load = made.Max(section => force.Times(length).Times(length).DividedBy(StiffnessMPa).DividedBy(section.SecondMomentMm4).High ?? double.MaxValue);
            limits.Add(made.Any(section => !(length.Low >= 6 * section.FarthestFibreMm.High)) ? Short : load > 0.4 ? LargeBend : Shoulder);
        }
        else
            limits.AddRange(Folds(all, force, length, plain));
        if (limits.Count > 0)
            return new(Bar.NotKnown, Bar.NotKnown, Verdict.NotVerified, null, limits);

        var stretch = new LowHigh(plain.Low, null, corner.High is { } factor ? plain.Times(LowHigh.Exact(Math.Max(factor, CornerMost))).High : null, plain.State);
        var (verdict, decides) = Word(all, stretch, plain, corner.High is null);
        return new(bend.BendingMm.Plus(bend.ShearMm).Times(new(1, null, 1 + HolderBend, ValueState.Chosen)), stretch, verdict, decides, limits);
    }

    // The largest force with the word "good", up to the high side of ForceN. Null when a very small force does not have it. A larger force never
    // gives a better word, so each try halves the room.
    public double? GoodForceN()
    {
        bool Holds(double force) => (this with { ForceN = new(0, null, force, ForceN.State) }).Answer().Verdict == Verdict.Good;
        if (ForceN.High is not { } most || !Holds(most / 4096))
            return null;
        if (Holds(most))
            return most;
        var good = most / 2;
        while (!Holds(good))
            (good, most) = (good / 2, good);
        for (var i = 0; i < 8; i++)
        {
            var middle = (good + most) / 2;
            (good, most) = Holds(middle) ? (middle, most) : (good, middle);
        }
        return good;
    }

    // The limits of the sheet, A7, that need no force.
    private IEnumerable<string> Shapes(List<Section> all)
    {
        if (all.Any(section => Math.Max(section.WidthMm, section.ThicknessMm) > Errors[^1].UpTo) || LengthMm > Errors[^1].UpTo)
        {
            yield return TooLarge;
            yield break;
        }

        if (LengthMm < 3 * all.Max(section => section.ThicknessMm) * (1 - Bar.OnTheLimit))
            yield return Short;

        // The sheet has L/10 for a flange. A full bar wider than L/2 is a plate, because a force at one place does not use its whole width
        // (choice).
        if (all.Any(section => section.WidthMm > LengthMm / (section.Solid ? 2 : 10) * (1 + Bar.OnTheLimit)))
            yield return Wide;
        if (all.Any(section => section.HoleAreaMm2 > section.AreaMm2))
            yield return Hole;
        var first = Sections[0][0].Centre;
        if (all.Any(section => Math.Abs(section.Centre.V - first.V) > LengthMm / 20 || Math.Abs(section.Centre.U - first.U) > LengthMm / 20))
            yield return NotStraight;

        // A force beside the centre turns the bar. A full bar of these sizes feels less than 1 % for L/100, and an open one turns easily (choice).
        else if (all.Any(section => Math.Abs(section.Centre.U) > (section.Solid ? LengthMm / 100 : section.WidthMm / 1000) || (!section.Solid && !section.Mirrored())))
            yield return Beside;
        if (all.Any(section => Math.Abs(section.MixedMomentMm4) > 1e-6 * (section.SecondMomentMm4 + section.SideMomentMm4)))
            yield return Askew;
    }

    // A tall thin bar turns over, and a thin wall folds, before the fibres stretch too much. Both checks are choices on the safe side: the force
    // is at most one third of the force that turns the bar over (4.013 (E I_side G J)^0.5 / L^2, with J = A^4 / (40 I_all)). The stretch of a
    // wall is at most 0.3 (thickness / width)^2: a flat wall with one free edge folds at 0.42.
    private IEnumerable<string> Folds(List<Section> all, LowHigh force, LowHigh length, LowHigh plain)
    {
        var (stiff, contraction) = (StiffnessMPa.Low!.Value, SideContraction.High!.Value);
        if (all.Any(section =>
            {
                var area = section.AreaMm2 * section.AreaMm2;
                var turn = area * area / (40 * (section.SecondMomentMm4 + section.SideMomentMm4));
                var most = 4.013 * stiff * Math.Sqrt(section.SideMomentMm4 * turn / (2 * (1 + contraction))) / (length.High!.Value * length.High.Value);
                return section.SideMomentMm4 < section.SecondMomentMm4 * (1 - Bar.OnTheLimit) && force.High > most / 3;
            }))
            yield return Sideways;
        if (all.Any(section =>
            {
                var slim = section.Solid ? 1 : section.ThinnestMm() / Math.Max(section.WidthMm, section.ThicknessMm);
                return plain.High > 0.3 * slim * slim;
            }))
            yield return ThinWall;
    }

    // The weight of the bar and of what it carries can act along the force or against it. It gives the moment M at the held end. No section has a
    // larger moment, so M over the weakest section is the most that the weight can do.
    private LowHigh WithWeight(List<Section> all, Section held)
    {
        static double Strength(Section section) => section.SecondMomentMm4 / section.FarthestFibreMm;
        var weight = LowHigh.Exact(WeightPerDensity * CarriedMm4 / LengthMm * Math.Max(1, Strength(held) / all.Min(Strength)))
            .Times(new(0, null, DensityKgPerM3.High, DensityKgPerM3.State));
        return new(
            ForceN.Low is { } low && weight.High is { } less ? Math.Max(0, low - less) : null,
            ForceN.Value,
            ForceN.Plus(weight).High,
            Bar.Weakest(ForceN.State, DensityKgPerM3.State));
    }

    private (Verdict, string?) Word(List<Section> all, LowHigh stretch, LowHigh plain, bool cornerIsNotKnown)
    {
        // The stiffness of the bars of another person needs the margin (registry.md, section 11.3). The limit of the stretch has its own
        // reduction, and a refusal has no margin.
        var his = StiffnessMPa.State is ValueState.Typed or ValueState.Measured;
        var limit = new LowHigh(his ? StretchLimit.Low : StretchLimit.DividedBy(LowHigh.Exact(Margin)).Low, null, StretchLimit.High, StretchLimit.State);
        var word = Bar.Word(stretch, limit);
        if (word is Verdict.NotVerified or Verdict.Refused)
            return (word, word == Verdict.Refused ? Thickness : null);

        // The factor of the corner is known for a length from 5 to 40 times the thickness.
        var slender = LengthMm >= 5 * all.Max(section => section.ThicknessMm) * (1 - Bar.OnTheLimit) && LengthMm <= 40 * all.Min(section => section.ThicknessMm) * (1 + Bar.OnTheLimit);
        var hollow = !FillingIsKnown && all.Any(section => Math.Min(section.WidthMm, section.ThicknessMm) > ClosedThicknessMm + 1e-6);

        // If a round corner would not be enough, the force or the material decides.
        var numbers = cornerIsNotKnown ? Bar.Word(new(plain.Low, null, plain.Times(LowHigh.Exact(CornerMost)).High, plain.State), limit) : word;
        if (numbers != Verdict.Good)
        {
            // The filling comes first, because the person can name it. Then the wider range of the force and of the material decides.
            var wide = ForceN.High / Math.Max(ForceN.Low!.Value, 1e-9) > StiffnessMPa.High / StiffnessMPa.Low;
            return (Verdict.Depends, !FillingIsKnown ? Filling : wide ? Force : Stiffness);
        }
        if (!HolderIsDrawn)
            return (Verdict.Depends, Holder);
        if (cornerIsNotKnown)
            return (Verdict.Depends, Corner);
        if (hollow)
            return (Verdict.Depends, Filling);
        return slender ? (Verdict.Good, null) : (Verdict.Depends, Length);
    }
}
