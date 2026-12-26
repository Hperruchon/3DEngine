using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0810 item 2 (row S7.5, TASK-1632): the command that removes the contact shape of a body.
public sealed class RemoveContactShapeCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveContactShape";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["bodyId"] = new("guid", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => MakingResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (RemoveContactShapeCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
        };
    }

    public Command Create(CommandInput input) => new RemoveContactShapeCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((RemoveContactShapeCommand)command, document));

    private static CommandHandlerResult Result(RemoveContactShapeCommand remove, Document document)
    {
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == remove.BodyId) is not { } body)
            return MechanicsResults.Failure(DiagnosticCodes.MakingBodyNotFound, $"No live body has the id '{remove.BodyId}'.");
        if (ContactShapeResults.Own(document, body) is not { } own)
            return ContactShapeResults.Invalid($"The body '{remove.BodyId}' has no contact shape of its own, so the command removes nothing.");
        return CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["bodyId"] = remove.BodyId }), changes: [RecordChange.Removed<ContactShapeRecord>(own.BodyId)]);
    }
}
