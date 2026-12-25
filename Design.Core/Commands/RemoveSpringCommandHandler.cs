using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0807 item 2 (row S3.2, TASK-1626): the command that removes a spring on a joint.
public sealed class RemoveSpringCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveSpring";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = 
        new Dictionary<string, FieldSchema> { ["springId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["springId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var remove = (RemoveSpringCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["springId"] = remove.SpringId,
        };
    }

    public Command Create(CommandInput input) => new RemoveSpringCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SpringId = (Guid)input.Parameters["springId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((RemoveSpringCommand)command, document));

    private static CommandHandlerResult Result(RemoveSpringCommand remove, Document document)
    {
        return document.FindRecord(typeof(SpringRecord), remove.SpringId) is null
            ? MechanicsResults.NoSpring(remove.SpringId)
            : MechanicsResults.Success("springId", RecordChange.Removed<SpringRecord>(remove.SpringId));
    }
}
