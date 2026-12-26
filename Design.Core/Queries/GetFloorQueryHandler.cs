using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0810 item 5 (row S7.5, TASK-1632): the query reads the records and the data sheets only, so it gives no error.
public sealed class GetFloorQueryHandler : IQueryHandler
{
    public string QueryName => "GetFloor";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["floor"] = new("object"), ["contacts"] = new("array") };

    public Query Create(QueryInput input) => new GetFloorQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        if (FloorResults.Of(document) is not { } floor)
            return Task.FromResult(QueryHandlerResult.Success(new FloorInfo(null, [])));
        var contacts = document.Bodies.Select(body => SurfaceFriction.Between(document, body, floor.Surface)).ToList();
        var unknown = contacts.Where(contact => contact.Start.State == ValueState.Unknown || contact.Slide.State == ValueState.Unknown).Select(contact => contact.BodyId).ToList();
        return Task.FromResult(QueryHandlerResult.Success(
            new FloorInfo(floor, [.. contacts.Select(contact => new FloorContactInfo(contact.BodyId, contact.Surface, contact.Pair, Range(contact.Start), Range(contact.Slide), Range(contact.Bounce), SurfaceFriction.Conditions(document, contact.Pair)))]),
            unknown.Count == 0 ? null :
            [
                new Diagnostic(Severity.Warning, DiagnosticCodes.FloorFrictionUnknown,
                    $"The friction between the floor '{floor.Surface}' and {unknown.Count} of the {contacts.Count} bodies is not known, at the start of the slip or during the slip. With no value in the data sheet of the two surfaces, it is between 0 and 1.0. Give a material or a surface to the body, and a data sheet to the pair (ADR-0810 item 4).",
                    Data: new Dictionary<string, object?> { ["bodyIds"] = unknown }),
            ]));
    }

    // SurfaceFriction gives each side.
    private static ContactRange Range(LowHigh range) => new(range.Low!.Value, range.Value, range.High!.Value, ValueStates.Words[(int)range.State]);
}
