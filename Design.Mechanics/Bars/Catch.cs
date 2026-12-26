using Design.Values;

namespace Design.Mechanics.Bars;

// A catch: an arm bends when it passes a bump. These are the laws of docs/design/objects.md, section 3.3, and docs/design/sheets/resistance.md,
// A4 and A5, in mm, N and MPa. The low side of a force says if the catch holds, and the high side says if a hand opens it. Outside the range
// of a law the answer has no number, or its low side is 0, or it has no high side: none of these can prove the word "good". A size has its
// drawn number as the typical number.
//
// A pull at the edge of the arm moves the force: with a force F along the arm, a size h along the bend and an overlap u, the force across the
// arm is the force of a straight bar divided by 1 + (F / force across) (0.75 h - 1.2 u) / L. The test checks this with the exact bar.
public abstract record Catch
{
    // The stiffness and the friction come from the bars of another person, so "good" needs this margin (registry.md, section 11.3).
    private const double Margin = 1.2;

    // The bound of our own sine, and the same bound for an angle in degrees, made larger.
    private const double SineError = 1e-12;
    private const double AngleError = 1e-9;

    protected static readonly LowHigh One = LowHigh.Exact(1);
    private static readonly LowHigh Two = LowHigh.Exact(2);

    public required LowHigh LengthMm { get; init; }

    // The size of the arm in the direction in which it bends, and its other size.
    public required LowHigh AlongBendMm { get; init; }

    public required LowHigh AcrossBendMm { get; init; }

    // The radius of the inner corners at the held end, as it is made.
    public required LowHigh RootRadiusMm { get; init; }

    public required LowHigh StiffnessMPa { get; init; }

    public required LowHigh SideContraction { get; init; }

    public required LowHigh Friction { get; init; }

    // How much the print rounds the corners of the bump and of the hook, from 0 to its largest value.
    public required LowHigh PrintedCornersMm { get; init; }

    // How far the arms must move to pass: the mean of the arms, which gives the force, and one arm alone, which gives the stretch.
    public abstract LowHigh OverlapMm { get; }

    protected abstract LowHigh OverlapOfOneArmMm { get; }

    protected abstract LowHigh Arms { get; }

    // The angle between the face of the bump and the slide.
    protected abstract LowHigh Face { get; }

    // The low stiffness of the arm over the one of a bar with a perfect clamp. Its high side is 1. Outside the range of the law it
    // has no number, and its low side is 0 when only the low force has no proof.
    protected abstract LowHigh SoftRoot { get; }

    // The stiffness of the arm over the one of a bar with a perfect clamp. The high side is this clamp, for an arm so wide that its sides
    // cannot contract. The length is at least 5 times the size along the bend, and at most 40 times, as in the calculation of the corner factor.
    // The overlap is at most 0.6 of the size along the bend: above 0.625 the pull makes the arm stiffer than the clamp. A pull near the lock of
    // the face does this too, so its moment on the overlap is at most the moment of the force across. In the exact bar the limit is 1.35 times.
    // Then F L^2 / (E I) stays below 0.4, the limit of a small bend.
    public LowHigh RootFactor
    {
        get
        {
            LowHigh[] inputs = [LengthMm, AlongBendMm, AcrossBendMm, StiffnessMPa, SideContraction, Friction, OverlapOfOneArmMm];
            var root = SoftRoot;
            if (root.High is null || !inputs.All(input => input.Low >= 0) || !(SideContraction.High <= 0.5))
                return Bar.NotKnown;
            var stiff = Within(LengthMm.Value / AlongBendMm.Value, 5, 40) && OverlapOfOneArmMm.High <= 0.6 * AlongBendMm.Low
                && SlidePerCross.High * OverlapOfOneArmMm.High <= LengthMm.Low;
            var clamp = One.DividedBy(One.Minus(SideContraction.Times(SideContraction)));
            return new(root.Low, null, stiff ? clamp.High : null, Bar.Weakest(root.State, inputs.Min(input => input.State)));
        }
    }

    // The force across one arm for 1 mm.
    public LowHigh ArmNPerMm => StiffnessMPa.Times(AcrossBendMm).Times(Cube(AlongBendMm)).DividedBy(Cube(LengthMm)).DividedBy(LowHigh.Exact(4)).Times(RootFactor);

    public LowHigh ArmForceN => ArmNPerMm.Times(OverlapMm);

    // The pull along the slide that the arms resist.
    public LowHigh HoldN => ArmForceN.Times(SlidePerCross).Times(Arms);

    // The caller gives the force that presses the lid on its slide. This is the weight of the lid. One clip alone also presses the lid
    // against the opposite wall with ArmForceN, and two equal arms do not.
    public LowHigh OpeningN(LowHigh pressesN) => HoldN.Plus(Friction.Times(NotNegative(pressesN)));

    // The push of the closing presses the edge of the arm, so the arm gets stiffer. A deep overlap takes a part of this away, so the low side
    // is 0.
    public LowHigh ClosingN(LowHigh pressesN)
    {
        var closing = HoldN.DividedBy(One.Minus(EdgePush.Times(LowHigh.Exact(1.5)))).Plus(Friction.Times(NotNegative(pressesN)));
        return new(0, null, closing.High, closing.State);
    }

    // The largest stretch of a fibre at the held end, as a part of 1. The low side is the soft root with no factor for the corner.
    // An arm of the lid has one round corner, and its factor is 1.31 to 1.37 for a given force. Here the overlap is given, and the force is the one of a
    // perfect clamp. The real end gives way by 0.354 of the size along the bend or more, so its force is smaller: 1.37 / (1 + 0.354 / 17.2)^3 = 1.29 for
    // the longest arm that the law knows, and less for a shorter one. So 1.3 is the high side here (R-0701, TASK-1639).
    public LowHigh Stretch
    {
        get
        {
            var bend = LowHigh.Exact(1.5).Times(AlongBendMm).Times(OverlapOfOneArmMm).DividedBy(LengthMm).DividedBy(LengthMm);
            var low = bend.Times(RootFactor);
            // 1 + a / (2 - 3 a) = (1 - a) / (1 - 1.5 a), with a only one time above and one time below.
            var push = One.Plus(EdgePush.DividedBy(Two.Minus(EdgePush.Times(LowHigh.Exact(3)))));
            var high = bend.Times(Bar.CornerFactor(RootRadiusMm, Drawn(AlongBendMm))).Times(push);
            return new(low.Low, null, low.High is null ? null : high.High, Bar.Weakest(low.State, high.State));
        }
    }

    protected LowHigh SlidePerCross => AlongFactor(Friction, Face);

    // The moment of the push at the edge of the arm, over the moment of the force across it. Above 0.5 the largest stretch is no more at the
    // held end, so the law has no high side.
    private LowHigh EdgePush
    {
        get
        {
            var push = SlidePerCross.Times(AlongBendMm).DividedBy(Two).DividedBy(LengthMm);
            return new(push.Low, null, push.High <= 0.5 ? push.High : null, push.State);
        }
    }

    // The force along the slide for a force of 1 across it. A face that can lock itself has no number: a pull does not open it.
    public static LowHigh AlongFactor(LowHigh friction, LowHigh faceDegrees)
    {
        var (sine, cosine) = Turn(faceDegrees);
        var rubs = NotNegative(friction);
        var factor = rubs.Times(cosine).Plus(sine).DividedBy(cosine.Minus(rubs.Times(sine)));
        return factor.High is null ? Bar.NotKnown : factor;
    }

    // The tilt from which a lid with no catch slides: 0 is flat, and 90 has the opening down.
    public static LowHigh SlideDegrees(LowHigh friction) => friction is { Low: >= 0 and var low, High: { } high }
        ? new(Math.Max(0, Angle(low) - AngleError), null, Angle(high) + AngleError, friction.State)
        : Bar.NotKnown;

    // The angle of the face from which a pull does not open the catch.
    public static LowHigh LockDegrees(LowHigh friction) => LowHigh.Exact(90).Minus(SlideDegrees(friction));

    // How strongly the lid pulls along its slide in a box upside down at this tilt, with things on the lid. The friction of the things never
    // pushes more than the slope asks.
    public static LowHigh PullN(LowHigh lidKg, LowHigh thingsKg, LowHigh thingsFriction, LowHigh lidFriction, LowHigh tiltDegrees)
    {
        var (sine, cosine) = Turn(tiltDegrees);
        var rubs = NotNegative(lidFriction).Times(cosine);
        var pushes = NotNegative(thingsFriction).Times(cosine);
        pushes = new(Smaller(pushes.Low, sine.Low), null, Smaller(pushes.High, sine.High), Bar.Weakest(pushes.State, sine.State));
        return NotNegative(lidKg).Times(sine.Minus(rubs)).Plus(NotNegative(thingsKg).Times(pushes.Minus(rubs))).Times(LowHigh.Exact(FreeFall.Gravity));
    }

    // The tilt with the largest pull, for the worse side of each value. Up to the slope of the friction of the things, the pull grows. After
    // it, the pull is g (lid x sine + run x cosine).
    public static double? WorstTiltDegrees(LowHigh lidKg, LowHigh thingsKg, LowHigh thingsFriction, LowHigh lidFriction)
    {
        if (lidKg.High is not { } lid || thingsKg.High is not { } things || thingsFriction.High is not { } friction || lidFriction.Low is not { } rubs)
            return null;
        var run = things * friction - rubs * (lid + things);
        return run > 0 ? Angle(Math.Max(friction, lid / run)) : 90;
    }

    // The mass of a body. No solid has more than 23 000 kg/m3, and below 100 there are only foams, which hold no catch. So a density outside
    // comes from a wrong unit. A mass that is too small would give a false "good".
    public static LowHigh MassKg(LowHigh volumeMm3, LowHigh densityKgPerM3)
        => volumeMm3.Low > 0 && densityKgPerM3.Low >= 100 && densityKgPerM3.High <= 23_000
            ? volumeMm3.Times(densityKgPerM3).DividedBy(LowHigh.Exact(1e9))
            : Bar.NotKnown;

    public static LowHigh WeightN(LowHigh massKg) => massKg.Times(LowHigh.Exact(FreeFall.Gravity));

    // The word of "the lid does not fall": the pull on the lid against the hold, with the margin.
    public static Verdict WordOfHold(LowHigh pullN, LowHigh holdN) => Bar.Word(pullN, new(WithMargin(holdN), null, holdN.High, holdN.State));

    // A number for the person, rounded to the safe side when more is better.
    public static double RoundedDown(double number, int decimals)
    {
        var steps = 1.0;
        for (var i = 0; i < decimals; i++)
            steps *= 10;
        return Math.Floor(number * steps) / steps;
    }

    // The overlap of a bump after the play and the rounded corners. A play below 0 is a lid that does not enter. This is a line of the gap,
    // and not a larger bend.
    protected LowHigh Overlap(LowHigh bumpMm, LowHigh playMm) => AtLeastZero(bumpMm.Minus(AtLeastZero(playMm)).Minus(NotNegative(PrintedCornersMm)));

    protected static LowHigh AtLeastZero(LowHigh number)
        => new(number.Low is { } low ? Math.Max(0, low) : null, null, number.High is { } high ? Math.Max(0, high) : null, number.State);

    protected static double? WithMargin(LowHigh number) => number.DividedBy(LowHigh.Exact(Margin)).Low;

    protected static LowHigh MassOf(LowHigh weightN) => NotNegative(weightN).DividedBy(LowHigh.Exact(FreeFall.Gravity));

    protected static LowHigh Drawn(LowHigh size) => new(size.Value, size.Value, size.Value, size.State);

    protected static LowHigh Cube(LowHigh number) => number.Times(number).Times(number);

    protected static LowHigh NotNegative(LowHigh number) => number.Low >= 0 ? number : Bar.NotKnown;

    protected static bool Within(double? number, double low, double high) => number >= low * (1 - Bar.OnTheLimit) && number <= high * (1 + Bar.OnTheLimit);

    private static double? Smaller(double? a, double? b) => a is { } x && b is { } y ? Math.Min(x, y) : null;

    // The sine and the cosine of an angle from 0 to 90 degrees. There the sine only grows and the cosine only falls.
    private static (LowHigh Sine, LowHigh Cosine) Turn(LowHigh degrees)
    {
        if (degrees is not { Low: >= 0 and var from, High: <= 90 and var to })
            return (Bar.NotKnown, Bar.NotKnown);
        var (low, high) = (SineCosine.Of(from * SineCosine.Degree), SineCosine.Of(to * SineCosine.Degree));
        LowHigh Sides(double below, double above) => new(Math.Max(0, below - SineError), null, Math.Min(1, above + SineError), degrees.State);
        return (Sides(low.Sine, high.Sine), Sides(high.Cosine, low.Cosine));
    }

    // The angle in degrees, from 0 to 90, with this tangent: 60 halvings.
    private static double Angle(double tangent)
    {
        var (low, high) = (0.0, 90.0);
        for (var i = 0; i < 60; i++)
        {
            var middle = (low + high) / 2;
            var (sine, cosine) = SineCosine.Of(middle * SineCosine.Degree);
            (low, high) = sine < tangent * cosine ? (middle, high) : (low, middle);
        }
        return low;
    }
}

// The values of a catch that can decide its word.
public enum CatchInput
{
    Stiffness,
    Friction,
    Bump,
    SidePlay,
    PrintedCorners,
    Length,
    AlongBend,
    AcrossBend,
}

// The two arms at the sides of a sliding lid (docs/design/objects.md, section 3.2). They bend in the plane of the lid, and each one passes a
// bump of 45 degrees on the box.
public sealed record SideArms : Catch
{
    // The box hits its stop and jumps back with 0.9 of its speed.
    private const double Bounce = 1.9;

    public required LowHigh BumpMm { get; init; }

    // The two sides together.
    public required LowHigh SidePlayMm { get; init; }

    public override LowHigh OverlapMm => Overlap(BumpMm, SidePlayMm.DividedBy(LowHigh.Exact(2)));

    // The lid can lie against one side, so one arm can have the whole bump.
    protected override LowHigh OverlapOfOneArmMm => new(OverlapMm.Low, null, AtLeastZero(BumpMm).High, OverlapMm.State);

    // The lid can turn in its play, so one arm can pass before the other one.
    protected override LowHigh Arms => new(1, null, 2, ValueState.Standard);

    protected override LowHigh Face => LowHigh.Exact(45);

    // The plate gives way at the root of the arm. Our plane calculation checked this law for these sizes and for a friction up to 0.38. The
    // longest length is the worse one, because the whole stiffness falls with the length.
    protected override LowHigh SoftRoot
    {
        get
        {
            if (!IsInRange(LengthMm.Value, AlongBendMm.Value) || LengthMm.High is not { } longest)
                return Bar.NotKnown;
            var ratio = One.Plus(Drawn(AlongBendMm).DividedBy(LowHigh.Exact(longest)));
            return new(Friction.Low <= 0.38 ? One.DividedBy(Cube(ratio).Times(ratio).Times(ratio)).Low : 0, null, 1, ratio.State);
        }
    }

    // The drawn sizes that the law of the root knows.
    public static bool IsInRange(double? lengthMm, double? alongBendMm) => Within(lengthMm / alongBendMm, 6.25, 17.2) && Within(alongBendMm, 3.2, 6.4);

    // The value that helps a word most when it goes to the middle of its two sides (docs/design/sheets/resistance.md, A4). Margin gives how good the
    // word is: more is better. A value with a side that nobody knows cannot go to a middle.
    public CatchInput Decides(Func<SideArms, double?> margin)
    {
        static LowHigh Middle(LowHigh number) => number is { Low: { } low, High: { } high } ? new((low + high) / 2, (low + high) / 2, (low + high) / 2, number.State) : number;
        return new (CatchInput Input, SideArms Arms)[]
        {
            (CatchInput.Stiffness, this with { StiffnessMPa = Middle(StiffnessMPa) }),
            (CatchInput.Friction, this with { Friction = Middle(Friction) }),
            (CatchInput.Bump, this with { BumpMm = Middle(BumpMm) }),
            (CatchInput.SidePlay, this with { SidePlayMm = Middle(SidePlayMm) }),
            (CatchInput.PrintedCorners, this with { PrintedCornersMm = Middle(PrintedCornersMm) }),
            (CatchInput.Length, this with { LengthMm = Middle(LengthMm) }),
            (CatchInput.AlongBend, this with { AlongBendMm = Middle(AlongBendMm) }),
            (CatchInput.AcrossBend, this with { AcrossBendMm = Middle(AcrossBendMm) }),
        }.MaxBy(changed => margin(changed.Arms) ?? double.NegativeInfinity).Input;
    }

    // The things on the lid that the catch holds for sure, at any tilt and with any friction, because the arms do not bend up or down. No low
    // side: nothing is sure.
    public LowHigh SureMassKg(LowHigh weightN) => SpareN(weightN).DividedBy(LowHigh.Exact(FreeFall.Gravity));

    // The acceleration along the slide that keeps the lid shut, with the opening down. One that starts at once moves the lid two times as far.
    public LowHigh SureAcceleration(LowHigh weightN, bool startsAtOnce)
        => SpareN(weightN).DividedBy(MassOf(weightN)).DividedBy(LowHigh.Exact(startsAtOnce ? 2 : 1));

    // The work to pass the catch: at least one arm, at most both arms with the friction on the whole way.
    public LowHigh WorkMJ(LowHigh weightN, LowHigh hookMm, LowHigh crestMm, LowHigh wayMm)
    {
        var both = ArmForceN.Times(OverlapMm).Times(SlidePerCross);
        var rubs = ArmForceN.Times(LowHigh.Exact(2)).Times(NotNegative(hookMm).Plus(NotNegative(crestMm))).Plus(NotNegative(weightN).Times(NotNegative(wayMm)));
        var all = both.Plus(rubs.Times(Friction));
        return new(both.DividedBy(LowHigh.Exact(2)).Low, null, all.High, all.State);
    }

    // The speed of a box that stops at once, in m/s. Below the low side the lid stays shut, and above the high side it opens. No low side: no
    // speed is sure. The high side is not for a box with its opening up, because the lid then also lifts its weight.
    public LowHigh SpeedThatOpens(LowHigh weightN, LowHigh workMJ, bool openingDown)
    {
        LowHigh Speed(LowHigh energyMJ) => energyMJ.DividedBy(LowHigh.Exact(500)).DividedBy(MassOf(weightN)).SquareRoot();
        var falls = openingDown ? NotNegative(weightN).Times(new(OverlapMm.Low, null, OverlapMm.Low, OverlapMm.State)) : LowHigh.Exact(0);
        var sure = new LowHigh(WithMargin(workMJ), null, null, workMJ.State).Minus(falls);
        var opens = Speed(workMJ);
        return new(sure.Low > 0 ? Speed(sure).DividedBy(LowHigh.Exact(Bounce)).Low : null, null, opens.High, Bar.Weakest(sure.State, opens.State));
    }

    // A shake that comes and goes can find the own beat of the lid on its catch, so no number of this file answers it.
    public static Verdict WordOfRepeatedShake => Verdict.NotVerified;

    // With no slits nothing bends, so the lid passes only if this number is below 0: the two bumps less the play of the two sides.
    public static LowHigh StuckMm(LowHigh bumpMm, LowHigh sidePlayMm) => bumpMm.Times(LowHigh.Exact(2)).Minus(sidePlayMm);

    // What the hold with its margin leaves above the weight of the lid.
    private LowHigh SpareN(LowHigh weightN)
    {
        var spare = new LowHigh(WithMargin(HoldN), null, null, HoldN.State).Minus(NotNegative(weightN));
        return new(spare.Low > 0 ? spare.Low : null, null, null, spare.State);
    }
}

// One clip on a thick wall (docs/design/sheets/resistance.md, A5). The hook is flush with the arm, and the slope is on the other part. So the
// slope does not turn with the arm, and the force acts at the edge of the arm. The two faces of the slope have the same angle.
public sealed record Clip : Catch
{
    // Measured with the lid against the side of the clip.
    public required LowHigh UndercutMm { get; init; }

    // The two sides together. The lid can lie against the side of the clip or against the other side, so the clip loses from nothing to the
    // whole play.
    public required LowHigh PlayMm { get; init; }

    // False for a tooth that stands out of the arm: it turns with the arm, and its force acts farther from the arm. The exact bar then gives
    // 17.6 N to open the clip of STR-15 with the undercut 1.5, and this law gives 25.1 N. So such a clip has no number.
    public required bool SlopeIsOnTheOtherPart { get; init; }

    // How thick the body is behind the held end.
    public required LowHigh BodyMm { get; init; }

    public required LowHigh FaceDegrees { get; init; }

    public override LowHigh OverlapMm => Overlap(UndercutMm, new(0, null, AtLeastZero(PlayMm).High, PlayMm.State));

    protected override LowHigh OverlapOfOneArmMm => OverlapMm;

    protected override LowHigh Arms => One;

    protected override LowHigh Face => FaceDegrees;

    // The low force is 0.9 of the one of a bar that is longer by half of its drawn size along the bend. The 0.9 must also hold the pull of the
    // opening, which makes a short arm with a small overlap softer. If it does not, the low side is 0.
    protected override LowHigh SoftRoot
    {
        get
        {
            var along = Drawn(AlongBendMm);
            var held = Bar.HeldLength(LengthMm, along, BodyMm);
            if (!SlopeIsOnTheOtherPart || !(LengthMm.Value / along.Value >= 3 * (1 - Bar.OnTheLimit)) || held.High is not { } longest || LengthMm.High is not { } length)
                return Bar.NotKnown;
            var low = Cube(LowHigh.Exact(length).DividedBy(LowHigh.Exact(longest))).Times(LowHigh.Exact(0.9)).Low;
            var pull = SlidePerCross.Low * (0.75 * AlongBendMm.High - 1.2 * OverlapMm.Low) / LengthMm.Low;
            return new(pull <= 1 / 0.9 - 1 ? low : 0, null, 1, held.State);
        }
    }
}
