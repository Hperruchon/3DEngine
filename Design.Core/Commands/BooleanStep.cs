using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Kernel;

namespace Design.Core.Commands;

// ADR-0181 item 2 (phase K16, TASK-0433): the steps of SubtractCommandHandler, in the same order and with the same codes,
// for the union and the intersection. Subtract keeps its own handler. The verb names the operation in each message.
internal static class BooleanStep
{
    // The two operands of a union or an intersection, as a command gives them.
    public readonly record struct Operands(Guid CommandId, Guid First, Guid Second);

    public static Task<CommandHandlerResult> Handle(
        Document document,
        IGeometryBackend backend,
        Operands operands,
        string verb,
        Action<IBooleanOps, BodyHandle, BodyHandle, BodyHandle> backendStep,
        Command step,
        bool addsMatter,
        CancellationToken ct)
    {
        // 1. Both operands must be live in the Document projection, before the capability check, so a bad reference has
        // the same code on each backend. A consumed body is not live (ADR-0021 item 4).
        var first = document.Bodies.FirstOrDefault(b => b.Handle.Id == operands.First);
        if (first is null)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{operands.First}' exists in the Document.");
        var second = document.Bodies.FirstOrDefault(b => b.Handle.Id == operands.Second);
        if (second is null)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{operands.Second}' exists in the Document.");

        // ADR-0181 item 2: a mesh body of an STL file takes no part in a boolean, as it takes no part in a cut.
        // A free form takes a union as its first body only: the added matter keeps its exact faces (TASK-1760).
        var free = addsMatter && first.Kind == ExactSolid.FreeKind;
        if (new[] { first, second }.FirstOrDefault(body => !body.HasExactSolid() && !(free && body == first)) is { } meshBody)
            return Failure(DiagnosticCodes.MeshUnsupported, $"The body '{meshBody.Handle.Id}' is {meshBody.MeshName()}, which takes no part in a boolean (ADR-0181 item 2).");

        // The command consumes both operands, and ADR-0021 item 2 permits a handle one time in the consumed list, so a body
        // with itself is refused before the backend, and the body stays live.
        if (operands.First == operands.Second)
            return Failure(DiagnosticCodes.GeomInvalidParam, $"The first and the second body are the same body '{operands.First}'. Give two different bodies.");

        // ADR-0236 item 2 (phase P0.220, TASK-0549, the answer Q1 A of 2026-12-13): the follow of the joints must not give the
        // result two parent joints or close a loop, so such a step is refused before the backend, on each backend.
        if (JointFollow.Conflict(document, operands.First, operands.Second) is { } conflict)
            return Failure(DiagnosticCodes.JointFollowConflict, JointFollow.Refusal(document, conflict, verb, operands.First, operands.Second));

        // 2. The backend must support booleans (the managed backend does not).
        var boolean = backend.TryGet<IBooleanOps>();
        if (boolean is null)
            return Failure(DiagnosticCodes.GeomCapMissing, $"Active backend does not implement IBooleanOps; cannot {verb} bodies.");

        // 3. ADR-0181 item 3: the exact result of the owned kernel. When the kernel holds both operands and the result has no
        // volume, the two bodies share no volume, and the command is refused before the backend. Manifold gives a flat solid
        // of no volume for two bodies that touch on a face, so its own check of an empty result is not enough. A body that
        // the kernel cannot build leaves the check to the backend. TASK-0454 (phase P0.184): the projection keeps the result
        // under the step, so a later read of the solid of the body does not make the boolean again (ADR-0059 item 2).
        // ADR-0191 item 6 (TASK-0474): the result is in the frame of the first body, so the second goes into that frame.
        var (a, b) = Features.KernelProjection.Operands(document, first, second);
        var exact = a is not null && b is not null ? Features.KernelProjection.Boolean(document.DocumentId, step, a, b) : null;
        if (a is not null && b is not null && exact is null)
            return Failure(DiagnosticCodes.GeomNativeOp, $"The bodies '{operands.First}' and '{operands.Second}' share no volume, so the owned kernel gives no solid to {verb}.");

        // 4. The new handle comes from the CommandId (ADR-0012 §4), and the solids of the operands from their geometry keys
        // (ADR-0037 item 2). The commit consumes both operands (ADR-0021 item 3).
        var handle = new BodyHandle(operands.CommandId);
        var (mixed, refused) = free ? FreeForm.MixedBody.Step(step, document, backend, first, ct) : default;
        if (refused is not null)
            return Task.FromResult(refused);
        try
        {
            if (!free)
                backendStep(boolean, handle, new BodyHandle(first.GeometryKey), new BodyHandle(Placements.SecondOperand(backend, handle.Id, first, second)));
        }
        catch (Exception ex)
        {
            // The operands and the capability are valid, so a throw is a fault of the backend or an empty result.
            return Failure(DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to {verb} the bodies: {ex.Message}");
        }

        var outputs = new Outputs(new Dictionary<string, object?> { ["bodyId"] = handle.Id });
        var (datums, warnings) = exact is null ? ([], []) : GoneFaces(document, first, second, handle.Id, exact);
        return Task.FromResult(CommandHandlerResult.Success(
            outputs,
            diagnostics: [.. warnings, .. mixed?.Warnings(handle.Id) ?? []],
            // ADR-0181 item 2: the result takes the name and the visibility of the first body, as a cut takes those of the
            // minuend (ADR-0028 item 5).
            // ADR-0191 item 6: and the placement of the first body.
            createdBodies: new[] { new BodyRecord(handle, free ? ExactSolid.FreeKind : "Solid", first.Name, first.Visible, Placement: first.Placement, Role: first.Role) /* ADR-0197 item 2 */ },
            consumedBodies: new[] { new BodyHandle(operands.First), new BodyHandle(operands.Second) },
            changedDatums: datums));
    }

    // ADR-0181 item 6: a datum on a face of either operand that the boolean removes gets a fault, as after a Subtract
    // (ADR-0059 item 3). When the kernel cannot build an operand or the result, no datum has a check.
    private static (IReadOnlyList<Design.Contracts.Sketch.DatumRecord> Datums, IReadOnlyList<Diagnostic> Warnings) GoneFaces(
        Document document, BodyRecord first, BodyRecord second, Guid body, KernelSolid result)
    {
        var graph = Sketch.FeatureGraph.Of(document);
        var tags = Features.KernelProjection.Tags(result);
        var changed = new List<Design.Contracts.Sketch.DatumRecord>();
        var warnings = new List<Diagnostic>();
        foreach (var datum in document.Datums.OrderBy(datum => graph.Order(datum.Id)))
        {
            var end = Features.KernelProjection.End(graph, datum.Reference.FeatureId).End;
            if (datum.Fault is not null || (end != first.Handle.Id && end != second.Handle.Id) || Sketch.FaceGone.Holds(tags, datum.Reference))
                continue;
            var fault = Sketch.FaceGone.Fault(datum, body);
            changed.Add(datum with { Fault = fault });
            warnings.Add(Sketch.FaceGone.Warning(datum, fault));
        }

        return (changed, warnings);
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}
