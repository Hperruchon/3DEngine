using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0245 items 1 to 5 (phase P12, TASK-0558): the new size of a box in effect. The box and each step of its chain
// rebuild, and the checks of the assembly read the new solids.
public sealed class SetBoxSizeCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetBoxSize";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["boxId"] = new("guid", Required: true),
            ["sizeX"] = new("number", Required: true, Unit: UnitKinds.Length, Above: 0),
            ["sizeY"] = new("number", Required: true, Unit: UnitKinds.Length, Above: 0),
            ["sizeZ"] = new("number", Required: true, Unit: UnitKinds.Length, Above: 0),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["boxId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetBoxSizeCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["boxId"] = typed.BoxId,
            ["sizeX"] = typed.SizeX,
            ["sizeY"] = typed.SizeY,
            ["sizeZ"] = typed.SizeZ,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new SetBoxSizeCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BoxId = (Guid)input.Parameters["boxId"]!,
        SizeX = (double)input.Parameters["sizeX"]!,
        SizeY = (double)input.Parameters["sizeY"]!,
        SizeZ = (double)input.Parameters["sizeZ"]!,
    };

    public Task<CommandHandlerResult> Handle(
        Command command,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
    {
        var set = (SetBoxSizeCommand)command;
        return Task.FromResult(PrimitiveSize.Apply(command, document, backend, set.BoxId, "CreateBox", "boxId"));
    }
}
