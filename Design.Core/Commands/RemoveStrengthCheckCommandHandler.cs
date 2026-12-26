using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

public sealed class RemoveStrengthCheckCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveStrengthCheck";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["strengthCheckId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = StrengthCheckResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["strengthCheckId"] = ((RemoveStrengthCheckCommand)command).StrengthCheckId };

    public Command Create(CommandInput input) => new RemoveStrengthCheckCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        StrengthCheckId = (Guid)input.Parameters["strengthCheckId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(StrengthCheckResults.Remove((RemoveStrengthCheckCommand)command, document));
}
