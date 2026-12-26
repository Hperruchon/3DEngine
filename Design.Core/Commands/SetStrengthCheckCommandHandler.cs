using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

public sealed class SetStrengthCheckCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetStrengthCheck";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["strengthCheckId"] = new("guid", Required: true),
        ["name"] = new("string", Required: true),
        ["kind"] = new("string", Required: true),
        ["bodyId"] = new("guid", Required: true),
        ["otherBodyId"] = new("guid"),
        ["contentsMass"] = new("string"),
        ["heldFaces"] = new("string"),
        ["forces"] = new("string"),
        ["motionId"] = new("guid"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = StrengthCheckResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var check = (SetStrengthCheckCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["strengthCheckId"] = check.StrengthCheckId,
            ["name"] = check.CheckName,
            ["kind"] = check.Kind,
            ["bodyId"] = check.BodyId,
            ["otherBodyId"] = check.OtherBodyId,
            ["contentsMass"] = check.ContentsMass,
            ["heldFaces"] = check.HeldFaces,
            ["forces"] = check.Forces,
            ["motionId"] = check.MotionId,
        };
    }

    public Command Create(CommandInput input) => new SetStrengthCheckCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        StrengthCheckId = (Guid)input.Parameters["strengthCheckId"]!,
        CheckName = (string)input.Parameters["name"]!,
        Kind = (string)input.Parameters["kind"]!,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        OtherBodyId = input.Parameters.GetValueOrDefault("otherBodyId") as Guid?,
        ContentsMass = input.Parameters.GetValueOrDefault("contentsMass") as string,
        HeldFaces = input.Parameters.GetValueOrDefault("heldFaces") as string,
        Forces = input.Parameters.GetValueOrDefault("forces") as string,
        MotionId = input.Parameters.GetValueOrDefault("motionId") as Guid?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(StrengthCheckResults.Set((SetStrengthCheckCommand)command, document));
}
