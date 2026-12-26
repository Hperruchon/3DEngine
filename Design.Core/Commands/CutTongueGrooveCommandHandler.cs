using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0315 (row B5.12, TASK-0693): the command of the groove of a tongue. TongueHandler applies it.
public sealed class CutTongueGrooveCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "CutTongueGroove";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["tongueId"] = new("guid", Required: true),
        ["bodyId"] = new("guid", Required: true),
        ["gapFunction"] = new("string", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid") };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (CutTongueGrooveCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal) { ["tongueId"] = typed.TongueId, ["bodyId"] = typed.BodyId, ["gapFunction"] = typed.GapFunction };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new CutTongueGrooveCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        TongueId = (Guid)input.Parameters["tongueId"]!,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        GapFunction = (string)input.Parameters["gapFunction"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var groove = (CutTongueGrooveCommand)command;
        var (shape, code, message) = TongueHandler.Refusal(document, groove.BodyId) is { } refusal ? (null, refusal.Code, refusal.Message) : GrooveShape.Of(KernelWalk.Of(document), groove);
        return TongueHandler.Apply(groove, groove.BodyId, shape?.Solids, cut: true, (code, message), document, backend);
    }
}
