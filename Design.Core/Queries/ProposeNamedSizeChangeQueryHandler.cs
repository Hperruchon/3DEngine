using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Sizes;

namespace Design.Core.Queries;

public sealed class ProposeNamedSizeChangeQueryHandler : IQueryHandler
{
    public string QueryName => "ProposeNamedSizeChange";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["namedSizeId"] = new("guid"), ["formula"] = new("string") };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["steps"] = new("array"), ["changes"] = new("array") };

    public Query Create(QueryInput input) => new ProposeNamedSizeChangeQuery
    {
        QueryId = input.QueryId,
        NamedSizeId = input.Parameters.GetValueOrDefault("namedSizeId") as Guid?,
        Formula = input.Parameters.GetValueOrDefault("formula") as string,
    };

    public async Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var asked = (ProposeNamedSizeChangeQuery)query;
        var table = SizeTable.Of(document);
        var steps = new List<CommandStep>();
        if (asked.NamedSizeId is not null || asked.Formula is not null)
        {
            var id = asked.NamedSizeId ?? Guid.Empty;
            if (table.Size(id) is not { } size)
                return QueryHandlerResult.Failure(SizeTable.NotFound(id));
            var handler = new SetNamedSizeCommandHandler();
            var set = new SetNamedSizeCommand { CommandId = NextId(), NamedSizeId = id, SizeName = size.Name, Formula = asked.Formula ?? table.Shown(size.Formula) };
            // The command itself says if the formula is good. Its answer changes nothing here.
            if ((await handler.Handle(set, document, backend, ct).ConfigureAwait(false)).Error is { } refused)
                return QueryHandlerResult.Failure(refused);
            Add(handler, set);
            table = table.With(size with { Formula = set.Formula });
        }

        var list = FeatureList.Of(document);
        var changes = new List<NamedSizeChange>();
        // A sketch comes before the solids that it makes. The order of the solids is the one of the steps.
        foreach (var target in table.Links.GroupBy(link => link.TargetId).OrderBy(links => list.Creator(links.Key) is { } creator ? list.Order(creator.CommandId) : -1).ThenBy(links => links.Key))
        {
            if (SizeFields.Of(document, target.Key) is not { } now)
                continue;
            var wanted = target.Where(link => now.ContainsKey(link.Field))
                .Select(link => (link.Field, now[link.Field].Value, New: table.Read(link.Formula, now[link.Field].Kind).Value)).ToList();
            var late = wanted.Where(field => !SizeTable.Same(field.New, field.Value)).ToList();
            if (late.Count == 0 || wanted.Any(field => field.New is null))
                continue;
            var (setter, fields) = SizeFields.Setter(document, target.Key);
            foreach (var (field, _, value) in late)
                fields[field] = value;
            Add(setter, setter.Create(new CommandInput(ParameterBinder.Bind(setter.Parameters, fields).Values!, NextId(), null)));
            changes.AddRange(late.Select(field => new NamedSizeChange(target.Key, field.Field, field.Value, field.New!.Value)));
        }

        return QueryHandlerResult.Success(new NamedSizeChangeInfo(steps, changes));

        Guid NextId() => GeometryKeys.Derive(query.QueryId, new Guid(steps.Count, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0));
        void Add(ICommandHandler handler, Command command) => steps.Add(new(handler.CommandName, handler.SchemaVersion, command.CommandId, ((ICommandEncoder)handler).Encode(command)));
    }
}
