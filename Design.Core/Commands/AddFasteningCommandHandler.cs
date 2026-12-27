using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0881 item 3 (row B11.6, TASK-1743).
public sealed class AddFasteningCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddFastening";
    public int SchemaVersion => 1;

    // As for the members of a group: a list of identities is one text with commas.
    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["hold"] = new("string", Required: true),
        ["headBodyId"] = new("guid", Required: true),
        ["holdBodyId"] = new("guid", Required: true),
        ["hardwareIds"] = new("string", Required: true),
        ["cutIds"] = new("string", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["fasteningId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddFasteningCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["hold"] = add.Hold,
            ["headBodyId"] = add.HeadBodyId,
            ["holdBodyId"] = add.HoldBodyId,
            ["hardwareIds"] = add.HardwareIds,
            ["cutIds"] = add.CutIds,
        };
    }

    public Command Create(CommandInput input) => new AddFasteningCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        Hold = (string)input.Parameters["hold"]!,
        HeadBodyId = (Guid)input.Parameters["headBodyId"]!,
        HoldBodyId = (Guid)input.Parameters["holdBodyId"]!,
        HardwareIds = (string)input.Parameters["hardwareIds"]!,
        CutIds = (string)input.Parameters["cutIds"]!,
    };

    // A text that is not an identity becomes the empty identity, which no piece and no hole has: the check then refuses it.
    private static IReadOnlyList<Guid> Ids(string text) => [.. text.Split(',').Select(item => Guid.TryParse(item.Trim(), out var id) ? id : Guid.Empty)];

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((AddFasteningCommand)command, document));

    private static CommandHandlerResult Result(AddFasteningCommand add, Document document)
    {
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return MechanicsResults.Failure(DiagnosticCodes.FasteningIdInUse, $"The log holds a command with the id '{add.CommandId}', and a fixing takes the id of its command.");
        if (GroupResults.Body(document, add.HeadBodyId) is not { } head || GroupResults.Body(document, add.HoldBodyId) is not { } hold)
            return FasteningResults.Invalid("The body under the head or the body that holds is not a live body (ADR-0881 item 3).");
        var fastening = new FasteningRecord(add.CommandId, add.Hold, GroupResults.Identity(head), GroupResults.Identity(hold), Ids(add.HardwareIds), Ids(add.CutIds));
        if (((IDocumentView)document).Records<FasteningRecord>().FirstOrDefault(other
                => other.HardwareIds.Intersect(fastening.HardwareIds).Any() || other.CutIds.Intersect(fastening.CutIds).Any()) is { } owner)
            return FasteningResults.Invalid($"The fixing '{owner.Id}' already has one of these pieces or holes, and each one is in one fixing (ADR-0881 item 3).");
        return FasteningResults.Fault(document, fastening) is { } fault
            ? FasteningResults.Invalid(fault)
            : MechanicsResults.Success("fasteningId", RecordChange.Created(fastening));
    }
}
