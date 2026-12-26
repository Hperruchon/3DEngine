using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Kernel;

namespace Design.Core.Commands;

// ADR-0315 (row B5.12, TASK-0693): the part that AddTongue and CutTongueGroove share: the refusals of the body, the call of the backend and the new
// body, with the name, the visibility, the placement and the role of the old one.
internal static class TongueHandler
{
    public static ErrorDetail? Refusal(Document document, Guid bodyId)
    {
        var body = document.Bodies.FirstOrDefault(body => body.Handle.Id == bodyId);
        if (body is null)
            return new(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{bodyId}' exists in the Document.");
        if (!body.HasExactSolid())
            return new(DiagnosticCodes.TongueInvalid, $"The body '{bodyId}' is a mesh body of an STL file: it has triangles, and no face or edge with a name.");
        return body.OwnFault() is { } broken
            ? new(DiagnosticCodes.GeomBodyFaulted, $"The body '{bodyId}' has the fault {broken.Code}, so its solid comes from an earlier state and it takes no tongue and no groove.")
            : null;
    }

    public static Task<CommandHandlerResult> Apply(
        Command command, Guid bodyId, IReadOnlyList<KernelSolid>? blocks, bool cut, (string? Code, string? Message) refusal, Document document, IGeometryBackend backend)
    {
        if (blocks is null)
            return Failure(refusal.Code!, refusal.Message!);
        var (calls, missing) = TongueBlock.Calls(backend, blocks, cut);
        if (calls is null)
            return Failure(DiagnosticCodes.GeomCapMissing, $"Cannot apply {command.Name}: {missing}.");
        var operand = document.Bodies.First(body => body.Handle.Id == bodyId);
        var handle = new BodyHandle(command.CommandId);
        var (result, reason) = ShapeStepList.Of(command)!.Solid(KernelWalk.Of(document), handle.Id);
        if (result is null)
            return Failure(DiagnosticCodes.GeomFacesFailed, reason!);
        try
        {
            calls(operand.GeometryKey, handle.Id);
        }
        catch (Exception ex)
        {
            // The inputs and the capabilities are checked above, so a throw here is a fault of the backend.
            return Failure(DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to apply {command.Name}: {ex.Message}");
        }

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
