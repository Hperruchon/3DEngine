using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

public sealed class SubtractCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "Subtract";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["minuendBodyId"] = new("guid", Required: true),
            ["subtrahendBodyId"] = new("guid", Required: true),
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
        var typed = (SubtractCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["minuendBodyId"] = typed.MinuendBodyId,
            ["subtrahendBodyId"] = typed.SubtrahendBodyId,
        };
    }

    public Command Create(CommandInput input) => new SubtractCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        MinuendBodyId = (Guid)input.Parameters["minuendBodyId"]!,
        SubtrahendBodyId = (Guid)input.Parameters["subtrahendBodyId"]!,
    };

    public Task<CommandHandlerResult> Handle(
        Command command,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
    {
        var subtract = (SubtractCommand)command;

        // 1. Both operands must be live in the Document projection (backend-independent,
        // mirrors GetBoundingBox). Precedes the capability check so a bad reference is
        // reported the same way on any backend. A consumed body is not live
        // (ADR-0021 item 4).
        var minuend = document.Bodies.FirstOrDefault(b => b.Handle.Id == subtract.MinuendBodyId);
        if (minuend is null)
        {
            return Task.FromResult(CommandHandlerResult.Failure(
                new ErrorDetail(
                    DiagnosticCodes.GeomBodyNotFound,
                    $"No body with id '{subtract.MinuendBodyId}' exists in the Document.")));
        }
        var subtrahend = document.Bodies.FirstOrDefault(b => b.Handle.Id == subtract.SubtrahendBodyId);
        if (subtrahend is null)
        {
            return Task.FromResult(CommandHandlerResult.Failure(
                new ErrorDetail(
                    DiagnosticCodes.GeomBodyNotFound,
                    $"No body with id '{subtract.SubtrahendBodyId}' exists in the Document.")));
        }

        // ADR-0083 item 4 (TASK-0258): a mesh body is no operand of a cut, as the body or as the tool.
        // A free form takes a cut as its first body only: the cut keeps its exact faces (TASK-1760).
        var free = minuend.Kind == ExactSolid.FreeKind;
        if (new[] { minuend, subtrahend }.FirstOrDefault(body => !body.HasExactSolid() && !(free && body == minuend)) is { } meshBody)
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.MeshUnsupported, $"The body '{meshBody.Handle.Id}' is {meshBody.MeshName()}, which takes no part in a cut (ADR-0083 item 4).")));

        // A subtract consumes both operands, and ADR-0021 item 2 permits a handle one
        // time in the consumed list. A body minus itself is therefore refused before
        // the backend, and the body stays live (TASK-0037).
        if (subtract.MinuendBodyId == subtract.SubtrahendBodyId)
        {
            return Task.FromResult(CommandHandlerResult.Failure(
                new ErrorDetail(
                    DiagnosticCodes.GeomInvalidParam,
                    $"The minuend and the subtrahend are the same body '{subtract.MinuendBodyId}'. Give two different bodies.")));
        }

        // ADR-0236 item 2 (phase P0.220, TASK-0549, the answer Q1 A of 2026-12-13): the follow of the joints must not give the
        // result two parent joints or close a loop, so such a step is refused before the backend, on each backend.
        if (JointFollow.Conflict(document, subtract.MinuendBodyId, subtract.SubtrahendBodyId) is { } conflict)
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.JointFollowConflict, JointFollow.Refusal(document, conflict, "subtract", subtract.MinuendBodyId, subtract.SubtrahendBodyId))));

        // 2. Backend must support booleans (the managed stub does not).
        var boolean = backend.TryGet<IBooleanOps>();
        if (boolean is null)
        {
            return Task.FromResult(CommandHandlerResult.Failure(
                new ErrorDetail(
                    DiagnosticCodes.GeomCapMissing,
                    "Active backend does not implement IBooleanOps; cannot subtract bodies.")));
        }

        // 3. Run the op. New body handle is deterministic from CommandId (ADR-0012 §4).
        // The commit consumes both operands (ADR-0021 item 3). The backend keeps
        // their geometry until the session ends (ADR-0021, "Consequences").
        var handle = new BodyHandle(subtract.CommandId);
        var (mixed, refused) = free ? FreeForm.MixedBody.Step(subtract, document, backend, minuend, ct) : default;
        if (refused is not null)
            return Task.FromResult(refused);
        try
        {
            if (!free)
                boolean.Subtract(
                handle,
                // ADR-0037 item 2: the solids of the bodies, under their geometry keys. ADR-0191 item 6 (TASK-0474): the result is
                // in the frame of the minuend, so the subtrahend goes into that frame.
                new BodyHandle(minuend.GeometryKey),
                new BodyHandle(Placements.SecondOperand(backend, handle.Id, minuend, subtrahend)));
        }
        catch (Exception ex)
        {
            // Operands and capability are validated above, so a throw here is a
            // backend/native fault or a degenerate (empty) result, surfaced
            // structurally rather than crashing.
            return Task.FromResult(CommandHandlerResult.Failure(
                new ErrorDetail(
                    DiagnosticCodes.GeomNativeOp,
                    $"Geometry backend failed to subtract the bodies: {ex.Message}")));
        }

        var outputs = new Outputs(new Dictionary<string, object?>
        {
            ["bodyId"] = handle.Id,
        });

        var (datums, warnings) = GoneFaces(document, subtract, minuend, subtrahend, handle.Id);
        return Task.FromResult(CommandHandlerResult.Success(
            outputs,
            diagnostics: [.. warnings, .. mixed?.Warnings(handle.Id) ?? []],
            // The result takes the name and the visibility of the minuend (ADR-0028 item 5), and its placement (ADR-0191 item 6).
            createdBodies: new[] { new BodyRecord(handle, free ? ExactSolid.FreeKind : "Solid", minuend.Name, minuend.Visible, Placement: minuend.Placement, Role: minuend.Role) /* ADR-0197 item 2 */ },
            consumedBodies: new[] { new BodyHandle(subtract.MinuendBodyId), new BodyHandle(subtract.SubtrahendBodyId) },
            changedDatums: datums));
    }

    // ADR-0059 item 3 (phase K4c, TASK-0185): a datum on a face of either operand that the cut removes gets a fault. The
    // owned kernel subtracts the kept solids of the two operands, and a datum whose chain ends at an operand is checked
    // against the names of the result. When the kernel cannot build an operand or the result, no datum has a check.
    // TASK-0454 (phase P0.184): the projection keeps the result under the step, so a later read of the solid of the body does
    // not subtract the two solids again (ADR-0059 item 2).
    private static (IReadOnlyList<Design.Contracts.Sketch.DatumRecord> Datums, IReadOnlyList<Diagnostic> Warnings) GoneFaces(
        Document document, SubtractCommand subtract, BodyRecord minuend, BodyRecord subtrahend, Guid body)
    {
        if (Features.KernelProjection.Operands(document, minuend, subtrahend) is not ({ } a, { } b)
            || Features.KernelProjection.Boolean(document.DocumentId, subtract, a, b) is not { } result)
            return ([], []);

        var graph = Sketch.FeatureGraph.Of(document);
        var tags = Features.KernelProjection.Tags(result);
        var changed = new List<Design.Contracts.Sketch.DatumRecord>();
        var warnings = new List<Diagnostic>();
        foreach (var datum in document.Datums.OrderBy(datum => graph.Order(datum.Id)))
        {
            var end = Features.KernelProjection.End(graph, datum.Reference.FeatureId).End;
            if (datum.Fault is not null || (end != minuend.Handle.Id && end != subtrahend.Handle.Id) || Sketch.FaceGone.Holds(tags, datum.Reference))
                continue;
            // The fault names the body of the result, which has the identifier of the command.
            var fault = Sketch.FaceGone.Fault(datum, body);
            changed.Add(datum with { Fault = fault });
            warnings.Add(Sketch.FaceGone.Warning(datum, fault));
        }

        return (changed, warnings);
    }
}
