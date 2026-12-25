using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Core.Features;
using Design.Core.Sketch;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0245 items 2 to 5 (phase P12, TASK-0558): the part that SetBoxSize and SetCylinderSize share. The handler of each
// command checks its numbers, and this class checks the identifiers and runs the rebuild. A rebuild that fails gives the
// body a fault and never refuses the command, as for SetExtrudeDistance (ADR-0049 item 5).
internal static class PrimitiveSize
{
    // Item 2: the refusals of an identifier, then the rebuild of item 3. The step of the target gives its creator with
    // the new size, or null when the command does not change that kind of step.
    public static CommandHandlerResult Apply(
        Command command, Document document, IGeometryBackend backend, Guid target, string kind, string output)
    {
        var list = FeatureList.Of(document);

        // The rule of SketchResults.InUse for a command that creates no item: the rebuild takes the identifier of the
        // command for its keys, so a command sent again would reuse them (finding E95).
        if (!SketchResults.ApplyingEntry.Value && list.Holds(command.CommandId))
            return Failure(
                DiagnosticCodes.FeatureSizeIdInUse,
                $"The log holds a command with the id '{command.CommandId}', and the rebuild of an edit takes the id of its command.");

        // A box or a cylinder in effect, live or consumed.
        if (list.Creator(target) is not { } creator || ShapeStepList.Of(creator)?.Resized(command) is not { } sized)
            return Failure(DiagnosticCodes.FeatureSizeNotFound, $"No {kind} in effect has the id '{target}'.");

        // Item 3: each extrude keeps its sketch and its distance in effect; only the box or the cylinder changes.
        Regeneration.ExtrudeInput Live(ExtrudeCommand extrude)
            => new(extrude.SketchId, document.Sketches.FirstOrDefault(sketch => sketch.Id == extrude.SketchId), list.Distance(extrude));
        var outcome = Regeneration.Run(document, backend, new Regeneration.Edit(
            command.CommandId,
            _ => false,
            Live,
            Live,
            Live,
            id => SketchModel.Find(document, id),
            DiagnosticCodes.FeatureSizeRebuildFailed,
            DiagnosticCodes.FeatureSizeRebuildFailed)
        {
            Primitive = sized,
        });
        return CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { [output] = target }),
            diagnostics: outcome.Diagnostics,
            changedBodies: outcome.Bodies,
            changedSketches: outcome.Sketches,
            changedDatums: outcome.Datums);
    }

    // Item 2: a size is a finite number greater than zero, as CreateBox and CreateCylinder require.
    public static bool Valid(double size) => double.IsFinite(size) && size > 0;

    public static CommandHandlerResult Failure(string code, string message)
        => CommandHandlerResult.Failure(new ErrorDetail(code, message));
}
