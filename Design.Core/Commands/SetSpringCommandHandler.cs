using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0807 item 2 (row S3.2, TASK-1626): the command that replaces each field of a spring on a joint.
public sealed class SetSpringCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetSpring";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = 
        new Dictionary<string, FieldSchema>(MechanicsResults.SpringFields) { ["springId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["springId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetSpringCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["springId"] = set.SpringId,
            ["sheetId"] = set.SheetId,
            ["jointId"] = set.JointId,
            ["freePlace"] = set.FreePlace,
        };
    }

    public Command Create(CommandInput input) => new SetSpringCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SpringId = (Guid)input.Parameters["springId"]!,
        SheetId = (Guid)input.Parameters["sheetId"]!,
        JointId = (Guid)input.Parameters["jointId"]!,
        FreePlace = (string)input.Parameters["freePlace"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetSpringCommand)command, document));

    private static CommandHandlerResult Result(SetSpringCommand set, Document document)
    {
        if (document.FindRecord(typeof(SpringRecord), set.SpringId) is not SpringRecord before)
            return MechanicsResults.NoSpring(set.SpringId);
        var (spring, refusal) = MechanicsResults.Spring(document, set.SpringId, set.SheetId, set.JointId, set.FreePlace);
        if (refusal is not null)
            return refusal;
        return spring == before
            ? MechanicsResults.Failure(DiagnosticCodes.SpringInvalid, $"The spring '{set.SpringId}' already has these values, so the command changes nothing (ADR-0807 item 2).")
            : MechanicsResults.Success("springId", RecordChange.Changed(spring!));
    }
}
