using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0810 item 1 (row S7.5, TASK-1632): the command that gives the floor of the project.
public sealed class SetFloorCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetFloor";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["height"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["normalX"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["normalY"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["normalZ"] = new("number", Required: true, Unit: UnitKinds.Direction),
        ["surface"] = new("string", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetFloorCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["height"] = typed.Height,
            ["normalX"] = typed.NormalX,
            ["normalY"] = typed.NormalY,
            ["normalZ"] = typed.NormalZ,
            ["surface"] = typed.Surface,
        };
    }

    public Command Create(CommandInput input) => new SetFloorCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        Height = (double)input.Parameters["height"]!,
        NormalX = (double)input.Parameters["normalX"]!,
        NormalY = (double)input.Parameters["normalY"]!,
        NormalZ = (double)input.Parameters["normalZ"]!,
        Surface = (string)input.Parameters["surface"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetFloorCommand)command, document));

    private static CommandHandlerResult Result(SetFloorCommand set, Document document)
    {
        if (!double.IsFinite(set.Height))
            return FloorResults.Invalid("The height of the floor is not a finite number.");
        if (!FloorResults.IsDirection(set.NormalX, set.NormalY, set.NormalZ) || set.NormalZ <= 0)
            return FloorResults.Invalid("The normal of the floor goes up, out of the floor, so its Z number is above 0. For a flat floor, use 0, 0 and 1.");
        if (FloorResults.SurfaceRefusal(set.Surface) is { } reason)
            return FloorResults.Invalid(reason + $" For a floor that nobody knows, use {FloorRecord.UnknownSurface}.");

        var before = FloorResults.Of(document);
        var after = new FloorRecord(set.Height, set.NormalX, set.NormalY, set.NormalZ, set.Surface);
        return before == after
            ? FloorResults.Invalid("The project already has this floor, so the command changes nothing.")
            : CommandHandlerResult.Success(Contracts.Outputs.Empty, changes: [before is null ? RecordChange.Created(after) : RecordChange.Changed(after)]);
    }
}
