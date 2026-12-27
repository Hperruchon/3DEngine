using System.Globalization;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Kernel;
using Design.Making;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0613 (row B7.2, TASK-1221): the gap of each function when the parts are made, and the surfaces in the air at the gaps. PartChecks has the plate and
// the wall of each part (ADR-0615). The drawn gap comes from
// CheckFits, so the two queries never measure a gap in two ways. A word "good" needs a good drawn gap and each value of the two makings.
public sealed class CheckMakingQueryHandler : IQueryHandler, ISplitQueryHandler
{
    // Below this sine an angle is the rounding of a placement and no tilt. Over 1000 mm it moves a surface by 0.001 mm.
    internal const double NoTilt = 1e-6;

    public string QueryName => "CheckMaking";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema> { ["bodyIds"] = new("string", Required: false), ["processId"] = new("guid", Required: false) };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema> { ["verdict"] = new("string"), ["lines"] = new("array"), ["parts"] = new("array"), ["catches"] = new("array") };

    public Query Create(QueryInput input) => new CheckMakingQuery
    {
        QueryId = input.QueryId,
        BodyIds = input.Parameters.GetValueOrDefault("bodyIds") as string,
        ProcessId = input.Parameters.GetValueOrDefault("processId") as Guid?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => SplitQuery.Whole(this, query, document, backend, ct);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        var asked = (CheckMakingQuery)query;
        var (ids, fault) = CheckWallsAndGapsQueryHandler.BodyList(document, asked.BodyIds);
        if (fault is null && asked.ProcessId is { } process)
        {
            fault = DataSheetResults.Find(document, process) is not { } sheet ? new ErrorDetail(DiagnosticCodes.DataNotFound, $"The project has no data sheet with the id '{process}'.")
                : sheet.Family != DataSheetRecord.Process ? new ErrorDetail(DiagnosticCodes.DataSheetInvalid, $"The data sheet '{sheet.Name}' has the family '{sheet.Family}', and a body needs a sheet of the family 'process'.")
                : null;
        }

        if (fault is not null)
            return SplitQuery.Done(QueryHandlerResult.Failure(fault));

        var chosen = ids!.ToHashSet();
        var parts = document.Bodies.ToDictionary(body => body.Handle.Id, body => MadePart.Of(document, body, chosen.Contains(body.Handle.Id) ? asked.ProcessId : null));
        var plates = new PlateFaces(document, backend, parts.Values);
        var gaps = Gaps(asked.BodyIds is null ? null : chosen, parts, plates, document, backend, ct);
        var made = PartChecks.Begin(document, backend, ids!, parts, plates);
        var caught = MadeCatches.Begin(document, backend, asked.BodyIds is null ? null : chosen, parts, plates, ct);
        return token =>
        {
            var result = gaps(token);
            if (result.Result is not MakingCheckInfo { Lines: var lines })
                return result;
            var (checks, catches) = (made(token), caught(token));
            var worst = Verdicts.Worst([.. lines.Select(line => line.Verdict).Concat(checks.SelectMany(part => new[] { part.Plate.Verdict, part.Wall.Verdict }))
                .Concat(catches.Select(line => line.Verdict)).Select(Verdicts.Of)]);
            return QueryHandlerResult.Success(new MakingCheckInfo(Verdicts.Token(worst), lines, checks) { Catches = catches });
        };
    }

    // The lines of the gaps only, for CheckCatch too. Bodies is null for each body.
    internal static Func<CancellationToken, QueryHandlerResult> Gaps(
        HashSet<Guid>? bodies, Dictionary<Guid, MadePart> parts, PlateFaces plates, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var drawn = new CheckFitsQueryHandler().Begin(new CheckFitsQuery(), document, backend, ct);
        return token =>
        {
            var result = drawn(token);
            if (result.Result is not FitsCheckInfo fits)
                return result;
            var lines = fits.Lines.Where(line => bodies is null || IsOf(line, bodies)).SelectMany(line => LinesOf(line, id => plates.On(parts[id]))).ToList();
            return QueryHandlerResult.Success(new MakingCheckInfo(Verdicts.Token(Verdicts.Worst([.. lines.Select(line => Verdicts.Of(line.Verdict))])), lines, []));
        };
    }

    // A line that does not say its bodies can be of each body, so it stays.
    private static bool IsOf(FitLine line, HashSet<Guid> bodies)
        => line.Contacts is { } contacts ? contacts.Any(contact => bodies.Contains(contact.BodyIdA) || bodies.Contains(contact.BodyIdB))
            : line.BodyIdA is not { } a || line.BodyIdB is not { } b || a == default || bodies.Contains(a) || bodies.Contains(b);

    private static IEnumerable<MakingLine> LinesOf(FitLine drawn, Func<Guid, MadePart> partOf)
    {
        var line = new MakingLine(Verdicts.Token(Verdict.NotVerified), MakingReason.Drawing)
        {
            FitId = drawn.FitId, Function = drawn.Function, BodyIdA = drawn.BodyIdA, BodyIdB = drawn.BodyIdB, Size = drawn.Size, Minimum = drawn.Minimum,
            Maximum = drawn.Maximum, TotalGap = drawn.TotalGap, DrawnVerdict = drawn.Verdict, DrawnReason = drawn.Reason, NotCounted = drawn.NotCounted,
        };
        // ADR-0311 item 4: each pair of sides has its own size, so its own error. The worst one gives the line, and the worst one of each surface in the air too.
        if (drawn.Pairs is { } pairs)
        {
            var lines = pairs.SelectMany(pair => LinesOf(pair.Line with
            {
                BodyIdA = drawn.BodyIdA, BodyIdB = drawn.BodyIdB, Verdict = drawn.Verdict, Reason = drawn.Reason, NotCounted = drawn.NotCounted, OverlapPlace = drawn.OverlapPlace,
            }, partOf)).ToList();
            var held = Holds(drawn, lines, partOf);
            return lines.GroupBy(one => one.SurfaceBodyId).Select(group => group.First(one => one.Verdict == Verdicts.Token(Verdicts.Worst([.. group.Select(two => Verdicts.Of(two.Verdict))]))))
                .Select(one => held || one.SurfaceBodyId is not null || one.Verdict != Verdicts.Token(Verdict.Good) ? one
                    : one with { Verdict = Verdicts.Token(Verdict.NotVerified), Reason = FitReason.TurnNotCalculated });
        }

        if (drawn.Function is FitRecord.Rest or FitRecord.NeverTouch)
            return [line with { Reason = MakingReason.NoRule }];

        // Another fault of the drawing, such as an overlap in another place, has no gap that the making can change.
        var measured = drawn.OverlapPlace is null && drawn.Reason is null or FitReason.TooTight or FitReason.TooWide or FitReason.Overlap or FitReason.HoldNotCalculated;
        if (!measured || drawn is not { FitId: not null, Gap: { SlotIsA: { } slotIsA } gap, TotalGap: { } total, Size: { } size, Minimum: { } low, Maximum: { } high })
            return [line];
        var (partA, partB) = (partOf(drawn.BodyIdA!.Value), partOf(drawn.BodyIdB!.Value));
        var (made, state) = Made(line, gap, slotIsA, (total, size, low, high), partA, partB);
        return [made, .. InAir(line, made, state, gap, partA, partB)];
    }

    // ADR-0311 item 2 for the made parts: the smallest shaft does not turn in the largest pocket. A size that comes from the height of the layers has no limit here.
    private static bool Holds(FitLine drawn, List<MakingLine> made, Func<Guid, MadePart> partOf)
    {
        var (smaller, widest) = (0.0, new List<double>());
        foreach (var (_, pair) in drawn.Pairs!)
        {
            if (drawn.Sides is null || pair is not { Gap: { SlotIsA: { } slotIsA } gap, Size: { } size }
                || TiltOf(gap, partOf(drawn.BodyIdA!.Value)) == Tilt.Height || TiltOf(gap, partOf(drawn.BodyIdB!.Value)) == Tilt.Height
                || made.Find(line => line.SurfaceBodyId is null && line.Size == size) is not { Sizes: [var a, var b] }
                || (slotIsA ? (a.Worst, b.Worst) : (b.Worst, a.Worst)) is not ({ } pocket, { } shaft))
                return false;
            smaller = Math.Max(smaller, -shaft.Low);
            widest.Add(size + pocket.High);
        }

        return drawn.Sides!.Locks(widest, smaller);
    }

    // One line, and the weakest state of the values that made its gap.
    private static (MakingLine Line, ValueState State) Made(MakingLine line, MeasuredGap gap, bool slotIsA, (double Total, double Size, double Low, double High) drawn, MadePart partA, MadePart partB)
    {
        var missing = new List<MissingValue>();
        var (inside, outside) = slotIsA ? (partA, partB) : (partB, partA);
        var slot = gap.Round ? MadePart.Hole : MadePart.Inside;
        var (own, other) = (ErrorOf(inside, slot, drawn.Size, missing), ErrorOf(outside, MadePart.Outside, drawn.Size, missing));

        // A bought part comes as it is. For each other one the material is a part of how it is made.
        foreach (var part in new[] { partA, partB })
        {
            if (!part.HasMaterial && !part.Bought)
                missing.Add(new MissingValue(part.BodyId, "material"));
            if (part is { Layered: true, Down: null })
                missing.Add(new MissingValue(part.BodyId, "down"));
        }

        if (gap.Slopes is { } slopes)
            return Sloped(line, gap, slopes, drawn, (inside, own), (outside, other), slotIsA, missing);

        var made = own.Error is { } a && other.Error is { } b ? new MadeGap(drawn.Total, new FitRange(drawn.Low, drawn.High), a, b) : null;
        var press = line.Function == FitRecord.Press;
        var tilted = new[] { partA, partB }.Any(part => TiltOf(gap, part) == Tilt.Tilted);
        var heights = !tilted && new[] { partA, partB }.Any(part => TiltOf(gap, part) == Tilt.Height)
            ? new PrintedHeights(drawn.Total, new FitRange(drawn.Low, drawn.High), (own.Error, other.Error), SideOf(inside, slotIsA), SideOf(outside, !slotIsA), missing) : null;
        PrintedHeights.Side SideOf(MadePart part, bool isA) => new(part, isA ? gap.A : gap.B, (isA ? gap.SolidA : gap.SolidB)!, TiltOf(gap, part) == Tilt.Height);
        var (word, reason) = missing.Count > 0 || made is null ? (Verdict.NotVerified, missing.Any(item => item.Key == "process") ? MakingReason.NoProcess : MakingReason.ValueMissing)
            : press ? (Verdict.NotVerified, FitReason.HoldNotCalculated)
            : tilted ? (Verdict.NotVerified, MakingReason.Tilted)
            : heights is not null ? heights.Word(line.DrawnVerdict!, made.Word())
            : Word(made.Word(), IsGuessed(made), line.DrawnVerdict!);

        // ADR-0827 items 4 and 5.
        PartError?[] errors = [own.Error, other.Error];
        if (word == Verdict.Depends && errors.Any(error => error is { Kind: ErrorKind.Joined, Worst.State: ValueState.Supposed }))
            reason = MakingReason.LongSize;
        else if (reason == MakingReason.PartsDecide && heights is null && errors.Any(error => error!.Kind is ErrorKind.Measured or ErrorKind.Joined)
            && errors.All(error => error is not { Kind: ErrorKind.Joined, Worst.State: not ValueState.Measured }) && made!.PermittedDrawn() is null)
            reason = MakingReason.MeasuredErrors;

        var decides = made is not null && word is Verdict.Depends or Verdict.Refused ? Math.Max(Spread(own.Error!), Spread(other.Error!)) : double.PositiveInfinity;
        MadeSize SizeOf(MadePart part, bool isInside)
        {
            var (error, best, worst) = isInside ? own : other;
            return new MadeSize(part.BodyId, part.ProcessId, isInside ? slot : MadePart.Outside, best, worst, RangeOf(error?.Best), RangeOf(error?.Worst),
                press || heights is not null ? null : made?.PermittedError(isInside), error is not null && Spread(error) >= decides - FitTable.OnLimit);
        }

        line = line with
        {
            Verdict = Verdicts.Token(word),
            Reason = reason,
            Best = RangeOf(heights is null ? made?.Best : heights.Gap?.Best),
            Worst = RangeOf(heights is null ? made?.Worst : heights.Gap?.Worst),
            PermittedGap = !press && heights is null && made?.PermittedDrawn() is { } permitted ? new MadeRange(permitted.Low, permitted.High) : null,
            Sizes = [SizeOf(partA, slotIsA), SizeOf(partB, !slotIsA)],
            Missing = missing,
        };
        var state = made is null ? ValueState.Unknown : made.Worst.State < made.Best.State ? made.Worst.State : made.Best.State;
        if (heights is null)
            return (line, state);
        line = line with
        {
            PrintedGaps = heights.Gap?.Gaps ?? [],
            Supposes = MakingReason.FixedLayers,
            Layers = press || word == Verdict.Good || missing.Exists(value => value.Key is not ("layer" or "firstLayer")) ? [] : heights.Choices(line.DrawnVerdict!, made?.Word() ?? Verdict.NotVerified),
            NoHeightWorks = !press && word == Verdict.Refused && heights.Gap!.NoHeightWorks(),
            PlateFaces = heights.Plates,
        };
        return (line, heights.State < state ? heights.State : state);
    }

    // ADR-0869 (row B8.4): the same line for a part under two mirrored slopes.
    private static (MakingLine Line, ValueState State) Sloped(
        MakingLine line, MeasuredGap gap, Slopes slopes, (double Total, double Size, double Low, double High) drawn, (MadePart Part, (PartError? Error, string? Best, string? Worst) Width) slot,
        (MadePart Part, (PartError? Error, string? Best, string? Worst) Width) part, bool slotIsA, List<MissingValue> missing)
    {
        List<MissingValue> heights = [];
        var (slotHeight, partHeight) = (ErrorOf(slot.Part, MadePart.Inside, slopes.SlotHeight, heights).Error, ErrorOf(part.Part, MadePart.Outside, slopes.PartHeight, heights).Error);
        missing.AddRange(heights.Where(value => !missing.Contains(value)));
        var tilts = new[] { slot.Part, part.Part }.ToDictionary(one => one, one => TiltOf(gap, one));
        List<MissingValue> layers = [];
        var layered = tilts.Where(one => one.Value == Tilt.Height).ToList();
        layered.ForEach(one => one.Key.Layers(layers));
        missing.AddRange(layers.Where(value => !missing.Contains(value)));
        var tilted = tilts.Any(one => one.Key.Layered && one.Value != Tilt.Height);
        PrintedHeights.Side SideOf(MadePart one, bool isA) => new(one, isA ? gap.A : gap.B, (isA ? gap.SolidA : gap.SolidB)!, tilts[one] == Tilt.Height)
        {
            IsUpright = one.Down is { } down && gap.Direction.Dot(down) < 0,
        };
        PrintedSlopes Printed(PartError slotWidth, PartError slotUp, PartError partWidth, PartError partUp)
            => new(drawn.Total, new FitRange(drawn.Low, drawn.High), slopes, (slotWidth, slotUp), (partWidth, partUp), SideOf(slot.Part, slotIsA), SideOf(part.Part, !slotIsA));
        var printed = slot.Width.Error is { } a && part.Width.Error is { } b && slotHeight is { } c && partHeight is { } d
            ? Printed(a, c, b, d) : null;
        var (word, reason) = printed is null || missing.Count > 0
            ? (Verdict.NotVerified, missing.Any(item => item.Key == "process") ? MakingReason.NoProcess : tilted ? MakingReason.Tilted : MakingReason.ValueMissing)
            : tilted ? (Verdict.NotVerified, MakingReason.Tilted) : printed.Word(line.DrawnVerdict!);
        var known = printed is not null && !tilted && layers.Count == 0;
        var sizes = new[] { (slot.Part, slot.Width, MadePart.Inside), (part.Part, part.Width, MadePart.Outside) }
            .Select(one => new MadeSize(one.Part.BodyId, one.Part.ProcessId, one.Item3, one.Width.Best, one.Width.Worst, RangeOf(one.Width.Error?.Best), RangeOf(one.Width.Error?.Worst), null, false));
        IReadOnlyList<LayerChoice> choices = printed is null || tilted || word == Verdict.Good || missing.Exists(value => value.Key is not ("layer" or "firstLayer")) ? [] : printed.Choices(line.DrawnVerdict!);
        return (line with
        {
            Verdict = Verdicts.Token(word),
            Reason = reason,
            Best = known ? RangeOf(printed!.Best) : null,
            Worst = known ? RangeOf(printed!.Worst) : null,
            Sizes = [.. slotIsA ? sizes : sizes.Reverse()],
            Missing = missing,
            Supposes = layered.Count > 0 ? MakingReason.FixedLayers : null,
            Layers = choices,
            Better = choices.Count == 0 || GoodLayer(choices) is not null ? null : BetterClass(),
            PlateFaces = printed?.Plates ?? [],
        }, known ? printed!.Worst.State : ValueState.Unknown);

        static double? GoodLayer(IReadOnlyList<LayerChoice> choices) => choices.FirstOrDefault(choice => choice.Verdict == Verdicts.Token(Verdict.Good))?.Layer;

        // The classes from the worst one of the two sheets to the best one that the two printers can reach.
        ClassChoice? BetterClass()
        {
            if (slot.Width is not { Best: { } slotBest, Worst: { } slotWorst } || part.Width is not { Best: { } partBest, Worst: { } partWorst })
                return null;
            static int Grade(string name) => int.Parse(name.AsSpan(2), CultureInfo.InvariantCulture);
            for (var grade = Math.Max(Grade(slotWorst), Grade(partWorst)); grade >= Math.Max(Grade(slotBest), Grade(partBest)); grade--)
            {
                PartError? Of(double band) => FitTable.Width(grade, band) is { } width ? PartError.OfClass(width / 2, width / 2, printed!.ErrorState) : null;
                if (Of(drawn.Size) is { } width && Of(slopes.SlotHeight) is { } up && Of(slopes.PartHeight) is { } partUp
                    && GoodLayer(Printed(width, up, width, partUp).Choices(line.DrawnVerdict!)) is { } layer)
                    return new($"IT{grade}", layer);
            }

            return null;
        }
    }

    private static (PartError? Error, string? Best, string? Worst) ErrorOf(MadePart part, string feature, double band, List<MissingValue> missing)
    {
        if (part.ProcessId is not null)
            return part.ErrorOf(feature, band, missing);
        missing.Add(new MissingValue(part.BodyId, "process"));
        return default;
    }

    private static bool IsGuessed(MadeGap made) => made.Worst.State == ValueState.Supposed || made.Best.State == ValueState.Supposed;

    internal static (Verdict Word, string? Reason) Word(Verdict made, bool guessed, string drawnVerdict)
        => made switch
        {
            // The tests of the drawing that come after its range did not run for a drawn gap that is not good.
            Verdict.Good when drawnVerdict != Verdicts.Token(Verdict.Good) => (Verdict.NotVerified, MakingReason.Drawing),
            Verdict.Good => (Verdict.Good, null),
            Verdict.Refused => (Verdict.Refused, MakingReason.OutOfRange),
            Verdict.Depends => (Verdict.Depends, guessed ? MakingReason.Guessed : MakingReason.PartsDecide),
            _ => (Verdict.NotVerified, MakingReason.NotConfirmed),
        };

    private enum Tilt
    {
        InPlane,
        Height,
        Tilted,
    }

    // The errors of a process with layers are for the sizes in the plane of a layer. A height has a whole number of layers too (PrintedHeights). A tilted size
    // has both, and no rule gives it.
    private static Tilt TiltOf(MeasuredGap gap, MadePart part)
    {
        if (part is not { Layered: true, Down: { } down })
            return Tilt.InPlane;
        var (along, cross) = (Math.Abs(gap.Direction.Dot(down)), gap.Direction.Cross(down));
        var across = Math.Sqrt(cross.Dot(cross));
        return (gap.Round ? across : along) <= NoTilt ? Tilt.InPlane : !gap.Round && across <= NoTilt ? Tilt.Height : Tilt.Tilted;
    }

    // ADR-0816 item 5: a flat face of the gap that hangs when its part is made in layers. Its first layer goes down into the gap, and no table says how much. So the
    // line has no word before a person typed the drop.
    private static IEnumerable<MakingLine> InAir(MakingLine line, MakingLine made, ValueState state, MeasuredGap gap, MadePart partA, MadePart partB)
    {
        foreach (var (part, faces, solid) in new[] { (partA, gap.A, gap.SolidA), (partB, gap.B, gap.SolidB) })
        {
            if (part is { Layered: true, Down: { } down } && faces.Any(face => Hangs(face, down, solid!)))
                yield return Lip(line with { SurfaceBodyId = part.BodyId }, made, state, part);
        }
    }

    // The drop goes off the two sides of the gap. A drop that is less than the low side lets the lid slide without a touch.
    private static MakingLine Lip(MakingLine line, MakingLine made, ValueState state, MadePart part)
    {
        var word = Verdicts.Of(made.Verdict);
        line = line with { Reason = MakingReason.SurfaceInAir, PermittedDrop = word == Verdict.NotVerified ? null : Math.Max(0, made.Worst!.Low) };
        var missing = new List<MissingValue>();
        if (part.Length(MadePart.DropKey, missing) is not { Low: { } least, High: { } most } drop || least < 0)
            return line with { Missing = [new MissingValue(part.BodyId, MadePart.DropKey)] };
        if (word == Verdict.NotVerified)
            return line with { Reason = made.Reason, Missing = made.Missing };

        // The widest gap is below the minimum for each part and each drop, so this is a proof.
        var own = most <= 0 ? Verdict.Good : made.Worst!.High - least < line.Minimum - FitTable.OnLimit ? Verdict.Refused : Verdict.Depends;
        var worst = Verdicts.Worst([word, own]);
        var (trusted, reason) = PartChecks.Trusted(worst, worst == Verdict.Good ? null : own == worst ? MakingReason.SurfaceInAir : made.Reason, drop.State < state ? drop.State : state);
        return line with
        {
            Verdict = Verdicts.Token(trusted), Reason = reason, Worst = new MadeRange(made.Worst!.Low - most, made.Worst.High - least),
            CanRub = most > line.PermittedDrop + FitTable.OnLimit,
        };
    }

    private static bool Hangs(FlatGap.Face face, FlatGap.Point down, KernelSolid solid)
    {
        if (!SurfaceInAir.Hangs((face.Normal.X, face.Normal.Y, face.Normal.Z), (down.X, down.Y, down.Z)))
            return false;
        var plate = solid.Polygons.Max(polygon => polygon.Vertices.Max(point => FlatGap.Point.Of(point).Dot(down)));
        return face.Pieces.Any(piece => piece.Any(point => point.Dot(down) < plate - FitTable.OnLimit));
    }

    private static double Spread(PartError error) => error.Worst.High!.Value - error.Worst.Low!.Value;

    private static MadeRange? RangeOf(LowHigh? range) => range is { Low: { } low, High: { } high } ? new MadeRange(low, high) : null;
}
