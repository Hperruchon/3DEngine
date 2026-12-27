using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

public sealed class TranslateCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "Translate";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["dx"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["dy"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["dz"] = new("number", Required: true, Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    // Per ADR-0016.
    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (TranslateCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["dx"] = typed.Dx,
            ["dy"] = typed.Dy,
            ["dz"] = typed.Dz,
        };
    }

    public Command Create(CommandInput input) => new TranslateCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Dx = (double)input.Parameters["dx"]!,
        Dy = (double)input.Parameters["dy"]!,
        Dz = (double)input.Parameters["dz"]!,
    };

    public Task<CommandHandlerResult> Handle(
        Command command,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
    {
        var translate = (TranslateCommand)command;

        // 1. Operand must be live in the Document projection (backend-independent,
        // mirrors GetBoundingBox). This precedes the capability check so a bad
        // reference is reported the same way on any backend. A consumed body is
        // not live (ADR-0021 item 4).
        var source = document.Bodies.FirstOrDefault(b => b.Handle.Id == translate.BodyId);
        if (source is null)
        {
            return Task.FromResult(CommandHandlerResult.Failure(
                new ErrorDetail(
                    DiagnosticCodes.GeomBodyNotFound,
                    $"No body with id '{translate.BodyId}' exists in the Document.")));
        }

        // ADR-0083 item 4 (TASK-0258): a mesh body is viewed, framed and exported as STL only.
        if (!source.HasExactSolid())
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.MeshUnsupported, $"The body '{translate.BodyId}' is a mesh body of an STL file, which does not move (ADR-0083 item 4).")));

        // ADR-0227 item 6 (phase K32, TASK-0539, the answer Q2 A): the joint gives the place of its tight child, so a Translate of
        // the child is refused, as a PlaceBody of the child is.
        if (JointTree.HolderOf(document, source.Handle.Id) is { } holder)
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.JointPlaced,
                $"The body '{source.Handle.Id}' is the child of the joint '{holder.Id}', and the joint gives its placement: make the joint loose, or move its parent (ADR-0227 item 6).")));

        // 2. Backend must support transforms (the managed stub does not).
        var transform = backend.TryGet<ITransformOps>();
        if (transform is null)
        {
            return Task.FromResult(CommandHandlerResult.Failure(
                new ErrorDetail(
                    DiagnosticCodes.GeomCapMissing,
                    "Active backend does not implement ITransformOps; cannot translate a body.")));
        }

        // 3. Run the op. New body handle is deterministic from CommandId (ADR-0012 §4).
        // The commit consumes the source body (ADR-0021 item 3).
        var handle = new BodyHandle(translate.CommandId);
        try
        {
            transform.Translate(
                handle,
                // ADR-0037 item 2: the solid of the body, under its geometry key. ADR-0191 item 6 (TASK-0474): the shape in its
                // place, so the new body has the identity.
                new BodyHandle(Placements.Operand(transform, handle.Id, source)),
                translate.Dx, translate.Dy, translate.Dz);
        }
        catch (Exception ex)
        {
            // Operand and capability are validated above, so a throw here is a
            // backend/native fault, surfaced structurally rather than crashing.
            return Task.FromResult(CommandHandlerResult.Failure(
                new ErrorDetail(
                    DiagnosticCodes.GeomNativeOp,
                    $"Geometry backend failed to translate the body: {ex.Message}")));
        }

        var outputs = new Outputs(new Dictionary<string, object?>
        {
            ["bodyId"] = handle.Id,
        });

        return Task.FromResult(CommandHandlerResult.Success(
            outputs,
            createdBodies: new[] { new BodyRecord(handle, "Solid", source.Name, source.Visible, Role: source.Role) /* ADR-0197 item 2 */ },
            consumedBodies: new[] { new BodyHandle(translate.BodyId) },
            changes: HardwareResults.InNewFrame(document, source, null)));
    }
}
