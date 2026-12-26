using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0299 item 8.6 (row B1.3, TASK-0661): the steps that can hide a part behind the facets of the wall of a hole. The facets are inside the true
// circle, so a part that comes inside this circle can be in the drawn material, and no face of the solid shows it. Two steps can do this: a
// step that joins a part to the body of the hole, and a step that takes a part away from the tool before the tool makes the hole.
internal sealed class HiddenParts(KernelWalk walk)
{
    private static readonly Func<KernelSolid, KernelSolid, KernelSolid?> Join = PlanarBoolean.Union;

    private readonly Dictionary<(Guid Step, Guid Operand), (KernelSolid? Solid, Dictionary<FaceTag, SideCurve> Curves)> _bodies = [];

    // One such step in its own frame: the body that has the wall, and the other one. A null body is a step that this class cannot read.
    internal sealed record Meet(FaceTag Tag, KernelSolid? Own, SideCurve? Wall, KernelSolid? Other, IReadOnlyDictionary<FaceTag, SideCurve> OtherCurves);

    public List<Meet> Of(Guid body, FaceTag tag)
    {
        var meets = new List<Meet>();
        Visit(walk.Graph, body, tag, false, [], meets);
        return meets;
    }

    // Says if the body can have the face as a wall that turns outward, as a tool, and as the wall of a hole. The steps give this and no solid
    // does, so a body with many holes and no such step costs nothing.
    private (bool Tool, bool Hole) Visit(FeatureGraph graph, Guid handle, FaceTag tag, bool frozen, Dictionary<(Guid, bool), (bool, bool)> seen, List<Meet> meets)
        => DeepWalk.Step((this, graph, handle, tag, frozen, seen, meets), static at => at.Item1.Sense(at.graph, at.handle, at.tag, at.frozen, at.seen, at.meets));

    private (bool Tool, bool Hole) Sense(FeatureGraph graph, Guid handle, FaceTag tag, bool frozen, Dictionary<(Guid, bool), (bool, bool)> seen, List<Meet> meets)
    {
        if (graph.Step(handle) is not { } step)
            return default;
        var key = (handle, frozen);
        if (seen.TryGetValue(key, out var known))
            return known;
        // ADR-0609 item 3: a removed step makes no wall and meets no face.
        if (step.Skips is { } same)
            return seen[key] = Visit(graph, same, tag, frozen, seen, meets);
        // A step that takes a tool away makes the wall of a hole. A round (ADR-0304 item 7) and the
        // outside of a hollow around its body (ADR-0607 item 8) turn outward, so their own solid says it.
        // ADR-0617 item 6: a face of the mirrored half has the sense of its face in the body, and the body can hide a part behind it.
        if (step.Command.CommandId == tag.Feature && step.Other(walk) is { } half)
        {
            var made = Made(handle, tag, frozen);
            if (made.Hole)
                meets.Add(frozen ? Unread(tag) : new Meet(tag, half.Solid, half.Curves.GetValueOrDefault(tag), KernelProjection.Solid(walk, step.Operands[0]).Solid, KernelProjection.CurvesOf(walk, step.Operands[0])));
            return seen[key] = made;
        }

        if (step.Command.CommandId == tag.Feature)
            return seen[key] = step.Operands.Count == 0 || step.Removal is { Corners: not null } or { First: not null } ? Made(handle, tag, frozen) : (false, true);

        // MakeIndependent keeps the sizes of its own time, so the present sizes say nothing about a step before it.
        if (step.Freezes)
            (graph, frozen) = (graph.Before(graph.Order(step.Command.CommandId)), true);
        var result = (Tool: false, Hole: false);
        foreach (var operand in step.Source is { } source ? KernelProjection.Source(graph, source) is { } end ? [end] : [] : step.Operands)
        {
            var (tool, hole) = Visit(graph, operand, tag, frozen, seen, meets);
            var turns = step.Turns(operand);
            if (step.Chain == ChainPart.Cuts && (step.Combine == Join || turns ? hole : tool))
                meets.Add(!frozen && step.Operands.Count == 2 ? Read(step, operand, tag)
                    : !frozen && step.Other(walk) is { } other ? new Meet(tag, KernelProjection.Solid(walk, operand).Solid, KernelProjection.CurvesOf(walk, operand).GetValueOrDefault(tag), other.Solid, other.Curves)
                    : Unread(tag));
            result = turns ? (result.Tool || hole, result.Hole || tool) : (result.Tool || tool, result.Hole || hole);
        }

        return seen[key] = result;
    }

    private static Meet Unread(FaceTag tag) => new(tag, null, null, null, new Dictionary<FaceTag, SideCurve>());

    // The sense of a face in the body that makes it. The arc of a sketch can be the wall of a hole at once. With no known sense, it is both.
    private (bool Tool, bool Hole) Made(Guid handle, FaceTag tag, bool frozen)
        => !frozen && KernelProjection.Solid(walk, handle).Solid is { } solid
            && RoundFace.Of(solid, tag, KernelProjection.CurvesOf(walk, handle).GetValueOrDefault(tag)) is { } face
                ? (!face.Hole, face.Hole)
                : (true, true);

    private Meet Read(ShapeStep step, Guid operand, FaceTag tag)
    {
        var (own, curves) = At(step, operand);
        var (other, otherCurves) = At(step, step.Operands[0] == operand ? step.Operands[1] : step.Operands[0]);
        return new Meet(tag, own, curves.GetValueOrDefault(tag), other, otherCurves);
    }

    private (KernelSolid? Solid, Dictionary<FaceTag, SideCurve> Curves) At(ShapeStep step, Guid operand)
    {
        var key = (step.Command.CommandId, operand);
        if (!_bodies.TryGetValue(key, out var body))
        {
            var placement = KernelProjection.AtStep(walk.Graph, operand, step);
            var solid = KernelProjection.Solid(walk, operand).Solid;
            _bodies[key] = body = (solid is null ? null : Placements.Apply(placement, solid), KernelProjection.Moved(KernelProjection.CurvesOf(walk, operand), placement));
        }

        return body;
    }
}
