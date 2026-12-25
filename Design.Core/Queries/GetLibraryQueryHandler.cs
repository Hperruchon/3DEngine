using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Data;
using Design.Values.Library;

namespace Design.Core.Queries;

// ADR-0604 item 9 (row B5.4, TASK-1207): the query reads the library of the app only, so it gives no error.
public sealed class GetLibraryQueryHandler : IQueryHandler
{
    public string QueryName => "GetLibrary";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["sheets"] = new("array") };

    public Query Create(QueryInput input) => new GetLibraryQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(QueryHandlerResult.Success(new LibraryInfo([.. SheetLibrary.Texts().Select(Read)])));

    private static LibrarySheet Read(string text)
    {
        var (sheet, _, fault) = DataSheetText.Read(text);
        return sheet is null
            ? throw new InvalidOperationException($"A sheet of the library is wrong. {fault}")
            : new LibrarySheet(sheet.Family, sheet.Key, sheet.Version, sheet.Name, sheet.Hash, text, sheet.Values);
    }
}
