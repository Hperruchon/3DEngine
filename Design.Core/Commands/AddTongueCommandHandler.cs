using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0315 (row B5.12, TASK-0693): the command of a tongue. TongueHandler applies it.
public sealed class AddTongueCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddTongue";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["bodyId"] = new("guid", Required: true),
        ["edges"] = new("string", Required: true),
        ["thickness"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["height"] = new("number", Required: true, Unit: UnitKinds.Length),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid") };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (AddTongueCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal) { ["bodyId"] = typed.BodyId, ["edges"] = typed.Edges, ["thickness"] = typed.Thickness, ["height"] = typed.Height };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new AddTongueCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Edges = (string)input.Parameters["edges"]!,
        Thickness = (double)input.Parameters["thickness"]!,
        Height = (double)input.Parameters["height"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var tongue = (AddTongueCommand)command;
        var (shape, code, message) = TongueHandler.Refusal(document, tongue.BodyId) is { } refusal ? (null, refusal.Code, refusal.Message) : TongueShape.Of(KernelWalk.Of(document), tongue);
        return TongueHandler.Apply(tongue, tongue.BodyId, shape?.Solids(tongue.CommandId), cut: false, (code, message), document, backend);
    }
}
