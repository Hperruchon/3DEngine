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
        new Dictionary<string, FieldSchema> { ["verdict"] = new("string"), ["lines"] = new("array"), ["parts"] = new("array") };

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
        var drawn = new CheckFitsQueryHandler().Begin(new CheckFitsQuery { QueryId = query.QueryId }, document, backend, ct);
        var made = PartChecks.Begin(document, backend, ids!, parts);
        return token =>
        {
            var result = drawn(token);
            if (result.Result is not FitsCheckInfo fits)
                return result;
            var lines = fits.Lines.Where(line => asked.BodyIds is null || IsOf(line, chosen)).SelectMany(line => LinesOf(line, parts)).ToList();
            var checks = made(token);
            var worst = Verdicts.Worst([.. lines.Select(line => line.Verdict).Concat(checks.SelectMany(part => new[] { part.Plate.Verdict, part.Wall.Verdict })).Select(Verdicts.Of)]);
            return QueryHandlerResult.Success(new MakingCheckInfo(Verdicts.Token(worst), lines, checks));
        };
    }

    // A line that does not say its bodies can be of each body, so it stays.
    private static bool IsOf(FitLine line, HashSet<Guid> bodies)
        => line.Contacts is { } contacts ? contacts.Any(contact => bodies.Contains(contact.BodyIdA) || bodies.Contains(contact.BodyIdB))
            : line.BodyIdA is not { } a || line.BodyIdB is not { } b || a == default || bodies.Contains(a) || bodies.Contains(b);

    private static IEnumerable<MakingLine> LinesOf(FitLine drawn, Dictionary<Guid, MadePart> parts)
    {
        var line = new MakingLine(Verdicts.Token(Verdict.NotVerified), MakingReason.Drawing)
        {
            FitId = drawn.FitId, Function = drawn.Function, BodyIdA = drawn.BodyIdA, BodyIdB = drawn.BodyIdB, Size = drawn.Size, Minimum = drawn.Minimum,
            Maximum = drawn.Maximum, TotalGap = drawn.TotalGap, DrawnVerdict = drawn.Verdict, DrawnReason = drawn.Reason, NotCounted = drawn.NotCounted,
        };
        if (drawn.Function is FitRecord.Rest or FitRecord.NeverTouch or FitRecord.LockTurn)
            return [line with { Reason = MakingReason.NoRule }];

        // Another fault of the drawing, such as an overlap in another place, has no gap that the making can change.
        var measured = drawn.OverlapPlace is null && drawn.Reason is null or FitReason.TooTight or FitReason.TooWide or FitReason.Overlap or FitReason.HoldNotCalculated;
        return measured && drawn is { FitId: not null, Gap: { SlotIsA: { } slotIsA } gap, TotalGap: { } total, Size: { } size, Minimum: { } low, Maximum: { } high }
            ? [Made(line, gap, slotIsA, (total, size, low, high), parts[drawn.BodyIdA!.Value], parts[drawn.BodyIdB!.Value]), .. InAir(line, gap, parts)]
            : [line];
    }

    private static MakingLine Made(MakingLine line, MeasuredGap gap, bool slotIsA, (double Total, double Size, double Low, double High) drawn, MadePart partA, MadePart partB)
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

        var made = own.Error is { } a && other.Error is { } b ? new MadeGap(drawn.Total, new FitRange(drawn.Low, drawn.High), a, b) : null;
        var press = line.Function == FitRecord.Press;
        var (word, reason) = missing.Count > 0 || made is null ? (Verdict.NotVerified, missing.Any(item => item.Key == "process") ? MakingReason.NoProcess : MakingReason.ValueMissing)
            : press ? (Verdict.NotVerified, FitReason.HoldNotCalculated)
            : new[] { partA, partB }.Select(part => Tilt(gap, part)).FirstOrDefault(tilt => tilt is not null) is { } tilt ? (Verdict.NotVerified, tilt)
            : Word(made, line.DrawnVerdict!);

        var decides = made is not null && word is Verdict.Depends or Verdict.Refused ? Math.Max(Spread(own.Error!), Spread(other.Error!)) : double.PositiveInfinity;
        MadeSize SizeOf(MadePart part, bool isInside)
        {
            var (error, best, worst) = isInside ? own : other;
            return new MadeSize(part.BodyId, part.ProcessId, isInside ? slot : MadePart.Outside, best, worst, RangeOf(error?.Best), RangeOf(error?.Worst),
                press ? null : made?.PermittedError(isInside), error is not null && Spread(error) >= decides - FitTable.OnLimit);
        }

        return line with
        {
            Verdict = Verdicts.Token(word),
            Reason = reason,
            Best = RangeOf(made?.Best),
            Worst = RangeOf(made?.Worst),
            PermittedGap = !press && made?.PermittedDrawn() is { } permitted ? new MadeRange(permitted.Low, permitted.High) : null,
            Sizes = [SizeOf(partA, slotIsA), SizeOf(partB, !slotIsA)],
            Missing = missing,
        };
    }

    private static (PartError? Error, string? Best, string? Worst) ErrorOf(MadePart part, string feature, double band, List<MissingValue> missing)
    {
        if (part.ProcessId is not null)
            return part.ErrorOf(feature, band, missing);
        missing.Add(new MissingValue(part.BodyId, "process"));
        return default;
    }

    private static (Verdict Word, string? Reason) Word(MadeGap made, string drawnVerdict)
    {
        var guessed = made.Worst.State == ValueState.Supposed || made.Best.State == ValueState.Supposed;
        return made.Word() switch
        {
            // The tests of the drawing that come after its range did not run for a drawn gap that is not good.
            Verdict.Good when drawnVerdict != Verdicts.Token(Verdict.Good) => (Verdict.NotVerified, MakingReason.Drawing),
            Verdict.Good => (Verdict.Good, null),
            Verdict.Refused => (Verdict.Refused, MakingReason.OutOfRange),
            Verdict.Depends => (Verdict.Depends, guessed ? MakingReason.Guessed : MakingReason.PartsDecide),
            _ => (Verdict.NotVerified, MakingReason.NotConfirmed),
        };
    }

    // The errors of a process with layers are for the sizes in the plane of a layer. A height has a whole number of layers (row B7.3), and a tilted size
    // has both. Null when the errors are correct for this gap.
    private static string? Tilt(MeasuredGap gap, MadePart part)
    {
        if (part is not { Layered: true, Down: { } down })
            return null;
        var (along, cross) = (Math.Abs(gap.Direction.Dot(down)), gap.Direction.Cross(down));
        var across = Math.Sqrt(cross.Dot(cross));
        return (gap.Round ? across : along) <= NoTilt ? null : !gap.Round && across <= NoTilt ? MakingReason.Layers : MakingReason.Tilted;
    }

    // Item 6: a flat face of the gap that hangs when its part is made in layers. The layer that hangs goes down by a drop that no table gives, so the line has
    // no word before the drop is known, and row B7.3 counts it.
    private static IEnumerable<MakingLine> InAir(MakingLine line, MeasuredGap gap, Dictionary<Guid, MadePart> parts)
    {
        foreach (var (part, faces, solid) in new[] { (parts[line.BodyIdA!.Value], gap.A, gap.SolidA), (parts[line.BodyIdB!.Value], gap.B, gap.SolidB) })
        {
            if (part is { Layered: true, Down: { } down } && faces.Any(face => Hangs(face, down, solid!)))
                yield return line with { Reason = MakingReason.SurfaceInAir, SurfaceBodyId = part.BodyId, Missing = part.Has(MadePart.DropKey) ? [] : [new MissingValue(part.BodyId, MadePart.DropKey)] };
        }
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
