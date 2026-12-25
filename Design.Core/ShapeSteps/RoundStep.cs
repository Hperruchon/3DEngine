using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0304 (row B3.2, TASK-0666): each cut leaves a quarter of a cylinder, which touches the two faces of its edge.
internal sealed class RoundStep(RoundEdgesCommand round) : EdgeStep(round, round.BodyId, round.Edges, () => new RoundSection(round.Radius))
{
    // Item 5: the curves of the body, and one cylinder for each edge, in the frame of the body.
    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
    {
        var curves = KernelProjection.CurvesOf(walk, round.BodyId);
        if (KernelProjection.Solid(walk, round.BodyId).Solid is { } body)
        {
            foreach (var edge in Edges(body))
                curves.TryAdd(new FaceTag(round.CommandId, RoundSection.Name, edge.Name.Item), edge.Cylinder(body, round.Radius));
        }

        return curves;
    }

    public override CutMass.Removal? Removal => new(_ => true, (_, _) => null, Corners);

    private IReadOnlyList<SquareEdge> Edges(KernelSolid body) => EdgeCut.Edges(round.Edges, new RoundSection(round.Radius), body, curved: null).Edges ?? [];

    // Item 6: the matter that the true cylinder takes away at each edge, in the Document with the placement of the body at the step. Its section is
    // the square of the radius less a quarter of the circle, r² (1 - π / 4), and its centre is r (10 - 3 π) / (12 - 3 π) from each face.
    private IReadOnlyList<CutMass.Corner>? Corners(Document document, FeatureGraph graph)
    {
        if (KernelProjection.Local(document, round.BodyId).Solid is not { } body)
            return null;
        var placement = graph.Placement(round.BodyId, graph.Order(round.CommandId));
        var (area, depth) = (round.Radius * round.Radius * (1 - (Math.PI / 4)), Rational.FromDouble(round.Radius * (10 - (3 * Math.PI)) / (12 - (3 * Math.PI))));
        return [.. Edges(body).Select(edge => new CutMass.Corner(area * edge.Length, Placements.Point(placement, ((edge.Start + edge.End) * new Rational(1, 2)) + ((edge.In1 + edge.In2) * depth))))];
    }
}
