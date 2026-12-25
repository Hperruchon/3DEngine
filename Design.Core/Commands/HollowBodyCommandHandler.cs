using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0607 (row B4.1, TASK-1210): the command that makes a box or a cylinder hollow. It reads the first command of the body, it makes the outer solid
// and the space (HollowShape), and it subtracts one from the other in the backend and in the kernel.
public sealed class HollowBodyCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "HollowBody";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["thickness"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["openFaces"] = new("string", Required: true),
            ["keep"] = new("string", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid") };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (HollowBodyCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["thickness"] = typed.Thickness,
            ["openFaces"] = typed.OpenFaces,
            ["keep"] = typed.Keep,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new HollowBodyCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Thickness = (double)input.Parameters["thickness"]!,
        OpenFaces = (string)input.Parameters["openFaces"]!,
        Keep = (string)input.Parameters["keep"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var hollow = (HollowBodyCommand)command;
        var operand = document.Bodies.FirstOrDefault(body => body.Handle.Id == hollow.BodyId);
        if (operand is null)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{hollow.BodyId}' exists in the Document.");
        if (operand.OwnFault() is { } broken)
            return Failure(DiagnosticCodes.GeomBodyFaulted, $"The body '{operand.Handle.Id}' has the fault {broken.Code}, so its solid comes from an earlier state and it cannot become hollow.");

        var walk = KernelWalk.Of(document);
        var (shape, code, message) = HollowShape.Of(hollow, KernelProjection.PlacedOf(walk.Graph, hollow.BodyId));
        if (shape is null)
            return Failure(code!, message!);
        if (KernelProjection.Boolean(document.DocumentId, hollow, shape.Outer, shape.Cutter) is not { } result)
            return Failure(DiagnosticCodes.HollowInvalid, $"The hollow leaves nothing of the body '{operand.Handle.Id}'.");

        if (backend.TryGet<ISolidMeshOps>() is not { } mesh || backend.TryGet<IBooleanOps>() is not { } boolean)
            return Failure(DiagnosticCodes.GeomCapMissing, "Active backend does not implement ISolidMeshOps and IBooleanOps; cannot make a body hollow.");

        var handle = new BodyHandle(hollow.CommandId);
        try
        {
            shape.Run(mesh, boolean, handle.Id);
        }
        catch (Exception ex)
        {
            // The inputs and the capabilities are checked above, so a throw here is a fault of the backend.
            return Failure(DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to make the body hollow: {ex.Message}");
        }

        // The result takes the name, the visibility, the placement and the role of the body, as a Hole does.
        var (datums, warnings) = Sketch.FaceGone.After(document, operand, handle.Id, result);
        return Task.FromResult(CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["bodyId"] = handle.Id }),
            diagnostics: warnings,
            createdBodies: [new BodyRecord(handle, "Solid", operand.Name, operand.Visible, Placement: operand.Placement, Role: operand.Role)],
            consumedBodies: [new BodyHandle(hollow.BodyId)],
            changedDatums: datums));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
