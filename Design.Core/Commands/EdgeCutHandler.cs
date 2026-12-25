using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Core.Features;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0301 and ADR-0304: the apply of a ChamferEdges and of a RoundEdges. It reads the edges and their law in the owned kernel (SquareEdge), and it
// cuts one prism for each edge from the body, in the backend and in the kernel (EdgeStep). The two commands differ in the section of the cut only.
internal static class EdgeCutHandler
{
    // Size is the length of the command, and the two words are its name and the name of the cut in the messages.
    public static Task<CommandHandlerResult> Handle(
        Command command, Guid bodyId, string text, (double Value, string Name) size, Func<double, CutSection> sectionOf, string noun, Document document, IGeometryBackend backend)
    {
        if (!(double.IsFinite(size.Value) && size.Value >= CutSection.LeastSize))
            return Failure(DiagnosticCodes.GeomInvalidParam, $"{command.Name} requires a {size.Name} that is finite and at least 0.001 mm.");
        if (EdgeName.Read(text).Fault is { } fault)
            return Failure(DiagnosticCodes.GeomInvalidParam, fault);

        var operand = document.Bodies.FirstOrDefault(body => body.Handle.Id == bodyId);
        if (operand is null)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{bodyId}' exists in the Document.");
        if (operand.Kind == ImportStlCommandHandler.MeshKind)
            return Failure(DiagnosticCodes.EdgeInvalid, $"The body '{operand.Handle.Id}' is a mesh body of an STL file: it has triangles, and no face or edge with a name.");
        if (operand.OwnFault() is { } broken)
            return Failure(DiagnosticCodes.GeomBodyFaulted, $"The body '{operand.Handle.Id}' has the fault {broken.Code}, so its solid comes from an earlier state and it takes no {noun}.");
        var (local, reason) = KernelProjection.OfRecord(document, operand, local: true);
        if (local is null)
            return Failure(DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body '{operand.Handle.Id}': {reason}");

        var section = sectionOf(size.Value);
        var (edges, code, message) = EdgeCut.Edges(text, section, local, EdgeCut.Curved(KernelWalk.Of(document), bodyId));
        if (edges is null)
            return Failure(code!, message!);

        if (backend.TryGet<IExtrudeOps>() is not { } extrude || backend.TryGet<IBooleanOps>() is not { } boolean)
            return Failure(DiagnosticCodes.GeomCapMissing, $"Active backend does not implement IExtrudeOps and IBooleanOps; cannot make a {noun}.");

        // The law leaves a part of each face, so the result has a volume.
        var result = KernelProjection.Boolean(document.DocumentId, command, local, EdgeCut.Tool(command.CommandId, edges, section))!;
        var handle = new BodyHandle(command.CommandId);
        try
        {
            EdgeCut.Run(extrude, boolean, operand.GeometryKey, handle.Id, edges, section);
        }
        catch (Exception ex)
        {
            // The inputs and the capabilities are checked above, so a throw here is a fault of the backend.
            return Failure(DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to make the {noun}: {ex.Message}");
        }

        // ADR-0301 item 7: the result takes the name, the visibility, the placement and the role of the body, as a Hole does.
        var (datums, warnings) = Sketch.FaceGone.After(document, operand, handle.Id, result);
        return Task.FromResult(CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["bodyId"] = handle.Id }),
            diagnostics: warnings,
            createdBodies: [new BodyRecord(handle, "Solid", operand.Name, operand.Visible, Placement: operand.Placement, Role: operand.Role)],
            consumedBodies: [new BodyHandle(bodyId)],
            changedDatums: datums));
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
