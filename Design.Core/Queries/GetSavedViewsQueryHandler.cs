using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.View;

namespace Design.Core.Queries;

public sealed class GetSavedViewsQueryHandler : IQueryHandler
{
    public string QueryName => "GetSavedViews";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["views"] = new("array") };

    public Query Create(QueryInput input) => new GetSavedViewsQuery { QueryId = input.QueryId };

    // A view that somebody removed and took back is in the log two times.
    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct) =>
        Task.FromResult(QueryHandlerResult.Success(new SavedViewsInfo(
            [.. GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<SavedViewRecord>().ToDictionary(view => view.Id)).DistinctBy(view => view.Id)])));
}
