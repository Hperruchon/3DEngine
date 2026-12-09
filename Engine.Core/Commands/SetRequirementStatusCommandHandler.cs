using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Persistence;

namespace Engine.Core.Commands;

// ADR-0226 items 4 and 6 (phase P13a, TASK-0538): the command that sets the status of a requirement. The order of the checks:
// the requirement, the status. A status and a test that the requirement has already change nothing, so they are refused, as a
// state that a joint has is. A new physical test of a verified requirement is a change.
public sealed class SetRequirementStatusCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetRequirementStatus";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["requirementId"] = new("guid", Required: true),
            ["status"] = new("string", Required: true),
            ["date"] = new("string"),
            ["result"] = new("string"),
            ["note"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["requirementId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetRequirementStatusCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["requirementId"] = set.RequirementId,
            ["status"] = set.Status,
            ["date"] = set.Date,
            ["result"] = set.Result,
            ["note"] = set.Note,
        };
    }

    public Command Create(CommandInput input) => new SetRequirementStatusCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        RequirementId = (Guid)input.Parameters["requirementId"]!,
        Status = (string)input.Parameters["status"]!,
        Date = input.Parameters.GetValueOrDefault("date") as string,
        Result = input.Parameters.GetValueOrDefault("result") as string,
        Note = input.Parameters.GetValueOrDefault("note") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetRequirementStatusCommand)command;
        if (RequirementResults.Find(document, set.RequirementId) is not { } requirement)
            return RequirementResults.NotFound(set.RequirementId);

        var (verification, fault) = RequirementResults.Status(set.Status, set.Date, set.Result, set.Note);
        if (fault is not null)
            return RequirementResults.Invalid(fault);
        if (requirement.Status == set.Status && requirement.Verification == verification)
            return RequirementResults.Invalid($"The requirement '{requirement.Id}' already has this status and this test, so the command changes nothing (ADR-0226 item 6).");

        var changed = requirement with { Status = set.Status, Verification = verification };
        var outputs = new Outputs(new Dictionary<string, object?> { ["requirementId"] = requirement.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, changedRequirements: [changed]));
    }
}
