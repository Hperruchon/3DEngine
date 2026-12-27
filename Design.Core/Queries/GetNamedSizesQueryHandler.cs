using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Sizes;

namespace Design.Core.Queries;

// ADR-0878 item 4 (row B17.4, TASK-1739): the values and the states are calculated here, at each read. The file holds none of them.
public sealed class GetNamedSizesQueryHandler : IQueryHandler
{
    public string QueryName => "GetNamedSizes";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema> { ["sizes"] = new("array"), ["links"] = new("array") };

    public Query Create(QueryInput input) => new GetNamedSizesQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var table = SizeTable.Of(document);
        var sizes = table.Sizes.Select(size =>
        {
            var read = table.Read(size);
            return new NamedSizeEntry(size.Id, size.Name, size.Kind, table.Shown(size.Formula), read.Value, read.Fault?.Code,
            [
                .. table.Sizes.Where(one => SizeTable.Uses(one.Formula, size.Id)).Select(one => one.Name),
                .. table.Links.Where(link => SizeTable.Uses(link.Formula, size.Id)).Select(SizeTable.Label),
            ]);
        });
        var links = table.Links.Select(link =>
        {
            var shown = table.Shown(link.Formula);
            if (SizeFields.Of(document, link.TargetId)?.TryGetValue(link.Field, out var field) != true)
                return new SizeLinkEntry(link.Id, link.TargetId, link.Field, shown, null, DiagnosticCodes.NamedSizeField, null, false);
            var read = table.Read(link.Formula, field.Kind);
            return new SizeLinkEntry(link.Id, link.TargetId, link.Field, shown, read.Value, read.Fault?.Code, field.Value,
                read.Value is { } value && SizeTable.Same(field.Value, value));
        });
        return Task.FromResult(QueryHandlerResult.Success(new NamedSizesInfo([.. sizes], [.. links])));
    }
}
