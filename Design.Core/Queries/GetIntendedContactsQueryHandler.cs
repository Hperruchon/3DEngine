using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;

namespace Design.Core.Queries;

// ADR-0254 item 5 (row P13b, TASK-0570). The query reads the records of the contacts in the Document, so it needs no capability of
// the backend, gives no error and writes nothing to the log.
public sealed class GetIntendedContactsQueryHandler : IQueryHandler
{
    public string QueryName => "GetIntendedContacts";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["contacts"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new GetIntendedContactsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var contacts = GetSheetsQueryHandler.InLogOrder(document, document.IntendedContacts.ToDictionary(contact => contact.Id))
            .Select(contact => new ContactEntry(contact.Id, contact.BodyA, contact.BodyB, contact.Note,
                GroupResults.Body(document, contact.BodyA)?.Handle.Id, GroupResults.Body(document, contact.BodyB)?.Handle.Id))
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new IntendedContactsInfo(contacts)));
    }
}
