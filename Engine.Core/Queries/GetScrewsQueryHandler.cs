using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Commands;
using Engine.Core.Fasteners;

namespace Engine.Core.Queries;

// ADR-0255 item 5 (row P19, TASK-0571). The query reads the records of the screws and the faces of their bodies, gives no error
// and writes nothing to the log. A screw whose body is gone, or whose faces give no place now, has a fault and no frame.
public sealed class GetScrewsQueryHandler : IQueryHandler
{
    public string QueryName => "GetScrews";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["screws"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new GetScrewsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var screws = GetSheetsQueryHandler.InLogOrder(document, document.Screws.ToDictionary(screw => screw.Id))
            .Select(screw =>
            {
                var size = ScrewTable.SizeOf(screw.Size)!;
                var head = ScrewTable.HeadOf(screw.Head, screw.Size)!;
                var body = GroupResults.Body(document, screw.BodyId);
                var (place, fault) = body is null
                    ? (null, $"No live body continues the body '{screw.BodyId}' of the screw.")
                    : ScrewPlace.Of(document, body, screw.Hole, screw.Seat);
                return new ScrewEntry(screw.Id, screw.Size, screw.Length, screw.Head, screw.BodyId, screw.Hole, screw.Seat,
                    body?.Handle.Id, size.Diameter, size.Pitch, head.Diameter, head.Height, place?.Frame, place?.HoleDiameter, fault);
            })
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new ScrewsInfo(screws)));
    }
}
