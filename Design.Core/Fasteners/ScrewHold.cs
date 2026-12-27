using Design.Values;

namespace Design.Core.Fasteners;

// ADR-0882 (row B11.5, TASK-1744): the force along its axis that a screw holds, for a short time at room temperature. It is calculated, not measured. Each mode of
// failure has a force with a low and a high side. The low side of the joint is the smallest low side of all the modes, and it exists only when each mode has one.
// The high side is the smallest high side of the modes that free the screw. Lengths are in mm, strengths in MPa and forces in N.
internal static class ScrewHold
{
    public const string Thread = "thread";
    public const string Boss = "boss";
    public const string LidPulled = "lid";
    public const string NutPunched = "nut-punch";
    public const string HeadSinks = "head-sinks";
    public const string WasherSinks = "washer-sinks";
    public const string NutSinks = "nut-sinks";
    public const string ScrewBreaks = "screw";

    // The low side of a strength of a print is for a part with no holes. This factor is for a real part.
    private const double Layers = 0.66;

    // The rules of the makers for a screw straight in plastic, as parts of its diameter. Out of them no source gives the low side.
    private const double SmallestHole = 0.70;
    private const double LargestHole = 0.85;
    private const double Needed = 2;
    private const double Same = 1e-6;

    private static readonly LowHigh Pi = new(Math.PI, Math.PI, Math.BitIncrement(Math.PI), ValueState.Standard);
    private static readonly LowHigh Shear = new(0.45, null, LowHigh.Exact(1).DividedBy(LowHigh.Exact(3)).SquareRoot().High, ValueState.Published);
    private static readonly LowHigh Metal = LowHigh.Exact(400);
    private static readonly LowHigh Unknown = new(null, null, null, ValueState.Unknown);

    // What holds the end of the screw: the plastic around its thread, or a nut. Solid is the plastic above the nut: walls and skins only at its low side.
    public abstract record Anchor(LowHigh Pull);

    public sealed record Plastic(LowHigh Diameter, LowHigh Engagement, LowHigh Hole, LowHigh BossWidth, LowHigh Pull) : Anchor(Pull);

    public sealed record Nut(LowHigh Face, LowHigh Hole, LowHigh Solid, LowHigh Pull) : Anchor(Pull);

    // The first piece. A sheet gives the smallest and the largest outside of a washer with two states.
    public sealed record Lid(LowHigh Thickness, LowHigh Hole, LowHigh Head, LowHigh Pull, LowHigh? WasherSmallest = null, LowHigh? WasherLargest = null);

    public sealed record Mode(string Name, LowHigh Force, bool Frees = true);

    // Low uses only the values that are sure. Possible also uses the unconfirmed values, so it is no proof. Unsure are the modes with a low side that needs one of them
    // or that no value gives. Weakest is the mode of the low side, or the mode of the high side when there is no low side.
    public sealed record Hold(double? Low, double? Possible, double? High, string? Weakest, IReadOnlyList<string> Unsure)
    {
        public Verdict Word(LowHigh asked, bool forMonths = false)
            => !IsSure(asked) || !(asked.High > 0) ? Verdict.NotVerified
                : asked.Low > High ? Verdict.Refused
                : forMonths ? Verdict.NotVerified
                : asked.High <= Low ? Verdict.Good
                : Possible is null || High is null || asked.High <= Possible ? Verdict.NotVerified
                : Verdict.Depends;

        // The torque in N·mm that gives the low side with no friction, so it is less than the true one. Only for a nut or an insert: a screw straight in plastic has no such rule.
        public double? SafeTorque(double pitch)
            => Low is { } low ? LowHigh.Exact(low).Times(LowHigh.Exact(pitch)).DividedBy(LowHigh.Exact(2).Times(Pi)).Low : null;
    }

    // The strength of a print from its values in the plane of the layers and across them: the direction of the force in the print is not known.
    public static LowHigh PullOf(LowHigh inPlane, LowHigh across) => new(
        inPlane.Low is { } a && across.Low is { } b ? LowHigh.Exact(Math.Min(a, b)).Times(LowHigh.Exact(Layers)).Low : null,
        null,
        inPlane.High is { } c && across.High is { } d ? Math.Max(c, d) : null,
        inPlane.State < across.State ? inPlane.State : across.State);

    // The smallest section of the metal of a metric screw, in mm².
    public static LowHigh Core(ScrewTable.Size size)
        => Area(LowHigh.Exact(size.Diameter).Minus(LowHigh.Exact(1.2269).Times(LowHigh.Exact(size.Pitch))), LowHigh.Exact(0));

    public static Hold Of(Anchor anchor, Lid lid, LowHigh core)
    {
        var (all, sure) = (Modes(anchor, lid, core, value => value), Modes(anchor, lid, core, value => IsSure(value) ? value : Unknown));
        var low = Least(sure);
        var first = sure.Where(mode => mode.Frees && mode.Force.High is not null).MinBy(mode => mode.Force.High);
        return new Hold(low, Least(all), first?.Force.High, low is null ? first?.Name : sure.MinBy(mode => mode.Force.Low)!.Name,
            [.. sure.Zip(all).Where(pair => pair.First.Force.Low is null || pair.First.Force.Low != pair.Second.Force.Low).Select(pair => pair.First.Name)]);
    }

    private static double? Least(List<Mode> modes) => modes.Any(mode => mode.Force.Low is null) ? null : modes.Min(mode => mode.Force.Low);

    private static bool IsSure(LowHigh value) => value.State >= ValueState.Chosen;

    private static List<Mode> Modes(Anchor anchor, Lid lid, LowHigh core, Func<LowHigh, LowHigh> use)
    {
        var (pull, lidPull, lidHole, head) = (use(anchor.Pull), use(lid.Pull), use(lid.Hole), use(lid.Head));
        var face = head;
        if (lid.WasherSmallest is not null || lid.WasherLargest is not null)
        {
            // The washer is on the head side: it never makes the face smaller than the head.
            var (small, large) = (use(lid.WasherSmallest ?? Unknown).Low, use(lid.WasherLargest ?? Unknown).High);
            var low = small > head.Low ? small : head.Low;
            face = new LowHigh(low, null, large is { } l && head.High is { } h ? Math.Max(Math.Max(l, h), low ?? 0) : null, head.State);
        }

        List<Mode> modes =
        [
            new(LidPulled, Product(Pi, face, use(lid.Thickness), lidPull, Shear)),
            new(face.Low > head.Low ? WasherSinks : HeadSinks, Product(Area(face, lidHole), lidPull), Frees: false),
            new(ScrewBreaks, Product(use(core), Metal), Frees: false),
        ];
        if (anchor is Nut nut)
        {
            modes.Add(new(NutPunched, Product(Pi, use(nut.Face), use(nut.Solid), pull, Shear)));
            modes.Add(new(NutSinks, Product(Area(use(nut.Face), use(nut.Hole)), pull), Frees: false));
        }
        else if (anchor is Plastic plastic)
        {
            var (d, length, hole, boss) = (use(plastic.Diameter), use(plastic.Engagement), use(plastic.Hole), use(plastic.BossWidth));
            var thread = Product(Pi, d, length, pull, Shear);
            var isInRules = hole.Low >= (SmallestHole * d.High) - Same && hole.High <= (LargestHole * d.Low) + Same
                && boss.Low >= (Needed * d.High) - Same && length.Low >= (Needed * d.High) - Same;
            modes.Add(new(Thread, isInRules ? thread : new LowHigh(null, null, thread.High, thread.State)));
            modes.Add(new(Boss, Product(Area(boss, hole), pull)));
        }

        return modes;
    }

    // The ring between two circles. A ring with a hole that can be wider than its face has a low side of 0.
    private static LowHigh Area(LowHigh face, LowHigh hole)
    {
        var (outside, inside) = (FromZero(face), FromZero(hole));
        var ring = outside.Times(outside).Minus(inside.Times(inside));
        var (low, high) = (face.Low is null || ring.Low is null ? null : (double?)Math.Max(0, ring.Low.Value), ring.High is { } h ? (double?)Math.Max(0, h) : null);
        return Product(new LowHigh(low, null, high, ring.State), Pi, LowHigh.Exact(0.25));
    }

    // LowHigh.Times needs a low side for its high side. Each factor here is 0 or more, so an unknown low side is 0 for the high side only.
    private static LowHigh Product(params LowHigh[] factors)
    {
        var product = factors.Select(FromZero).Aggregate((a, b) => a.Times(b));
        return factors.All(factor => factor.Low is not null) ? product : new LowHigh(null, null, product.High, product.State);
    }

    private static LowHigh FromZero(LowHigh value) => new(value.Low ?? 0, null, value.High, value.State);
}
