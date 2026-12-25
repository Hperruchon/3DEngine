using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Data;

namespace Design.Core.Queries;

// ADR-0604 item 3 (row B2.1, TASK-1205): the query reads the records only, so it gives no error.
public sealed class GetDataSheetsQueryHandler : IQueryHandler
{
    public string QueryName => "GetDataSheets";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["sheets"] = new("array") };

    public Query Create(QueryInput input) => new GetDataSheetsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var sheets = GetSheetsQueryHandler.InLogOrder(document, DataSheetResults.All(document).ToDictionary(sheet => sheet.Id))
            .DistinctBy(sheet => sheet.Id)
            .Select(sheet => new DataSheetEntry(sheet, DataValues.InEffect(sheet)))
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new DataSheetsInfo(sheets)));
    }
}
