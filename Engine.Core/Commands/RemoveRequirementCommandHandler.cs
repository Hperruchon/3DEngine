using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Persistence;

namespace Engine.Core.Commands;

// ADR-0226 item 6 (phase P13a, TASK-0538): the removal of a requirement, in the form of RemoveJointCommandHandler.
public sealed class RemoveRequirementCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveRequirement";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["requirementId"] = new("guid", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["requirementId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["requirementId"] = ((RemoveRequirementCommand)command).RequirementId };

    public Command Create(CommandInput input) => new RemoveRequirementCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        RequirementId = (Guid)input.Parameters["requirementId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var remove = (RemoveRequirementCommand)command;
        if (RequirementResults.Find(document, remove.RequirementId) is not { } requirement)
            return RequirementResults.NotFound(remove.RequirementId);

        var outputs = new Outputs(new Dictionary<string, object?> { ["requirementId"] = requirement.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, removedRequirements: [requirement.Id]));
    }
}
