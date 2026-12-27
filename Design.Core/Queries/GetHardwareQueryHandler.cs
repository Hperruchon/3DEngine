using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;

namespace Design.Core.Queries;

// ADR-0876 item 4 (row B11.4, TASK-1737). The query gives no error and writes nothing to the log.
public sealed class GetHardwareQueryHandler : IQueryHandler
{
    public string QueryName => "GetHardware";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["hardware"] = new("array") };

    public Query Create(QueryInput input) => new GetHardwareQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        // An old screw has no sheet: its empty SheetId stays in this method.
        var pieces = document.Screws.Select(screw => (Piece: new HardwareRecord(screw.Id, HardwareRecord.Screw, Guid.Empty, screw.Size, screw.Length, screw.BodyId, screw.Hole, screw.Seat), Head: (string?)screw.Head))
            .Concat(((IDocumentView)document).Records<HardwareRecord>().Select(hardware => (Piece: hardware, Head: (string?)null)));
        var entries = GetSheetsQueryHandler.InLogOrder(document, pieces.ToDictionary(one => one.Piece.Id)).Select(one =>
        {
            var piece = one.Piece;
            var body = GroupResults.Body(document, piece.BodyId);
            var (frame, hole, fault) = body is null
                ? (null, null, $"No live body continues the body '{piece.BodyId}' of the hardware.")
                : HardwareResults.Place(document, body, piece);
            return new HardwareEntry(piece.Id, piece.Kind, one.Head is null ? piece.SheetId : null, one.Head, piece.Size, piece.Length, piece.BodyId, piece.Hole, piece.Seat,
                piece.Offset, piece.Turn, piece.Flip, body?.Handle.Id, frame, hole, fault);
        }).ToList();
        return Task.FromResult(QueryHandlerResult.Success(new HardwareInfo(entries)));
    }
}
