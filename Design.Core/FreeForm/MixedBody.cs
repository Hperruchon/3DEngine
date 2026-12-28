using System.Globalization;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Core.Features;
using Design.Core.ShapeSteps;

namespace Design.Core.FreeForm;

/// <summary>The solid of a body with a free base after its exact steps, made and checked. The commands, the edits and the queries use the same function.</summary>
/// <param name="Fault">The reason why the body is refused. The key then holds no solid.</param>
internal sealed record MixedBody(MixedShape? Shape, IReadOnlyList<ZoneState> Zones, string? Fault)
{
    /// <summary>Makes the solid of the body under the key and checks each exact zone on the real mesh.</summary>
    public static MixedBody Make(IGeometryBackend backend, KernelWalk walk, Guid end, Guid key, CancellationToken ct,
        (Guid Step, double Thickness)? tried = null)
    {
        var (shape, fault) = MixedShape.Of(walk, end, ct, tried);
        if (shape is null)
            return new MixedBody(null, [], fault);
        IReadOnlyList<ZoneState>? zones = null;
        try
        {
            (var sources, fault) = shape.Build(backend, key);
            if (sources is not null)
                (zones, fault) = ZoneCheck.Of(shape, backend.TryGet<IProvenanceOps>()!.Trace(new BodyHandle(key)), sources);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            fault = $"the geometry backend failed: {ex.Message}";
        }

        if (zones is null)
            backend.Release(new BodyHandle(key));
        return new MixedBody(shape, zones ?? [], zones is null ? fault ?? "the zones have no answer" : null);
    }

    /// <summary>A warning for each zone whose original faces stay only in part.</summary>
    public IEnumerable<Diagnostic> Warnings(Guid body)
        => Zones.Where(state => state.Verdict != Design.Values.Verdict.Good).Select(state => new Diagnostic(
            Severity.Warning,
            DiagnosticCodes.FreeFaceGone,
            state.Depth is { } depth
                ? $"The free form takes a part of the faces of the step {state.Zone.Name}. Its useful depth is now {depth.ToString("0.###", CultureInfo.InvariantCulture)} mm. Give the depth that you need."
                : $"The free form takes a part of the faces of the step {state.Zone.Name}, and no useful depth can be given.",
            Data: new Dictionary<string, object?> { ["bodyId"] = body, ["stepId"] = state.Zone.Step }));

    /// <summary>Runs a new step on a free body: the result, or the refusal.</summary>
    public static (MixedBody? Made, CommandHandlerResult? Failure) Step(Command command, Document document, IGeometryBackend backend, BodyRecord body, CancellationToken ct)
    {
        if (body.OwnFault() is { } own)
            return (null, CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.GeomBodyFaulted,
                $"The body '{body.Handle.Id}' has the fault {own.Code}, so its solid comes from an earlier state and it takes no step.")));
        var walk = KernelWalk.Of(document);
        var made = Make(backend, walk with { Graph = walk.Graph.With(command) }, command.CommandId, command.CommandId, ct);
        return made.Fault is { } fault
            ? (null, CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.FreeUnsupported, $"The free form does not take this step: {fault}.")))
            : (made, null);
    }
}
