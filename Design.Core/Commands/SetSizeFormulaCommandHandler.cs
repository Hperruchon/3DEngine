using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sizes;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.Sizes;

namespace Design.Core.Commands;

// ADR-0878 (row B17.4, TASK-1739): the formula of one field of a step, or of a distance or a radius of a sketch. An empty formula removes the link. The step keeps its number.
public sealed class SetSizeFormulaCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetSizeFormula";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["targetId"] = new("guid", Required: true),
        ["field"] = new("string", Required: true),
        ["formula"] = new("string", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["linkId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var c = (SetSizeFormulaCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["targetId"] = c.TargetId,
            ["field"] = c.Field,
            ["formula"] = c.Formula,
        };
    }

    public Command Create(CommandInput input) => new SetSizeFormulaCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        TargetId = (Guid)input.Parameters["targetId"]!,
        Field = (string)input.Parameters["field"]!,
        Formula = (string)input.Parameters["formula"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Apply((SetSizeFormulaCommand)command, document));

    private static CommandHandlerResult Apply(SetSizeFormulaCommand command, Document document)
    {
        var table = SizeTable.Of(document);
        var old = table.Links.FirstOrDefault(link => link.TargetId == command.TargetId && link.Field == command.Field);
        if (string.IsNullOrWhiteSpace(command.Formula))
            return old is null
                ? CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.NamedSizeNotFound, $"The field '{command.Field}' of {command.TargetId} has no formula."))
                : Success(old.Id, RecordChange.Removed<SizeLinkRecord>(old.Id));

        var link = new SizeLinkRecord(old?.Id ?? command.CommandId, command.TargetId, command.Field, command.Formula);
        var fields = SizeFields.Of(document, link.TargetId);
        if (SizeTable.Replays)
        {
            // The kind of the field changes no id in the stored formula.
            var kind = fields?.TryGetValue(link.Field, out var known) == true ? known.Kind : Design.Values.SizeKind.Length;
            return Success(link.Id, Change(link with { Formula = table.Read(link.Formula, kind).Stored ?? link.Formula }));
        }

        // ADR-0878 item 8: a step of a body that is removed takes no link.
        var steps = FeatureList.Of(document);
        if (steps.Creator(link.TargetId) is not null && !document.Bodies.Any(body => Dependants.Chain(steps, body.Handle.Id).Contains(link.TargetId)))
            fields = null;
        if (fields is null)
            return CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.NamedSizeNotFound, $"The Document has no step and no constraint {link.TargetId}."));
        if (!fields.TryGetValue(link.Field, out var field))
            return CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.NamedSizeField,
                $"The field '{link.Field}' of {link.TargetId} takes no formula. {(fields.Count == 0 ? "This step has no such field." : $"Use one of: {string.Join(", ", fields.Keys)}.")}"));
        if (old is null && table.Links.Count >= SizeTable.MaximumLinks)
            return CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.NamedSizeLimit, $"A Document has at most {SizeTable.MaximumLinks} fields with a formula."));
        var read = table.Read(link.Formula, field.Kind);
        if (read.Fault is { } fault)
            return CommandHandlerResult.Failure(SizeTable.Error(fault));

        return Success(link.Id, Change(link with { Formula = read.Stored! }), SizeTable.Same(field.Value, read.Value!.Value) ? [] :
        [
            new Diagnostic(Severity.Warning, DiagnosticCodes.NamedSizeNotFollowed,
                $"The step did not change. {SizeTable.Label(link)} is {SizeTable.Text(field.Value)}, and its formula gives {SizeTable.Text(read.Value.Value)}."),
        ]);

        RecordChange Change(SizeLinkRecord record) => old is null ? RecordChange.Created(record) : RecordChange.Changed(record);
    }

    private static CommandHandlerResult Success(Guid link, RecordChange change, IReadOnlyList<Diagnostic>? diagnostics = null)
        => CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["linkId"] = link }), diagnostics ?? [], changes: [change]);
}
