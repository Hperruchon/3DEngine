using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0807 item 2 (row S3.2, TASK-1626): the command that gives a spring on a joint.
public sealed class AddSpringCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddSpring";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = MechanicsResults.SpringFields;

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["springId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddSpringCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["sheetId"] = add.SheetId,
            ["jointId"] = add.JointId,
            ["freePlace"] = add.FreePlace,
        };
    }

    public Command Create(CommandInput input) => new AddSpringCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SheetId = (Guid)input.Parameters["sheetId"]!,
        JointId = (Guid)input.Parameters["jointId"]!,
        FreePlace = (string)input.Parameters["freePlace"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((AddSpringCommand)command, document));

    private static CommandHandlerResult Result(AddSpringCommand add, Document document)
    {
        // The spring takes the identifier of its command, as a data sheet does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return MechanicsResults.Failure(DiagnosticCodes.SpringInvalid, $"The log holds a command with the id '{add.CommandId}', and a spring takes the id of its command.");
        var (spring, refusal) = MechanicsResults.Spring(document, add.CommandId, add.SheetId, add.JointId, add.FreePlace);
        return refusal ?? MechanicsResults.Success("springId", RecordChange.Created(spring!));
    }
}
