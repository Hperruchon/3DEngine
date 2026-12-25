using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0304 (rows B3.2 and B3.3, TASK-0666 and TASK-0668): each cut leaves a quarter of a cylinder, which touches the two faces of its edge. Two
// cylinders with a common corner meet on one curve, and three meet an eighth of a ball.
internal sealed class RoundStep(RoundEdgesCommand round) : EdgeStep(round, round.BodyId, round.Edges, () => new RoundSection(round.Radius))
{
    public override IReadOnlyDictionary<string, double>? Sizes => new Dictionary<string, double> { ["radius"] = round.Radius };

    // ADR-0609 item 1.
    public override Command? Resized(Command size) => size is SetRoundCommand set ? round with { Edges = set.Edges, Radius = set.Radius } : null;

    // Item 5: the curves of the body, and one cylinder for each edge and one ball for each corner of three edges, in the frame of the body.
    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
    {
        var curves = KernelProjection.CurvesOf(walk, round.BodyId);
        if (KernelProjection.Solid(walk, round.BodyId).Solid is { } body)
        {
            foreach (var (tag, curve) in Faces(round.CommandId, Edges(body), round.Radius))
                curves.TryAdd(tag, curve);
        }

        return curves;
    }

    // The names of the faces of the rounds of one step, with their true curves. A hollow has the same rounds with another radius on each side.
    internal static IEnumerable<(FaceTag Tag, SideCurve Curve)> Faces(Guid step, IReadOnlyList<SquareEdge> edges, double radius)
        => edges.Select(edge => (new FaceTag(step, RoundSection.Name, edge.Name.Item), edge.Cylinder(radius)))
            .Concat(BallCorner.Of(edges).Select(corner => (new FaceTag(step, RoundSection.Name, corner.Item), corner.Ball(radius))));

    public override CutMass.Removal? Removal => new(_ => true, (_, _) => null, Corners);

    private IReadOnlyList<SquareEdge> Edges(KernelSolid body) => EdgeCut.Edges(round.Edges, new RoundSection(round.Radius), body, curved: null).Edges ?? [];

    // Item 6: the matter that the true surfaces take away, in the Document with the placement of the body at the step.
    private IReadOnlyList<CutMass.Corner>? Corners(Document document, FeatureGraph graph)
    {
        if (KernelProjection.Local(document, round.BodyId).Solid is not { } body)
            return null;
        var placement = graph.Placement(round.BodyId, graph.Order(round.CommandId));
        return [.. Matter(Edges(body), round.Radius).Select(corner => corner with { Centre = Placements.Point(placement, corner.Centre) })];
    }

    // Item 6: the same matter in the frame of the edges. The section at an edge is the
    // square of the radius less a quarter of the circle, r² (1 - π / 4), and its centre is r (10 - 3 π) / (12 - 3 π) from each face.
    // Item 10: at a corner of two edges, the two sections share r³ (5/3 - π / 2), so this part goes back one time. At a corner of three edges, the
    // sections end at the radius from the corner, and the ball takes the cube of the radius less an eighth of the ball, r³ (1 - π / 6).
    internal static IReadOnlyList<CutMass.Corner> Matter(IReadOnlyList<SquareEdge> edges, double r)
    {
        var ends = edges.SelectMany(edge => new[] { (Point: edge.Start, Edge: edge), (Point: edge.End, Edge: edge) }).GroupBy(end => end.Point).ToDictionary(group => group.Key, group => group.Select(end => end.Edge).ToList());
        var corners = new List<CutMass.Corner>();
        void Add(double volume, Vector3R centre) => corners.Add(new CutMass.Corner(volume, centre));

        foreach (var edge in edges)
        {
            var (start, end) = (ends[edge.Start].Count == 3 ? r : 0, ends[edge.End].Count == 3 ? r : 0);
            var middle = ((edge.Start + edge.End) * new Rational(1, 2)) + (edge.Along * Rational.FromDouble((start - end) / 2));
            Add(r * r * (1 - (Math.PI / 4)) * (edge.Length - start - end), middle + ((edge.In1 + edge.In2) * Rational.FromDouble(r * (10 - (3 * Math.PI)) / (12 - (3 * Math.PI)))));
        }

        foreach (var ball in BallCorner.Of(edges))
            Add(r * r * r * (1 - (Math.PI / 6)), ball.Point + ((ball.X + ball.Y + ball.Z) * Rational.FromDouble(r * (0.5 - (5 * Math.PI / 48)) / (1 - (Math.PI / 6)))));

        // The part that two sections share has its centre at other distances from the common face of the two edges and from the two other faces.
        foreach (var (point, two) in ends.Where(pair => pair.Value.Count == 2))
        {
            var share = (5.0 / 3) - (Math.PI / 2);
            var (a, b) = (Away(two[0], point), Away(two[1], point));
            var down = two[0].In1 + two[0].In2 - b;
            Add(-(r * r * r * share), point + ((a + b) * Rational.FromDouble(r * (3 - (15 * Math.PI / 16)) / 2 / share)) + (down * Rational.FromDouble(r * ((19.0 / 12) - (Math.PI / 2)) / share)));
        }

        return corners;

        // The direction of an edge from one of its ends. It is also a direction of the other edge at the corner into one of its faces.
        static Vector3R Away(SquareEdge edge, Vector3R point) => edge.Start == point ? edge.Along : -edge.Along;
    }
}
