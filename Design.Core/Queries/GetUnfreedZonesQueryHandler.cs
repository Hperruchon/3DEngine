using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.FreeForm;
using Design.Core.ShapeSteps;
using Design.Values;

namespace Design.Core.Queries;

/// <summary>Makes the solid again under a scratch key, so a thickness can be tried before the person accepts it, and gives the key back.</summary>
public sealed class GetUnfreedZonesQueryHandler : IQueryHandler
{
    public string QueryName => "GetUnfreedZones";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["bodyId"] = new("guid", Required: true),
        ["stepId"] = new("guid"),
        ["depth"] = new("number", Unit: UnitKinds.Length),
        ["thickness"] = new("number", Unit: UnitKinds.Length),
    };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["zones"] = new("array"),
    };

    public Query Create(QueryInput input) => new GetUnfreedZonesQuery
    {
        QueryId = input.QueryId,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        StepId = input.Parameters.GetValueOrDefault("stepId") as Guid?,
        Depth = input.Parameters.GetValueOrDefault("depth") as double?,
        Thickness = input.Parameters.GetValueOrDefault("thickness") as double?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var asked = (GetUnfreedZonesQuery)query;
        QueryHandlerResult Failure(string code, string message) => QueryHandlerResult.Failure(new ErrorDetail(code, message));
        var walk = KernelWalk.Of(document);
        if (document.Bodies.FirstOrDefault(record => record.Handle.Id == asked.BodyId) is not { } body)
            return Task.FromResult(Failure(DiagnosticCodes.GeomBodyNotFound, $"No body has the id '{asked.BodyId}'."));
        if (MixedShape.Root(walk.Graph, asked.BodyId) is not { } root)
            return Task.FromResult(Failure(DiagnosticCodes.FeatureNotFound, $"The body '{asked.BodyId}' has no free form at its base."));
        if (body.OwnFault() is { } own)
            return Task.FromResult(Failure(DiagnosticCodes.GeomBodyFaulted, $"The body '{asked.BodyId}' has the fault {own.Code}, so its zones have no answer."));
        if ((asked.Depth ?? asked.Thickness) is not null && root.Steps.All(step => step.Command.CommandId != asked.StepId))
            return Task.FromResult(Failure(DiagnosticCodes.FeatureNotFound, $"The step '{asked.StepId}' does not work on this free form."));
        if (asked.Depth is { } depth && !(double.IsFinite(depth) && depth > 0) || asked.Thickness is { } thickness && !(double.IsFinite(thickness) && thickness >= 0))
            return Task.FromResult(Failure(DiagnosticCodes.CageInvalid, "The depth is not a positive number, or the thickness is not 0 or a positive number."));

        var key = Guid.NewGuid();
        var made = MixedBody.Make(backend, walk, asked.BodyId, key, ct, asked.Thickness is { } tried ? (asked.StepId!.Value, tried) : null);
        try
        {
            if (made.Fault is { } fault)
                return Task.FromResult(Failure(DiagnosticCodes.FreeUnsupported, $"The free form does not take this: {fault}."));
            return Task.FromResult(QueryHandlerResult.Success(new UnfreedZonesInfo([.. made.Zones.Select(state => Info(state, made.Shape!))])));
        }
        finally
        {
            backend.Release(new BodyHandle(key));
        }

        UnfreedZoneInfo Info(ZoneState state, MixedShape shape)
        {
            var zone = state.Zone;
            var needed = zone.Step == asked.StepId ? asked.Depth : null;
            var ledge = zone.Kept is null ? (double?)null : shape.Ledge(backend, key, zone.Kept);
            return new(zone.Step, zone.Name, Verdicts.Token(needed is { } value ? ZoneCheck.Enough(state, value) : state.Verdict),
                needed is null ? state.Reason : state.Depth is null ? "unknown-depth" : null, state.Depth, zone.Wall > 0 ? zone.Wall : null, zone.Thickness,
                ledge is { } known && double.IsNaN(known) ? null : ledge);
        }
    }
}
