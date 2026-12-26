using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Data;

namespace Design.Core.Queries;

// ADR-0812 item 6 (row S5.5, TASK-1634): the query reads the records only, so it gives no error.
public sealed class GetComponentsQueryHandler : IQueryHandler
{
    public string QueryName => "GetComponents";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["components"] = new("array") };

    public Query Create(QueryInput input) => new GetComponentsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var components = GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<ComponentRecord>().ToDictionary(component => component.Id))
            .DistinctBy(component => component.Id)
            .Select(component => Entry(document, component))
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new ComponentsInfo(components)));
    }

    private static ComponentEntry Entry(Document document, ComponentRecord component)
    {
        var sheet = DataSheetResults.Find(document, component.SheetId)!;
        var content = DataSheetText.Read(sheet.Text).Sheet!;
        var values = DataValues.InEffect(sheet);
        var known = values.Where(value => (value.Value ?? value.Low ?? value.High ?? value.Text) is not null).Select(value => value.Key).ToHashSet();
        var body = component.BodyId is { } origin ? MotionResults.BodyOf(document, origin) : null;
        return new(component, content.Kind!, sheet.Name, values, [.. DataKeys.Of(DataKeys.ListOf(content.Family, content.Kind)).Where(key => !known.Contains(key))],
            content.Parts, body?.Handle.Id, component.BodyId is not null && body is null, ComponentResults.MotorOf(document, component.Id)?.Id);
    }
}
