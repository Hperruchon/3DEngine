using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

public sealed class AddStrengthCheckCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddStrengthCheck";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["name"] = new("string", Required: true),
        ["kind"] = new("string", Required: true),
        ["bodyId"] = new("guid", Required: true),
        ["otherBodyId"] = new("guid"),
        ["contentsMass"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = StrengthCheckResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var check = (AddStrengthCheckCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = check.CheckName,
            ["kind"] = check.Kind,
            ["bodyId"] = check.BodyId,
            ["otherBodyId"] = check.OtherBodyId,
            ["contentsMass"] = check.ContentsMass,
        };
    }

    public Command Create(CommandInput input) => new AddStrengthCheckCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        CheckName = (string)input.Parameters["name"]!,
        Kind = (string)input.Parameters["kind"]!,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        OtherBodyId = input.Parameters.GetValueOrDefault("otherBodyId") as Guid?,
        ContentsMass = input.Parameters.GetValueOrDefault("contentsMass") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(StrengthCheckResults.Add((AddStrengthCheckCommand)command, document));
}
