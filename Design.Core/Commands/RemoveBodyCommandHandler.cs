using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Features;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0246 items 1, 2 and 4 (phase P25, TASK-0559): the removal of a live body. The body goes, and each dependant stays and
// becomes unresolved. A joint, a group and a requirement read the bodies that are live, so they need no new record. A datum on a
// face of the body keeps its last plane, and a reference of a sketch to the body keeps its last points; each gets the fault of a
// reference that does not resolve, with the warning of ADR-0051 item 6 and ADR-0052 item 8. No other body changes.
public sealed class RemoveBodyCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveBody";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["bodyId"] = ((RemoveBodyCommand)command).BodyId };

    // Per ADR-0016.
    public Command Create(CommandInput input) => new RemoveBodyCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var remove = (RemoveBodyCommand)command;

        // Item 2: only a live body goes. A consumed body is not live (ADR-0021 item 4).
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == remove.BodyId) is not { } body)
            return Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.GeomBodyNotFound,
                $"No live body has the id '{remove.BodyId}'. RemoveBody removes a live body (ADR-0246 item 2).")));

        var chain = Dependants.Chain(FeatureList.Of(document), body.Handle.Id);
        var warnings = new List<Diagnostic>();

        // Item 4: each datum on a face of the chain keeps its plane and gets the fault, as DatumResolver.Rebuild gives it.
        var datums = new List<DatumRecord>();
        foreach (var datum in document.Datums.Where(datum => chain.Contains(datum.Reference.FeatureId)).OrderBy(datum => datum.Id))
        {
            var fault = new DatumFault(
                DiagnosticCodes.DatumReferenceFailed,
                $"The datum '{datum.Id}' keeps its last plane: {Dependants.RemovedReason(body.Handle.Id, datum.Reference.FeatureId)}");
            if (datum.Fault == fault)
                continue;
            datums.Add(datum with { Fault = fault });
            warnings.Add(new Diagnostic(Severity.Warning, fault.Code, fault.Message, Data: new Dictionary<string, object?> { ["datumId"] = datum.Id }));
        }

        // Item 4: each reference of a sketch to an edge or a vertex of the chain keeps its points and gets the fault.
        var sketches = new List<SketchRecord>();
        foreach (var sketch in document.Sketches.OrderBy(sketch => sketch.Id))
        {
            var changed = false;
            var references = sketch.References.Select(reference =>
            {
                if (!chain.Contains(reference.Target.FeatureId))
                    return reference;
                var fault = new DatumFault(
                    DiagnosticCodes.SketchReferenceFailed,
                    $"The reference '{reference.Id}' of the sketch '{sketch.Id}' keeps its last points: {Dependants.RemovedReason(body.Handle.Id, reference.Target.FeatureId)}");
                if (reference.Fault == fault)
                    return reference;
                changed = true;
                warnings.Add(new Diagnostic(Severity.Warning, fault.Code, fault.Message,
                    Data: new Dictionary<string, object?> { ["sketchId"] = sketch.Id, ["referenceId"] = reference.Id }));
                return reference with { Fault = fault };
            }).ToList();
            if (changed)
                sketches.Add(sketch with { References = references });
        }

        var outputs = new Outputs(new Dictionary<string, object?> { ["bodyId"] = body.Handle.Id });
        return Task.FromResult(FasteningResults.Warned(CommandHandlerResult.Success(
            outputs,
            diagnostics: warnings,
            consumedBodies: [body.Handle],
            changedSketches: sketches,
            changedDatums: datums), document, fixing => GroupResults.Identity(body) is var id && (fixing.HeadBodyId == id || fixing.HoldBodyId == id)));
    }
}
