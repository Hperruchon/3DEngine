using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Core.Features;
using Design.Core.Sketch;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0245 items 2 to 5 (phase P12, TASK-0558): the part that SetBoxSize, SetCylinderSize, SetConeSize, SetSphereSize, SetRepeat, SetHollow and the edits of ADR-0609 share. The handler of each
// command checks its numbers, and this class checks the identifiers and runs the rebuild. A rebuild that fails gives the
// body a fault and never refuses the command, as for SetExtrudeDistance (ADR-0049 item 5).
internal static class PrimitiveSize
{
    public sealed record Codes(string InUse, string NotFound, string RebuildFailed);

    private static readonly Codes Size = new(DiagnosticCodes.FeatureSizeIdInUse, DiagnosticCodes.FeatureSizeNotFound, DiagnosticCodes.FeatureSizeRebuildFailed);

    // ADR-0609 item 5: the codes of an edit of a step that is not a box or a cylinder. SetExtrudeDistance gives them too.
    public static readonly Codes Feature = new(DiagnosticCodes.FeatureIdInUse, DiagnosticCodes.FeatureNotFound, DiagnosticCodes.FeatureRebuildFailed);

    // Item 2: the refusals of an identifier, then the rebuild of item 3. The step of the target gives its creator with
    // the new size, or null when the command does not change that kind of step.
    public static CommandHandlerResult Apply(
        Command command, Document document, IGeometryBackend backend, Guid target, string kind, string output, Codes? codes = null,
        Func<Command, ErrorDetail?>? fault = null, bool keepsNoFault = false)
    {
        codes ??= Size;
        var list = FeatureList.Of(document);

        // The rule of SketchResults.InUse for a command that creates no item: the rebuild takes the identifier of the
        // command for its keys, so a command sent again would reuse them (finding E95).
        if (!SketchResults.ApplyingEntry.Value && list.Holds(command.CommandId))
            return Failure(
                codes.InUse,
                $"The log holds a command with the id '{command.CommandId}', and the rebuild of an edit takes the id of its command.");

        // A step in effect, live or consumed, that the command changes.
        if (list.Creator(target) is not { } creator || ShapeStepList.Of(creator)?.Edited(command) is not { } sized)
            return Failure(codes.NotFound, $"No {kind} in effect has the id '{target}'.");
        if (fault?.Invoke(sized) is { } bad)
            return CommandHandlerResult.Failure(bad);

        // Item 3: each extrude keeps its sketch and its distance in effect; only the step of the target changes.
        Regeneration.ExtrudeInput Live(ExtrudeCommand extrude)
            => new(extrude.SketchId, document.Sketches.FirstOrDefault(sketch => sketch.Id == extrude.SketchId), list.Distance(extrude));
        var outcome = Regeneration.Run(document, backend, new Regeneration.Edit(
            command.CommandId,
            _ => false,
            Live,
            Live,
            Live,
            id => SketchModel.Find(document, id),
            codes.RebuildFailed,
            codes.RebuildFailed)
        {
            Primitive = sized,
        });
        if (outcome.Refusal is { } refusal)
            return CommandHandlerResult.Failure(refusal);
        // TASK-1760: a pull that spoils an exact step is refused; a new size keeps the last solid with the fault. A log that holds one opens.
        if (keepsNoFault && !SketchResults.ApplyingEntry.Value
            && outcome.Bodies.FirstOrDefault(body => body.Fault is not null && document.Bodies.Any(old => old.Handle == body.Handle && old.Fault is null)) is { Fault: { } made })
            return Failure(DiagnosticCodes.FreeUnsupported, made.Message);

        // ADR-0246 item 5 (TASK-1650): an edit that only a removed part would show is refused, as a move of this part is. A log that holds one opens.
        if (!SketchResults.ApplyingEntry.Value && outcome.Bodies.Count == 0 && Dependants.Removed(list.Consumer, target) is { } removed)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"The body '{removed}' is removed, so the edit of '{target}' changes no part.");
        return CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { [output] = target }),
            diagnostics: outcome.Diagnostics,
            changedBodies: outcome.Bodies,
            changedSketches: outcome.Sketches,
            changedDatums: outcome.Datums);
    }

    public static CommandHandlerResult Failure(string code, string message)
        => CommandHandlerResult.Failure(new ErrorDetail(code, message));
}
