using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0313 item 1 (row B2.16): a cone changes its size as a cylinder does.
public sealed class SetConeSizeCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetConeSize";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["coneId"] = new("guid", Required: true),
            ["radius"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["height"] = new("number", Required: true, Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["coneId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetConeSizeCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["coneId"] = typed.ConeId,
            ["radius"] = typed.Radius,
            ["height"] = typed.Height,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new SetConeSizeCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ConeId = (Guid)input.Parameters["coneId"]!,
        Radius = (double)input.Parameters["radius"]!,
        Height = (double)input.Parameters["height"]!,
    };

    public Task<CommandHandlerResult> Handle(
        Command command,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
    {
        var set = (SetConeSizeCommand)command;
        if (!(PrimitiveSize.Valid(set.Radius) && PrimitiveSize.Valid(set.Height)))
            return Task.FromResult(PrimitiveSize.Failure(
                DiagnosticCodes.GeomInvalidParam, "SetConeSize requires a radius and a height that are finite and greater than zero."));

        return Task.FromResult(PrimitiveSize.Apply(command, document, backend, set.ConeId, "CreateCone", "coneId"));
    }
}
