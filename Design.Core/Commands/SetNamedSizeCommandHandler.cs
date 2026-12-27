using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sizes;
using Design.Core.Persistence;
using Design.Core.Sizes;

namespace Design.Core.Commands;

// ADR-0878 (row B17.4, TASK-1739): another name and another formula of a named size. It changes no step: a warning names each link that does not follow.
public sealed class SetNamedSizeCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetNamedSize";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["namedSizeId"] = new("guid", Required: true),
        ["name"] = new("string", Required: true),
        ["formula"] = new("string", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["namedSizeId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var c = (SetNamedSizeCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["namedSizeId"] = c.NamedSizeId,
            ["name"] = c.SizeName,
            ["formula"] = c.Formula,
        };
    }

    public Command Create(CommandInput input) => new SetNamedSizeCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        NamedSizeId = (Guid)input.Parameters["namedSizeId"]!,
        SizeName = (string)input.Parameters["name"]!,
        Formula = (string)input.Parameters["formula"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Apply((SetNamedSizeCommand)command, document));

    private static CommandHandlerResult Apply(SetNamedSizeCommand command, Document document)
    {
        var before = SizeTable.Of(document);
        if (before.Size(command.NamedSizeId) is not { } old)
            return CommandHandlerResult.Failure(SizeTable.NotFound(command.NamedSizeId));
        var size = old with { Name = command.SizeName, Formula = command.Formula };
        if (!SizeTable.Replays && before.NameFault(size.Name, size.Id) is { } refused)
            return CommandHandlerResult.Failure(refused);

        var after = before.With(size);
        var read = after.Read(size);
        var diagnostics = new List<Diagnostic>();
        if (!SizeTable.Replays)
        {
            if (read.Fault is { } fault)
                return CommandHandlerResult.Failure(SizeTable.Error(fault));

            // A formula that had a value keeps one. If not, the size that the person changed would break a part of the design that he
            // does not look at.
            foreach (var other in before.Sizes.Where(one => one.Id != size.Id))
                if (after.Read(other).Fault is { } broken && before.Read(other).Fault is null)
                    return CommandHandlerResult.Failure(SizeTable.Error(broken, other.Name));

            var late = new List<string>();
            foreach (var link in before.Links)
            {
                if (SizeFields.Of(document, link.TargetId)?.TryGetValue(link.Field, out var field) != true)
                    continue;
                var (was, now) = (before.Read(link.Formula, field.Kind), after.Read(link.Formula, field.Kind));
                if (now.Fault is { } broken && was.Fault is null)
                    return CommandHandlerResult.Failure(SizeTable.Error(broken, SizeTable.Label(link)));
                if (now.Value is { } wanted && !SizeTable.Same(was.Value, wanted) && !SizeTable.Same(field.Value, wanted))
                    late.Add($"{SizeTable.Label(link)} is {SizeTable.Text(field.Value)}, and its formula gives {SizeTable.Text(wanted)}");
            }

            if (late.Count > 0)
                diagnostics.Add(new Diagnostic(Severity.Warning, DiagnosticCodes.NamedSizeNotFollowed,
                    $"No step changed. {late.Count} link(s) do not follow the size '{size.Name}': {string.Join("; ", late)}."));
        }

        return CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["namedSizeId"] = size.Id }),
            diagnostics,
            changes: [RecordChange.Changed(size with { Formula = read.Stored ?? size.Formula })]);
    }
}
