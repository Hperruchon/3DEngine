using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Requirements;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0226 items 1 to 6 (phase P13a, TASK-0538): the command that adds a requirement. The order of the checks: the identifier,
// the text, the value and the unit, the status, the references, the measure and the source. The handler reads no clock and no geometry.
public sealed class AddRequirementCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddRequirement";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["text"] = new("string", Required: true),
            ["value"] = new("number", Unit: UnitKinds.RequirementValue),
            ["unit"] = new("string"),
            ["references"] = new("string"),
            ["status"] = new("string", Required: true),
            ["date"] = new("string"),
            ["result"] = new("string"),
            ["note"] = new("string"),
            ["kind"] = new("string"),
            ["measure"] = new("string"),
            ["source"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["requirementId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddRequirementCommand)command;
        var parameters = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["text"] = add.Text,
            ["value"] = add.Value,
            ["unit"] = add.Unit,
            ["references"] = add.References,
            ["status"] = add.Status,
            ["date"] = add.Date,
            ["result"] = add.Result,
            ["note"] = add.Note,
        };

        // ADR-0254 item 1: the log holds a kind only when the command gives one, so the entry of a command with no kind does not
        // change.
        if (add.Kind is not null)
            parameters["kind"] = add.Kind;

        // ADR-0307 item 1: the same for the measure and the source.
        if (add.Measure is not null)
            parameters["measure"] = add.Measure;
        if (add.Source is not null)
            parameters["source"] = add.Source;
        return parameters;
    }

    public Command Create(CommandInput input) => new AddRequirementCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        Text = (string)input.Parameters["text"]!,
        Value = input.Parameters.GetValueOrDefault("value") as double?,
        Unit = input.Parameters.GetValueOrDefault("unit") as string ?? "",
        References = input.Parameters.GetValueOrDefault("references") as string,
        Status = (string)input.Parameters["status"]!,
        Date = input.Parameters.GetValueOrDefault("date") as string,
        Result = input.Parameters.GetValueOrDefault("result") as string,
        Note = input.Parameters.GetValueOrDefault("note") as string,
        Kind = input.Parameters.GetValueOrDefault("kind") as string,
        Measure = input.Parameters.GetValueOrDefault("measure") as string,
        Source = input.Parameters.GetValueOrDefault("source") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var add = (AddRequirementCommand)command;

        // Item 1: a requirement takes the identifier of its command, so a command that the log holds is refused, as for a joint.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return RequirementResults.Refused(DiagnosticCodes.RequirementIdInUse, $"The log holds a command with the id '{add.CommandId}', and a requirement takes the id of its command.");
        if (RequirementResults.TextFault(add.Text) is { } text)
            return RequirementResults.Invalid(text);
        if (RequirementResults.ValueFault(add.Value, add.Unit) is { } value)
            return RequirementResults.Invalid(value);

        // ADR-0254 item 1: the kind, "requirement" when the command gives none.
        var kind = add.Kind ?? RequirementRecord.Requirement;
        if (!RequirementRecord.Kinds.Contains(kind))
            return RequirementResults.Invalid($"The kind '{kind}' is not 'requirement' or 'assumption' (ADR-0254 item 1).");

        var (verification, status) = RequirementResults.Status(add.Status, add.Date, add.Result, add.Note);
        if (status is not null)
            return RequirementResults.Invalid(status);

        var (references, reference) = RequirementResults.References(document, add.References);
        if (reference is not null)
            return RequirementResults.Refused(DiagnosticCodes.RequirementReferenceInvalid, reference);

        if (RequirementResults.MeasureFault(add.Measure, add.Source, add.Value, add.Unit, references) is { } measure)
            return RequirementResults.Invalid(measure);

        var requirement = new RequirementRecord(add.CommandId, add.Text, add.Value, add.Unit, references, add.Status, verification, kind, add.Measure, add.Source);
        var outputs = new Outputs(new Dictionary<string, object?> { ["requirementId"] = requirement.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, createdRequirements: [requirement]));
    }
}
