using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Persistence;

namespace Engine.Core.Commands;

// ADR-0245 items 1 to 5 (phase P12, TASK-0558): the new radius and height of a cylinder in effect. The cylinder and each
// step of its chain rebuild, and the checks of the assembly read the new solids.
public sealed class SetCylinderSizeCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetCylinderSize";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["cylinderId"] = new("guid", Required: true),
            ["radius"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["height"] = new("number", Required: true, Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["cylinderId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetCylinderSizeCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["cylinderId"] = typed.CylinderId,
            ["radius"] = typed.Radius,
            ["height"] = typed.Height,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new SetCylinderSizeCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        CylinderId = (Guid)input.Parameters["cylinderId"]!,
        Radius = (double)input.Parameters["radius"]!,
        Height = (double)input.Parameters["height"]!,
    };

    public Task<CommandHandlerResult> Handle(
        Command command,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
    {
        var set = (SetCylinderSizeCommand)command;
        if (!(PrimitiveSize.Valid(set.Radius) && PrimitiveSize.Valid(set.Height)))
            return Task.FromResult(PrimitiveSize.Failure(
                DiagnosticCodes.GeomInvalidParam, "SetCylinderSize requires a radius and a height that are finite and greater than zero."));

        return Task.FromResult(PrimitiveSize.Apply(command, document, backend, set.CylinderId, "CreateCylinder", "cylinderId", creator => creator is CreateCylinderCommand cylinder
            ? cylinder with { Radius = set.Radius, Height = set.Height }
            : null));
    }
}
