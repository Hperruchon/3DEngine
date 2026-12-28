using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Core.Features;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

/// <summary>The part that FreeBase, UnfreeBase, MoveCagePoints and SetCageCrease share. A cage with no good skin is refused, never kept with a fault.</summary>
internal static class FreeFormEdit
{
    public static CommandHandlerResult Apply(Command command, Document document, IGeometryBackend backend, Guid target, CancellationToken ct)
    {
        var list = FeatureList.Of(document);
        var step = ShapeStepList.Of(list.Creator(target));
        if (step?.FreeEdit(command) is { } edit)
        {
            if (edit.Fault is { } fault)
                return CommandHandlerResult.Failure(fault);
            if (command is KeepMatterCommand { Thickness: > 0 } keep && Later(list, target).All(later => later.CommandId != keep.StepId))
                return PrimitiveSize.Failure(DiagnosticCodes.FreeUnsupported, $"The step '{keep.StepId}' does not work on this free form, so no matter can stay around it.");
        }
        else if (command is FreeBaseCommand && step is not null)
        {
            if (!step.CanBeFree)
                return PrimitiveSize.Failure(DiagnosticCodes.FreeUnsupported, "Only a box or a cylinder becomes a free form.");
            var at = target;
            foreach (var later in Later(list, target))
            {
                if (ShapeStepList.Of(later) is not { Operands.Count: > 0 } next || next.Operands[0] != at)
                    return PrimitiveSize.Failure(DiagnosticCodes.FreeUnsupported,
                        $"The step {later.Name} uses this base, and it cannot use a free form. Only cuts, holes and unions of the base itself follow a free form.");
                at = later.CommandId;
            }
        }
        return PrimitiveSize.Apply(command, document, backend, target, "base of a free form", "featureId", PrimitiveSize.Feature,
            sized => sized is FreedBase free ? free.Skin(ct).Fault : null, keepsNoFault: true);
    }

    /// <summary>The steps that work on the body of a step, one after the other.</summary>
    private static IEnumerable<Command> Later(FeatureList list, Guid target)
    {
        for (var at = target; list.Consumer(at) is { } later; at = later.CommandId)
            yield return later;
    }
}
