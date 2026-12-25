using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Data;

namespace Design.Core.Queries;

// ADR-0604 item 6 (row B2.1, TASK-1205): the query reads the records only, so it gives no error.
public sealed class GetMakingQueryHandler : IQueryHandler
{
    public string QueryName => "GetMaking";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["bodies"] = new("array"), ["materials"] = new("array"), ["processes"] = new("array") };

    public Query Create(QueryInput input) => new GetMakingQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var bodies = LogOrder.Bodies(document).Select(body =>
        {
            var (making, giver) = MakingResults.Of(document, body);
            var sheet = making?.MaterialId is { } id ? DataSheetResults.Find(document, id) : null;
            var (condition, missing) = PrintValues.Of(sheet, making?.Filling);
            return new BodyMaking(body.Handle.Id, making?.MaterialId, making?.Filling, giver, condition, missing, making?.Mass, making?.ProcessId, making?.Down);
        }).ToList();
        var materials = Used(document, bodies.Select(body => body.MaterialId))
            .Select(sheet => new MaterialValues(sheet.Id, sheet.Key, sheet.Version, sheet.Name, DataValues.InEffect(sheet)))
            .ToList();
        var processes = Used(document, bodies.Select(body => body.ProcessId))
            .Select(sheet => new ProcessValues(sheet.Id, sheet.Key, sheet.Version, sheet.Name, DataValues.InEffect(sheet), DataSheetText.Read(sheet.Text).Sheet!.Errors))
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new MakingInfo(bodies, materials, processes)));
    }

    private static IEnumerable<DataSheetRecord> Used(Document document, IEnumerable<Guid?> ids)
    {
        var used = ids.ToHashSet();
        return GetSheetsQueryHandler.InLogOrder(document, DataSheetResults.All(document).Where(sheet => used.Contains(sheet.Id)).ToDictionary(sheet => sheet.Id))
            .DistinctBy(sheet => sheet.Id);
    }
}
