using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sizes;
using Design.Core.Persistence;
using Design.Core.Sizes;

namespace Design.Core.Commands;

// ADR-0878 (row B17.4, TASK-1739): the removal of a named size. Users is "refuse" (the default) or "keep": each formula then has the formula of the size in its place.
public sealed class RemoveNamedSizeCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveNamedSize";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["namedSizeId"] = new("guid", Required: true),
        ["users"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["namedSizeId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var c = (RemoveNamedSizeCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["namedSizeId"] = c.NamedSizeId,
            ["users"] = c.Users,
        };
    }

    public Command Create(CommandInput input) => new RemoveNamedSizeCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        NamedSizeId = (Guid)input.Parameters["namedSizeId"]!,
        Users = input.Parameters.GetValueOrDefault("users") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Apply((RemoveNamedSizeCommand)command, document));

    private static CommandHandlerResult Apply(RemoveNamedSizeCommand command, Document document)
    {
        var table = SizeTable.Of(document);
        var id = command.NamedSizeId;
        if (table.Size(id) is not { } size)
            return CommandHandlerResult.Failure(SizeTable.NotFound(id));

        var sizes = table.Sizes.Where(one => one.Id != id && SizeTable.Uses(one.Formula, id)).ToList();
        var links = table.Links.Where(link => SizeTable.Uses(link.Formula, id)).ToList();
        if (command.Users is not "keep" && (sizes.Count + links.Count > 0 || command.Users is not (null or "refuse")))
            return CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.NamedSizeUsed, command.Users is null or "refuse"
                ? $"{sizes.Count + links.Count} formula(s) use the size '{size.Name}': {string.Join("; ", sizes.Select(one => one.Name).Concat(links.Select(SizeTable.Label)))}. "
                    + "Change them first, or send users 'keep' to put the formula of the size in its place."
                : $"The word '{command.Users}' is unknown for users. Use 'refuse' or 'keep'."));

        // The formula and not its value: 1/3 has no exact decimal text.
        string In(string formula) => formula.Replace(SizeTable.Token(id), $"({size.Formula})", StringComparison.OrdinalIgnoreCase);
        var kept = sizes.Select(one => one with { Formula = In(one.Formula) }).ToList();
        var after = kept.Aggregate(table.Without(id), (now, one) => now.With(one));
        if (!SizeTable.Replays)
        {
            foreach (var one in kept)
                if (Refusal(table.Read(table.Size(one.Id)!), after.Read(one), one.Name) is { } refused)
                    return refused;
            foreach (var link in links)
                if (SizeFields.Of(document, link.TargetId)?.TryGetValue(link.Field, out var field) == true
                    && Refusal(table.Read(link.Formula, field.Kind), after.Read(In(link.Formula), field.Kind), SizeTable.Label(link)) is { } refused)
                    return refused;
        }

        return CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["namedSizeId"] = id }),
            changes:
            [
                .. kept.Select(one => RecordChange.Changed(one)),
                .. links.Select(link => RecordChange.Changed(link with { Formula = In(link.Formula) })),
                RecordChange.Removed<NamedSizeRecord>(id),
            ]);
    }

    // A formula that is too long, or that has another value with the formula in place of the name, stops the removal.
    private static CommandHandlerResult? Refusal(Design.Values.SizeResult was, Design.Values.SizeResult now, string user)
        => now.Fault is { } fault
            ? was.Fault is null ? CommandHandlerResult.Failure(SizeTable.Error(fault, user)) : null
            : was.Value is { } value && !SizeTable.Same(now.Value, value)
                ? CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.NamedSizeUsed, $"{user}: its value changes without the size. Change this formula first."))
                : null;
}
