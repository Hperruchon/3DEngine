using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Core.Data;
using Design.Core.Persistence;
using Design.Kernel;
using Design.Making;
using Design.Mechanics.Bars;
using Design.Values;

namespace Design.Core.Queries;

// What the calculation of a catch reads besides CatchReading: the two solids, how the two parts are made, and the check of the gaps.
internal sealed record CatchParts(KernelSolid Lid, KernelSolid Box, MadePart LidMade, MadePart BoxMade, Func<CancellationToken, QueryHandlerResult> Gaps);

// ADR-0814 items 4 to 7 (row B5.6, TASK-1639): the words of a catch. The sizes come from the two solids (CatchShape), the law from Design.Mechanics
// (SideArms), and the play from the check of the gaps.
internal sealed class CatchAnswer
{
    // The force of a hand at the edge of a part (docs/design/sheets/resistance.md, A7).
    private static readonly LowHigh Hand = new(22.2, 22.2, 22.2, ValueState.Published);

    // How much a printed corner loses, in mm (docs/design/sheets/resistance.md, A6).
    private static readonly LowHigh PrintedCorners = new(0, null, 0.12, ValueState.Published);

    // The friction of the unknown things on the lid. Above 1 the pull changes only a little.
    private static readonly LowHigh ThingsFriction = new(0, null, 1, ValueState.Chosen);

    private const int NoProcessGrade = 14;

    private readonly CatchReading _reading;
    private readonly CatchParts _parts;
    private readonly CatchMatter _matter;
    private readonly CancellationToken _ct;
    private readonly HashSet<string> _unverified = [];

    // The layers of the lid, when they lie flat in it and each value is known.
    private (LayerHeight Height, ValueState State)? _layers;

    private CatchAnswer(CatchReading reading, CatchParts parts, CancellationToken ct) => (_reading, _parts, _matter, _ct) = (reading, parts, reading.Matter, ct);

    public static CatchCheckInfo Of(CatchReading reading, CatchParts? parts, CancellationToken ct)
        => parts is null ? Info([NotKnown(CatchWords.NoBody)], []) : new CatchAnswer(reading, parts, ct).Answer();

    // The long form has one number in each member, and one list for what the word leaves out.
    public static CalculationAnswer Kept(CatchCheckInfo info) => new([.. info.Lines.Select(line => new ResultLine(line.Name, Verdicts.Of(line.Verdict), line.Reason,
        [.. line.Numbers.SelectMany(number => new (string Name, double? Side)[] { (number.Name + "-low", number.Low), (number.Name + "-high", number.High) }
            .Where(side => side.Side is not null).Select(side => new ResultNumber(side.Name, side.Side!.Value, number.Unit)))]))])
    {
        NotCounted = [.. info.NotCounted, .. info.Unverified.Select(word => "supposed-" + word)],
    };

    private static CatchCheckInfo Info(IReadOnlyList<CatchLine> lines, IEnumerable<string> unverified)
        => new(Verdicts.Token(Verdicts.Worst([.. lines.Select(line => Verdicts.Of(line.Verdict))])), lines, [.. unverified.Order(StringComparer.Ordinal)], CatchWords.NotCounted);

    private static CatchLine Line(string name, Verdict word, string? reason, params CatchNumber[] numbers) => new(name, Verdicts.Token(word), word == Verdict.Good ? null : reason, numbers);

    private static CatchLine NotKnown(string reason, params CatchNumber[] numbers) => Line(CatchWords.Falls, Verdict.NotVerified, reason, numbers);

    private static CatchNumber Number(string name, LowHigh range, string unit) => new(name, range.Low, range.High, unit);

    private CatchCheckInfo Answer()
    {
        if (_reading.HasOtherJoint)
            return Stop(CatchWords.OtherJoint);
        if (_reading.WayOut is not { } way)
            return Stop(CatchWords.NoWay);
        if (_matter.Missing is { } missing)
            return Stop(missing);
        if (_reading.Friction is not { Low: >= 0, High: not null, State: > ValueState.Unconfirmed })
            return Stop(_reading.Box!.HasMaterial ? CatchWords.MissingValue : CatchWords.NoMaterial);

        if (_reading.Clip is { } clip)
            return OfClip(clip);

        var shape = new CatchShape(_parts.Lid, _parts.Box, Vector3R.FromDoubles(way.X, way.Y, way.Z), _ct);
        if (shape.Reason is { } fault)
            return Stop(fault);
        if (_reading.IsFrictionFromLibrary)
            _unverified.Add(CatchWords.LibraryFriction);
        var gap = GapOf(shape.Play, shape.BoxWidth, shape.LidWidth);
        if (gap.Play is not { High: { } widest } play)
            return Stop(CatchWords.NoError, gap.Line);
        if (!shape.IsHeld(widest))
            return Stop(CatchWords.NotHeld, gap.Line);

        if (!shape.HasBumps)
            return play.Low > 0
                ? Info([Line(CatchWords.Falls, Verdict.Refused, CatchWords.NoCatch, Number(CatchWords.Slides, Catch.SlideDegrees(_reading.Friction), "deg")), gap.Line], _unverified)
                : Stop(CatchWords.SidePlay, gap.Line);
        if (Around(shape.Bump, _parts.BoxMade) is not { } bump)
            return Stop(CatchWords.NoError, gap.Line);
        if (!shape.HasArms)
        {
            var stuck = SideArms.StuckMm(bump, play);
            var number = Number(CatchWords.Stuck, stuck, "mm");
            return stuck.Low > 0 ? Info([Line(CatchWords.Falls, Verdict.Refused, CatchWords.NothingBends, number), gap.Line], _unverified) : Info([NotKnown(CatchWords.ArmShape, number), gap.Line], _unverified);
        }

        if (LayersFault(shape.Normal) is { } layers)
            return Stop(layers, gap.Line);
        if (Around(shape.Length, _parts.LidMade) is not { } length || Around(shape.Along, _parts.LidMade) is not { } along || HeightOf(shape.Across) is not { } across)
            return Stop(CatchWords.NoError, gap.Line);
        var arms = new SideArms
        {
            LengthMm = length,
            AlongBendMm = along,
            AcrossBendMm = across,
            RootRadiusMm = LowHigh.Exact(shape.Radius),
            BumpMm = bump,
            SidePlayMm = play,
            PrintedCornersMm = PrintedCorners,
            StiffnessMPa = _matter.Stiffness!,
            SideContraction = _matter.SideContraction!,
            Friction = _reading.Friction,
        };
        return Info(Decide(shape, arms, WeightKg(), gap.Line), _unverified);
    }

    // The slope of the bump that a clip step draws, in degrees from the way of the lid.
    private const double ClipFace = 45;

    // Two equal clips on two opposite sides (ADR-0864). Its sizes come from the step that drew them.
    private CatchCheckInfo OfClip(LidClipReading clip)
    {
        if (clip.Fault is { } fault)
            return Stop(fault);
        if (_reading.IsFrictionFromLibrary)
            _unverified.Add(CatchWords.LibraryFriction);
        var gap = GapOf(clip.Gap, clip.OpeningLength, clip.OpeningLength - clip.Gap);
        if (gap.Play is not { High: not null } play)
            return Stop(CatchWords.NoError, gap.Line);
        if (LayersFault((clip.Side.X, clip.Side.Y, clip.Side.Z)) is { } layers)
            return Stop(layers, gap.Line);
        var (plate, thick, high, wide, bar, window, height) = clip.Sizes;

        // The law bends the arm alone. The bar below the window, with free ends, must bend at most 1 % of it, and its stretch must be the smaller one.
        if (window * window * window * wide > 0.01 * 16 * bar * high * high * high || window * wide > 4 * bar * high)
            return Stop(CatchWords.ArmShape, gap.Line);
        // From this angle a pull does not open the clip.
        if (!(Catch.LockDegrees(_reading.Friction).Low > ClipFace))
            return Stop(CatchWords.Friction, gap.Line);

        // The box makes the bump, and the lid makes the step between its rim and its arm.
        if (Around(height, _parts.BoxMade) is not { } bump || Around(thick / 2, _parts.LidMade) is not { } step || Around(high, _parts.LidMade) is not { } length
            || Around(thick, _parts.LidMade) is not { } along || HeightOf(wide / 2) is not { } leg || Around(plate, _parts.LidMade) is not { } body)
            return Stop(CatchWords.NoError, gap.Line);
        return Info(Decide(null, new Clip
        {
            LengthMm = length,
            AlongBendMm = along,
            AcrossBendMm = leg.Times(LowHigh.Exact(2)),
            RootRadiusMm = LowHigh.Exact(thick / 2),
            UndercutMm = bump.Plus(step).Minus(LowHigh.Exact(thick / 2)),
            // The two clips share the play, so one of them has at most half of it, wherever the lid is.
            PlayMm = play.DividedBy(LowHigh.Exact(2)),
            PrintedCornersMm = PrintedCorners,
            SlopeIsOnTheOtherPart = true,
            BodyMm = body,
            FaceDegrees = LowHigh.Exact(ClipFace),
            StiffnessMPa = _matter.Stiffness!,
            SideContraction = _matter.SideContraction!,
            Friction = _reading.Friction,
        }, WeightKg(), gap.Line), _unverified);
    }

    // The value of a clip that helps a word most when it goes to the middle of its two sides, as SideArms.Decides.
    private static string ClipReason(Clip clip, Func<Catch, double?> margin)
    {
        static LowHigh Middle(LowHigh number) => number is { Low: { } low, High: { } high } ? new((low + high) / 2, (low + high) / 2, (low + high) / 2, number.State) : number;
        return ((string Word, Clip Clip)[])
        [
            (CatchWords.Bump, clip with { UndercutMm = Middle(clip.UndercutMm) }),
            (CatchWords.SidePlay, clip with { PlayMm = LowHigh.Exact(0) }),
            (CatchWords.Stiffness, clip with { StiffnessMPa = Middle(clip.StiffnessMPa) }),
            (CatchWords.Friction, clip with { Friction = Middle(clip.Friction) }),
            (CatchWords.Corners, clip with { PrintedCornersMm = Middle(clip.PrintedCornersMm) }),
            (CatchWords.Length, clip with { LengthMm = Middle(clip.LengthMm) }),
            (CatchWords.Along, clip with { AlongBendMm = Middle(clip.AlongBendMm) }),
            (CatchWords.Across, clip with { AcrossBendMm = Middle(clip.AcrossBendMm) }),
        ] is var changed ? changed.MaxBy(item => margin(item.Clip) ?? double.NegativeInfinity).Word : "";
    }

    // No word comes from a part that the check cannot read. The line of the gap stays, because it is right without the catch.
    private CatchCheckInfo Stop(string reason, params CatchLine[] rest) => Info([NotKnown(reason), .. rest], _unverified);

    // Shape is null for a clip.
    private List<CatchLine> Decide(CatchShape? shape, Catch drawn, LowHigh mass, CatchLine gap)
    {
        // A slanted lip pushes each arm away from its bump: the ribs carry a part of the weight, and the things can lie on the ends of the arms.
        Catch Pushed(double? things) => shape is { PushPerLoad: > 0 } && drawn is SideArms free
            ? free with { BumpMm = new(free.BumpMm.Low - (Catch.WeightN(mass).High * shape.ShareOfWeight + things) * shape.PushPerLoad / free.ArmNPerMm.Low, null, free.BumpMm.High, free.BumpMm.State) }
            : drawn;
        var arms = Pushed(0);
        // The lid can lie against one side, so only one of the two clips is sure, and the two together are the most.
        LowHigh All(LowHigh number) => arms is Clip ? new(number.Low, null, number.High * 2, number.State) : number;
        var weight = Catch.WeightN(mass);
        // The weight of a lid that is put on does not rub.
        var presses = arms is Clip ? LowHigh.Exact(0) : weight;
        var hold = All(arms.HoldN);
        var gapWord = Verdicts.Of(gap.Verdict);
        var law = shape is null ? arms.LengthMm.Value < 3 * arms.AlongBendMm.Value ? CatchWords.TooShort : CatchWords.OutsideLaw
            : shape.Length < 6.25 * shape.Along && !SideArms.IsInRange(shape.Length, shape.Along) ? CatchWords.TooShort : CatchWords.OutsideLaw;

        // The value that decides, for a word that is not "good". Margin is larger for a better word.
        string Reason(Verdict word, Func<Catch, double?> margin) => word == Verdict.NotVerified ? law : arms is Clip clip ? ClipReason(clip, margin) : ((SideArms)arms).Decides(margin) switch
        {
            CatchInput.Stiffness => CatchWords.Stiffness,
            CatchInput.Friction => CatchWords.Friction,
            CatchInput.Bump => CatchWords.Bump,
            CatchInput.SidePlay => CatchWords.SidePlay,
            CatchInput.PrintedCorners => CatchWords.Corners,
            CatchInput.Length => CatchWords.Length,
            CatchInput.AlongBend => CatchWords.Along,
            _ => CatchWords.Across,
        };

        // A hold is never better than the play of the lid, and never "good" with a filling of the lid or of the box that nobody named.
        (Verdict, string?) Held(LowHigh pull, string? otherReason, double? things = 0)
        {
            var word = Catch.WordOfHold(pull, All(Pushed(things).HoldN));
            var reason = otherReason ?? Reason(word, changed => changed.HoldN.Low);
            if (word is Verdict.Good or Verdict.Depends && _matter is { Condition: "part", Filling: null })
                (word, reason) = (Verdict.Depends, CatchWords.Filling);
            else if (word == Verdict.Good && _reading.BoxFilling is { } filling)
                (word, reason) = (Verdict.Depends, filling);
            return Verdicts.Worst([word, gapWord]) == word ? (word, reason) : (gapWord, gapWord == Verdict.NotVerified ? gap.Reason : CatchWords.SidePlay);
        }

        // With no low side of the weight, only the safe side of these numbers is known: the heaviest lid gives it.
        LowHigh Safe(Func<LowHigh, LowHigh> of)
        {
            if (weight.Low > 0)
                return of(weight);
            var number = of(new(weight.High, null, weight.High, weight.State));
            return new(number.Low, null, null, number.State);
        }

        var (falls, why) = Held(weight, null);
        var work = shape is null ? null : ((SideArms)arms).WorkMJ(weight, LowHigh.Exact(shape.Hook), LowHigh.Exact(shape.Crest), LowHigh.Exact(shape.Way));
        var (opening, closing) = (All(arms.OpeningN(presses)), All(arms.ClosingN(presses)));
        var (opens, closes) = (Bar.Word(opening, Hand), Bar.Word(closing, Hand));
        var hand = Verdicts.Worst([opens, closes]);
        var stretch = arms.Stretch;
        // The law of a clip gives no speed.
        CatchNumber[] speeds = arms is not SideArms sides || work is null ? [] :
        [
            Number(CatchWords.Slow, Safe(heavy => sides.SureAcceleration(heavy, false)), "m/s2"), Number(CatchWords.AtOnce, Safe(heavy => sides.SureAcceleration(heavy, true)), "m/s2"),
            Number(CatchWords.FlatSpeed, Safe(heavy => sides.SpeedThatOpens(heavy, work, false)), "m/s"), Number(CatchWords.DownSpeed, Safe(heavy => sides.SpeedThatOpens(heavy, work, true)), "m/s"),
        ];
        var breaks = Bar.Word(stretch, _matter.StretchLimit!);
        return
        [
            Line(CatchWords.Falls, falls, why, [Number(CatchWords.Hold, hold, "N"), Number(CatchWords.Weight, weight, "N"), Number(CatchWords.Times, Safe(hold.DividedBy), "1"), .. speeds]),
            Line(CatchWords.Opens, hand, Reason(hand, changed => -(opens == hand ? changed.OpeningN(presses) : changed.ClosingN(presses)).High),
                Number(CatchWords.OpeningForce, opening, "N"), Number(CatchWords.ClosingForce, closing, "N"), Number(CatchWords.Hand, Hand, "N")),
            Line(CatchWords.Breaks, breaks, breaks == Verdict.Depends && stretch.High is null ? CatchWords.SlitEnd : Reason(breaks, changed => -changed.Stretch.High),
                Number(CatchWords.Stretch, stretch, "1"), Number(CatchWords.Limit, _matter.StretchLimit!, "1")),
            Contents(arms, mass, weight, shape?.PushPerLoad ?? 0, Held),
            gap,
        ];
    }

    // The things in the box lie on the lid of a box that is upside down (docs/design/objects.md, section 3.4).
    private CatchLine Contents(Catch arms, LowHigh lid, LowHigh weight, double pushPerLoad, Func<LowHigh, string?, double?, (Verdict, string?)> held)
    {
        // Under a slanted lip the things pull on the arms and also take hold away, so a smaller mass is sure. 1.2 is the margin of Catch.WordOfHold.
        var share = pushPerLoad == 0 ? 1 : arms.ArmForceN.Low > 0 ? 1 / (1 + arms.HoldN.Low / arms.ArmForceN.Low * pushPerLoad / 1.2) : 0;
        CatchNumber[] sure = arms is SideArms sides ? [Number(CatchWords.SureMass, sides.SureMassKg(weight).Times(LowHigh.Exact(share ?? 0)).Times(LowHigh.Exact(1000)), "g")] : [];
        if (_reading.Check.ContentsMass is not { } grams || DecimalText.Read(grams) is not { } typed)
            return Line(CatchWords.Contents, Verdict.Depends, CatchWords.Load, [.. sure]);
        var things = Units.Read(null, typed, null, ValueState.Typed, "g", "kg") is { Value: { } mass, State: var state } ? new LowHigh(mass, mass, mass, state) : throw new InvalidOperationException("A mass in grams has a value.");
        var (word, reason) = held(new(weight.Low, null, weight.Plus(Catch.WeightN(things)).High, weight.State), CatchWords.Load, Catch.WeightN(things).High);
        var numbers = new List<CatchNumber>(sure);
        if (Catch.WorstTiltDegrees(lid, things, ThingsFriction, _reading.Friction) is { } tilt)
        {
            numbers.Add(new(CatchWords.WorstTilt, tilt, tilt, "deg"));
            numbers.Add(Number(CatchWords.Pull, Catch.PullN(lid, things, ThingsFriction, _reading.Friction, LowHigh.Exact(tilt)), "N"));
        }
        return Line(CatchWords.Contents, word, reason, [.. numbers]);
    }

    // A filling that is not full takes away a part of the mass that nobody knows better than its percent: the walls are full. With no low side of the
    // density, the low side of the mass is 0, as in GetInertia. It only says that no smaller mass is known.
    private LowHigh WeightKg()
    {
        if (_matter.TypedGrams is { } typed)
            return (typed.Low ?? typed.Value) is { } low && (typed.High ?? typed.Value) is { } high && low >= 0 ? new(low / 1000, null, high / 1000, typed.State) : new(null, null, null, ValueState.Unknown);
        var density = _matter.Density!;
        var most = Catch.MassKg(Volume(), density.Low is null ? new(density.High, null, density.High, density.State) : density);
        var full = density.Low is null ? new(0, null, most.High, most.State) : most;
        if (_matter.Condition != "part")
            return full;
        var least = _matter.Filling is { } filling && Units.Read(null, DecimalText.Read(filling), null, ValueState.Typed, "%", "1").Value is { } part ? Math.Clamp(part, 0, 1) : 0;
        return full.Times(new(least, null, 1, ValueState.Standard));
    }

    // The arms bend in the plane of the layers. For another direction the sheet has no stretch that the layers stand.
    private string? LayersFault((double X, double Y, double Z) normal)
    {
        if (_matter.Condition is null && !_parts.LidMade.Layered)
            return null;
        if (_parts.LidMade.Down is not { } down)
        {
            _unverified.Add(CatchWords.Layers);
            return null;
        }
        var (x, y, z) = normal;
        if (Math.Abs(x * down.X + y * down.Y + z * down.Z) < 1 - 1e-6)
            return CatchWords.LayersAcross;

        // ADR-0816 item 6: the height of a printed lid is a whole number of layers.
        if (_parts.LidMade is { Bought: true } or { ProcessId: null })
            return null;
        if (_parts.LidMade is { Plate.Reason: null } lid && lid.Layers([]) is { State: > ValueState.Unconfirmed } layers)
            _layers = layers;
        else
            _unverified.Add(CatchWords.LayerHeight);
        return null;
    }

    private LowHigh? HeightOf(double drawn)
    {
        var around = Around(drawn, _parts.LidMade);
        if (_layers is not { } layers || around is not { Low: { } low, High: { } high })
            return around;
        var printed = layers.Height.Printed(drawn, drawn);
        return new((double)printed[0] + low - drawn, null, (double)printed[^1] + high - drawn, layers.State < around.State ? layers.State : around.State);
    }

    private LowHigh Volume()
    {
        if (_layers is not { } layers || _parts.LidMade.Down is not { } down)
            return LowHigh.Exact(_parts.Lid.Volume().ToDouble());
        var made = layers.Height.Volume(PlateFaces.PiecesOf(_parts.Lid), (down.X, down.Y, down.Z));
        return new(made.Low, null, made.High, layers.State);
    }

    // A drawn size with the largest errors of its process. With no process it is the grade that a home printer reaches.
    private LowHigh? Around(double size, MadePart part)
    {
        var band = Math.Max(size, 2);
        LowHigh? error;
        if (part.ProcessId is null)
        {
            _unverified.Add(CatchWords.Process);
            error = FitTable.Width(NoProcessGrade, band) is { } width ? new(-width / 2, 0, width / 2, ValueState.Chosen) : null;
        }
        else
            error = part.ErrorOf(MadePart.Outside, band, []).Error?.Worst;
        return error is { Low: { } low, High: { } high, State: > ValueState.Unconfirmed } ? new(size + Math.Min(0, low), size, size + Math.Max(0, high), error.State) : null;
    }

    // The play of the two sides, and its word. The check of the gaps gives the word when the project has a function for this gap. Play is null when
    // a process does not give its error.
    private (LowHigh? Play, CatchLine Line) GapOf(double play, double boxWidth, double lidWidth)
    {
        var drawn = LowHigh.Exact(play);
        var isMade = _parts.LidMade.ProcessId is not null && _parts.BoxMade.ProcessId is not null;
        var made = isMade && _parts.BoxMade.ErrorOf(MadePart.Inside, boxWidth, []).Error?.Worst is { } slot && _parts.LidMade.ErrorOf(MadePart.Outside, lidWidth, []).Error?.Worst is { } plate
            ? drawn.Plus(slot).Minus(plate) : null;

        var (word, limits) = _parts.Gaps(_ct).Result switch
        {
            FitsCheckInfo fits => FitWord([.. fits.Lines.Select(line => (line.FitId, line.BodyIdA, line.BodyIdB, line.TotalGap, line.Minimum, line.Maximum, line.Verdict))], play),
            MakingCheckInfo making => FitWord([.. making.Lines.Select(line => (line.FitId, line.BodyIdA, line.BodyIdB, line.TotalGap, line.Minimum, line.Maximum, line.Verdict))], play),
            _ => (Verdict.NotVerified, null),
        };

        // Nobody typed the function of this gap, so the range of a wide slide judges it, and a play that is too large only depends.
        var range = limits ?? FitTable.Range(FitTable.Wide, boxWidth);
        if (!isMade && range is not null)
        {
            _unverified.Add(CatchWords.Process);
            made = new(Math.Min(range.Minimum, play), null, Math.Max(range.Maximum, play), ValueState.Chosen);
        }
        word ??= (isMade ? made : drawn) is not { Low: { } low, High: { } high } between || range is null ? Verdict.NotVerified
            : range.VerdictOf(between) == Verdict.Good ? Verdict.Good
            : high < 0 ? Verdict.Refused : Verdict.Depends;
        return (made, Line(CatchWords.Gap, word.Value, word == Verdict.NotVerified ? CatchWords.NoError : CatchWords.SidePlay,
            Number(CatchWords.DrawnPlay, drawn, "mm"), Number(CatchWords.MadePlay, made ?? new(null, null, null, ValueState.Unknown), "mm")));
    }

    // The function that measured this play between the lid and the box. Its other lines, such as a surface in the air, count too.
    private (Verdict? Word, FitRange? Limits) FitWord(
        IReadOnlyList<(Guid? Fit, Guid? A, Guid? B, double? Gap, double? Minimum, double? Maximum, string Verdict)> lines, double play)
    {
        var (lid, box) = (_reading.Lid!.Id, _reading.Box!.Id);
        var pair = lines.Where(line => line.Fit is not null && (line.A == lid && line.B == box || line.A == box && line.B == lid)).ToList();
        if (pair.FirstOrDefault(line => line.Gap is { } gap && Math.Abs(gap - play) <= FitTable.OnLimit) is not { Fit: { } fit } found)
            return (null, null);
        return (Verdicts.Worst([.. pair.Where(line => line.Fit == fit).Select(line => Verdicts.Of(line.Verdict))]),
            found is { Minimum: { } low, Maximum: { } high } ? new(low, high) : null);
    }
}
