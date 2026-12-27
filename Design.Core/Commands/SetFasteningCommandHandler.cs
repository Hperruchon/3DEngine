using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0881 item 4 (row B11.6, TASK-1743). The holes change before, with SetHole in the same group of commands: a size that the holes do not fit is
// refused, and the group then changes nothing.
public sealed class SetFasteningCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetFastening";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["fasteningId"] = new("guid", Required: true),
        ["size"] = new("string", Required: true),
        ["length"] = new("number", Required: false, Unit: UnitKinds.Length),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["fasteningId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetFasteningCommand)command;
        var parameters = new Dictionary<string, object?>(StringComparer.Ordinal) { ["fasteningId"] = set.FasteningId, ["size"] = set.Size };
        if (set.Length is { } length)
            parameters["length"] = length;
        return parameters;
    }

    public Command Create(CommandInput input) => new SetFasteningCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        FasteningId = (Guid)input.Parameters["fasteningId"]!,
        Size = (string)input.Parameters["size"]!,
        Length = input.Parameters.GetValueOrDefault("length") as double?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetFasteningCommand)command, document));

    private static CommandHandlerResult Result(SetFasteningCommand set, Document document)
    {
        if (document.FindRecord(typeof(FasteningRecord), set.FasteningId) is not FasteningRecord fastening)
            return FasteningResults.NotFound(set.FasteningId);
        var changed = new List<HardwareRecord>();
        foreach (var id in fastening.HardwareIds)
        {
            if (document.FindRecord(typeof(HardwareRecord), id) is not HardwareRecord before || GroupResults.Body(document, before.BodyId) is not { } body)
                return FasteningResults.Invalid($"The piece '{id}' of the fixing or its body is not in the project (ADR-0881 item 4).");
            var (piece, refusal) = HardwareResults.Checked(document, before with
            {
                BodyId = body.Handle.Id,
                Size = set.Size,
                Length = before.Kind == HardwareRecord.Screw ? set.Length ?? before.Length : null,
            });
            if (refusal is not null)
                return refusal;
            if (piece != before)
                changed.Add(piece!);
        }

        if (changed.Count == 0)
            return FasteningResults.Invalid($"The fixing '{fastening.Id}' already has this size and this length, so the command changes nothing (ADR-0881 item 4).");
        return FasteningResults.Fault(document, fastening, changed) is { } fault
            ? FasteningResults.Invalid(fault)
            : CommandHandlerResult.Success(
                new Outputs(new Dictionary<string, object?> { ["fasteningId"] = fastening.Id }),
                changes: [.. changed.Select(RecordChange.Changed)]);
    }
}
