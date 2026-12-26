using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Exact;
using Design.Core.Features;
using Design.Core.Wiring;
using Design.Electric;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0828 items 6 to 8 (row S5.12, TASK-1661).
public sealed class CheckBoxHeatQueryHandler : IQueryHandler, ISplitQueryHandler
{
    // The bodies of one box are screwed or put on each other. A body farther than this, in mm, is not at its place.
    private const double Together = 1;

    // The union of the bodies has no count of its own work, so its size limits it.
    private const int PieceLimit = 5_000;

    public string QueryName => "CheckBoxHeat";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["bodyIds"] = new("string", Required: true), ["watts"] = new("number", Unit: UnitKinds.Power) };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["verdict"] = new("string"), ["reason"] = new("string"), ["roomCelsius"] = new("number", Unit: UnitKinds.Temperature), ["roomIsDefault"] = new("boolean"), ["airLow"] = new("number", Unit: UnitKinds.Temperature), ["airHigh"] = new("number", Unit: UnitKinds.Temperature),
        ["goodWatts"] = new("number", Unit: UnitKinds.Power), ["refusedWatts"] = new("number", Unit: UnitKinds.Power), ["thinnestWall"] = new("number", Unit: UnitKinds.Length), ["thickestWall"] = new("number", Unit: UnitKinds.Length),
        ["areas"] = new("object"),
    };

    public Query Create(QueryInput input) => new CheckBoxHeatQuery
    {
        QueryId = input.QueryId, BodyIds = (string)input.Parameters["bodyIds"]!, Watts = input.Parameters.GetValueOrDefault("watts") as double?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct) => SplitQuery.Whole(this, query, document, backend, ct);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var asked = (CheckBoxHeatQuery)query;
        if (asked.Watts is { } heat && !(double.IsFinite(heat) && heat > 0))
            return SplitQuery.Done(QueryHandlerResult.Failure(ComponentResults.Invalid("The heat must be above 0 W.").Error!));
        var (bodies, error) = Bodies(document, asked.BodyIds);
        if (error is null && bodies.Count == 0)
            error = ComponentResults.Invalid("'bodyIds' names no body.").Error;
        List<KernelSolid> solids = [];
        HashSet<FaceTag> round = [];
        foreach (var body in bodies.TakeWhile(_ => error is null))
        {
            (var solid, error) = MeasureTarget.SolidOf(document, body);
            if (solid is not null)
                solids.Add(solid);
            round.UnionWith(KernelProjection.Curves(document, body.Handle.Id).Keys);
        }

        if (error is not null)
            return SplitQuery.Done(QueryHandlerResult.Failure(error));
        var given = WiringResults.Conditions(document)?.AmbientCelsius;
        var room = ElectricSheet.Real(given ?? ElectricNets.UsualAir)!.Value;
        return token => QueryHandlerResult.Success(Rest(solids, round, room, given is null, asked.Watts, token));
    }

    // The live bodies of a list of ids with commas, each one time.
    internal static (IReadOnlyList<BodyRecord> Bodies, ErrorDetail? Error) Bodies(Document document, string text)
    {
        List<BodyRecord> bodies = [];
        foreach (var item in text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (!Guid.TryParse(item, out var id) || MotionResults.BodyOf(document, id) is not { } body)
                return ([], new ErrorDetail(DiagnosticCodes.GeomBodyNotFound, $"No live body with id '{item}' exists in the Document."));
            if (!bodies.Contains(body))
                bodies.Add(body);
        }

        return (bodies, null);
    }

    private static BoxHeatInfo Rest(List<KernelSolid> solids, HashSet<FaceTag> round, double room, bool isDefault, double? watts, CancellationToken ct)
    {
        BoxHeatInfo Unknown(string reason) => new(Verdicts.Token(Verdict.NotVerified), reason, room, isDefault);

        if (solids.Sum(solid => solid.Polygons.Count) > PieceLimit)
            return Unknown("too-much-work");
        if (IsTogether(solids, ct) is not { } together)
            return Unknown("too-much-work");
        if (!together)
            return Unknown("bodies-apart");
        var whole = solids[0];
        foreach (var solid in solids.Skip(1))
        {
            ct.ThrowIfCancellationRequested();
            if (PlanarBoolean.Union(whole, solid) is not { } joined)
                return Unknown("walls-unknown");
            whole = joined;
        }

        // The sides give the wall behind the most of each side. The other search finds a place that is thinner or thicker.
        if (BoxWalls.Of(whole, ct) is not { } walls)
            return Unknown("walls-unknown");
        var range = FlatWalls.Range(Guid.Empty, whole, round, FlatWalls.WorkLimit, ct);
        if (!range.Complete)
            return Unknown("too-much-work");
        var (thin, thick) = (Math.Min(walls.Thinnest, range.Thinnest?.Thickness ?? walls.Thinnest), Math.Max(walls.Thickest, range.Thickest?.Thickness ?? walls.Thickest));
        const double SquareMetre = 1e6;
        var (small, large) = (walls.SmallArea / SquareMetre, walls.LargeArea / SquareMetre);
        var cooling = ClosedBoxHeat.Cooling(thick, small, thin, large);
        var limits = ClosedBoxHeat.Watts(room, cooling);
        var info = Unknown("no-watts") with { GoodWatts = limits.Good, RefusedWatts = walls.IsClosed ? limits.Refused : null, ThinnestWall = thin, ThickestWall = thick, Areas = new(small, large) };
        if (watts is not { } heat)
            return info;
        var air = ClosedBoxHeat.Air(heat, room, cooling);
        return info with { Verdict = Verdicts.Token(ClosedBoxHeat.Word(air, walls.IsClosed)), Reason = walls.IsClosed ? "calculated" : "not-closed", AirLow = air.Low, AirHigh = air.High };
    }

    // True when a chain of near bodies goes to each one. Null: the search passes its limit.
    private static bool? IsTogether(List<KernelSolid> solids, CancellationToken ct)
    {
        List<NearestPoints.Tree> apart = [.. solids.Select(solid => new NearestPoints.Tree([.. solid.Polygons.Select(polygon => new NearestPoints.Piece(polygon.Vertices))]))];
        List<NearestPoints.Tree> reached = [apart[0]];
        apart.RemoveAt(0);
        NearestPoints.WorkCount work = new(CheckInterferenceQueryHandler.WorkLimit * solids.Count);
        for (var i = 0; i < reached.Count; i++)
        {
            foreach (var other in apart.ToList())
            {
                var pair = NearestPoints.Nearest(reached[i], other, work, ct);
                if (work.Over)
                    return null;
                if (pair is not { } near || near.Squared.ToDouble() > Together * Together)
                    continue;
                reached.Add(other);
                apart.Remove(other);
            }
        }

        return apart.Count == 0;
    }
}
