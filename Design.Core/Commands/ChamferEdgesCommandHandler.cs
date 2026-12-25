using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0301 (row B3.1, TASK-0662): the command of a flat chamfer. It reads the edges and their law in the owned kernel (SquareEdge), and it cuts
// one prism for each edge from the body, in the backend and in the kernel (ChamferStep).
public sealed class ChamferEdgesCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "ChamferEdges";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["edges"] = new("string", Required: true),
            ["size"] = new("number", Required: true, Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (ChamferEdgesCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["edges"] = typed.Edges,
            ["size"] = typed.Size,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new ChamferEdgesCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Edges = (string)input.Parameters["edges"]!,
        Size = (double)input.Parameters["size"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var chamfer = (ChamferEdgesCommand)command;
        if (!(double.IsFinite(chamfer.Size) && chamfer.Size > 0))
            return Failure(DiagnosticCodes.GeomInvalidParam, "ChamferEdges requires a size that is finite and greater than zero.");
        if (EdgeName.Read(chamfer.Edges).Fault is { } fault)
            return Failure(DiagnosticCodes.GeomInvalidParam, fault);

        var operand = document.Bodies.FirstOrDefault(body => body.Handle.Id == chamfer.BodyId);
        if (operand is null)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{chamfer.BodyId}' exists in the Document.");
        if (operand.Kind == ImportStlCommandHandler.MeshKind)
            return Failure(DiagnosticCodes.EdgeInvalid, $"The body '{operand.Handle.Id}' is a mesh body of an STL file: it has triangles, and no face or edge with a name.");
        if (operand.Fault is { } broken)
            return Failure(DiagnosticCodes.GeomBodyFaulted, $"The body '{operand.Handle.Id}' has the fault {broken.Code}, so its solid comes from an earlier state and it takes no chamfer.");
        var (local, reason) = KernelProjection.OfRecord(document, operand, local: true);
        if (local is null)
            return Failure(DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body '{operand.Handle.Id}': {reason}");

        var (edges, code, message) = FlatCut.Edges(chamfer, local, KernelProjection.CurvesOf(KernelWalk.Of(document), chamfer.BodyId).ContainsKey);
        if (edges is null)
            return Failure(code!, message!);

        if (backend.TryGet<IExtrudeOps>() is not { } extrude || backend.TryGet<IBooleanOps>() is not { } boolean)
            return Failure(DiagnosticCodes.GeomCapMissing, "Active backend does not implement IExtrudeOps and IBooleanOps; cannot make a chamfer.");

        // The law leaves a part of each face, so the result has a volume.
        var result = KernelProjection.Boolean(document.DocumentId, chamfer, local, FlatCut.Tool(chamfer, edges))!;
        var handle = new BodyHandle(chamfer.CommandId);
        try
        {
            FlatCut.Run(extrude, boolean, operand.GeometryKey, handle.Id, edges, chamfer.Size);
        }
        catch (Exception ex)
        {
            // The inputs and the capabilities are checked above, so a throw here is a fault of the backend.
            return Failure(DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to make the chamfer: {ex.Message}");
        }

        // Item 7: the result takes the name, the visibility, the placement and the role of the body, as a Hole does.
        var (datums, warnings) = Sketch.FaceGone.After(document, operand, handle.Id, result);
        return Task.FromResult(CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["bodyId"] = handle.Id }),
            diagnostics: warnings,
            createdBodies: [new BodyRecord(handle, "Solid", operand.Name, operand.Visible, Placement: operand.Placement, Role: operand.Role)],
            consumedBodies: [new BodyHandle(chamfer.BodyId)],
            changedDatums: datums));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
