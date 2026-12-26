using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0313 item 1 (row B2.16): a sphere changes its size as a cylinder does.
public sealed class SetSphereSizeCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetSphereSize";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["sphereId"] = new("guid", Required: true),
            ["radius"] = new("number", Required: true, Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["sphereId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetSphereSizeCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["sphereId"] = typed.SphereId,
            ["radius"] = typed.Radius,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new SetSphereSizeCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SphereId = (Guid)input.Parameters["sphereId"]!,
        Radius = (double)input.Parameters["radius"]!,
    };

    public Task<CommandHandlerResult> Handle(
        Command command,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
    {
        var set = (SetSphereSizeCommand)command;
        if (!PrimitiveSize.Valid(set.Radius))
            return Task.FromResult(PrimitiveSize.Failure(
                DiagnosticCodes.GeomInvalidParam, "SetSphereSize requires a radius that is finite and greater than zero."));

        return Task.FromResult(PrimitiveSize.Apply(command, document, backend, set.SphereId, "CreateSphere", "sphereId"));
    }
}
