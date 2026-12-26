using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0315 item 7, finding E308 (TASK-1704): the part of a step after its later cuts, moves and unions. Map takes a point of the frame of that step
// to the frame of the last body. Unjudged holds the first later step that this walk cannot follow and each
// joined mirror with a change after it. It is empty when the part is judged to its end.
internal sealed record PartEnd(Guid Body, KernelProjection.Placement Map, IReadOnlyList<Command> Unjudged)
{
    public static PartEnd Of(FeatureGraph graph, Command step)
    {
        var end = new PartEnd(step.CommandId, KernelProjection.Placement.At(step), []);
        Command? copy = null;
        // The removal of the body leaves no wall to judge.
        while (graph.Consumer(end.Body) is { } next && next is not RemoveBodyCommand)
        {
            if (After(graph, end, next) is not { } map)
                return end with { Unjudged = [.. end.Unjudged, next] };
            var chain = ShapeStepList.Of(next);
            // A joined mirror makes a second wall. It is the image of the first one until a later step changes one of them.
            end = new(next.CommandId, map, copy is not null && chain is { Chain: ChainPart.Cuts } ? [.. end.Unjudged, copy] : end.Unjudged);
            copy = chain is JoinedMirrorStep ? next : copy;
        }

        return end;
    }

    // The solid at the end, back in the frame of the step, or the reason why the kernel cannot build it. The way back is exact.
    public (KernelSolid? Solid, string? Why) Solid(KernelWalk walk)
    {
        var (solid, why) = KernelProjection.Solid(walk, Body);
        if (solid is null)
            return (null, why);
        var (x, y, z) = (Map.Y.Cross(Map.Z), Map.Z.Cross(Map.X), Map.X.Cross(Map.Y));
        var scale = Rational.One / Map.X.Dot(x);
        return (solid.Translate(-Map.Offset).Rotate(new Vector3R(x.X, y.X, z.X) * scale, new Vector3R(x.Y, y.Y, z.Y) * scale, new Vector3R(x.Z, y.Z, z.Z) * scale), null);
    }

    // The place of a point of the frame of the step, where the part is now.
    public string Place(FeatureGraph graph, Vector3R point) => TonguePlace.Text(graph.Placement(Body), Map.Point(point));

    // A cut and the first body of a union keep the frame. The second body of a union goes into the frame of the first. A body that cuts another one is
    // no part of the result.
    private static KernelProjection.Placement? After(FeatureGraph graph, PartEnd end, Command next)
        => ShapeStepList.Of(next) switch
        {
            { Chain: ChainPart.Moves } move => move.Moved(graph, end.Map),
            { Chain: ChainPart.Cuts } step when step.Operands[0] == end.Body => end.Map,
            { Chain: ChainPart.Cuts } step when next is UnionCommand or IntersectCommand => KernelProjection.Compose(end.Map, KernelProjection.AtStep(graph, end.Body, step)),
            _ => null,
        };
}
