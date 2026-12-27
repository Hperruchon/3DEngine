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
        }
        else if (command is FreeBaseCommand && step is not null)
        {
            if (!step.CanBeFree)
                return PrimitiveSize.Failure(DiagnosticCodes.FreeUnsupported, "Only a box or a cylinder becomes a free form.");
            if (list.Consumer(target) is { } later)
                return PrimitiveSize.Failure(DiagnosticCodes.FreeUnsupported,
                    $"The step {later.Name} already works on this base. Make the base free before its rounds, holes and other steps.");
        }
        return PrimitiveSize.Apply(command, document, backend, target, "base of a free form", "featureId", PrimitiveSize.Feature,
            sized => sized is FreedBase free ? free.Skin(ct).Fault : null);
    }
}
