using Design.Core.Drawing;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0403 item 1 (row P0.504, TASK-0811): the round faces of a body, and the greatest distance of each true surface from its facets. A facet of
// a shaft or a ball is inside the true surface, so the true body is larger there. The true wall of a hole is farther than its facets. A cut can
// leave one facet of a round face, which looks flat, so the curves of the design say what is round.
internal sealed class RoundFaces
{
    private readonly KernelSolid _solid;
    private readonly IReadOnlyDictionary<FaceTag, SideCurve> _curves;
    private readonly Dictionary<FaceTag, double> _outward = [];
    private readonly Dictionary<FaceTag, double> _inward = [];
    private readonly HashSet<FaceTag> _whole = [];
    private readonly Dictionary<KernelPolygon, double> _out = [];
    private readonly Dictionary<KernelPolygon, double> _in = [];
    private readonly HashSet<KernelPolygon> _thin = [];

    // The curves are null for a file of triangles, which does not say which of its faces is round.
    public RoundFaces(KernelSolid solid, IReadOnlyDictionary<FaceTag, SideCurve>? curves)
    {
        (_solid, _curves) = (solid, curves ?? new Dictionary<FaceTag, SideCurve>());
        if (curves is null)
            return;
        foreach (var face in solid.Polygons.GroupBy(polygon => polygon.Tag).Where(group => IsRound(group.Key)))
        {
            var curve = curves.GetValueOrDefault(face.Key);
            var pieces = face.Select(polygon => new NearestPoints.Piece(polygon.Vertices)).ToList();
            var depth = RoundGap.FacetDepth(curve, pieces);
            var turns = pieces.Select(piece => curve is null ? null : Turns(curve, piece)).Distinct().ToList();
            if (turns.Any(inward => inward != true))
                _outward.Add(face.Key, depth);
            if (turns.Any(inward => inward != false))
                _inward.Add(face.Key, depth);
            if (turns is [false] && curve is not null && pieces.All(piece => piece.Vertices.All(vertex => Between(curve, vertex))))
                _whole.Add(face.Key);
        }

        if (_outward.Count + _inward.Count == 0)
            return;
        _thin = CutRoundEdge.Thin(solid, _inward);
        (_out, _in) = (CutRoundEdge.Reaches(solid, _outward), CutRoundEdge.Reaches(solid, _inward));
        foreach (var (reaches, faces) in new[] { (_out, _outward), (_in, _inward) })
        {
            foreach (var face in reaches.GroupBy(facet => facet.Key.Tag))
                faces[face.Key] = face.Max(facet => facet.Value);
        }
    }

    // The faces whose true surface can be nearer to another body than their facets, each with the longest distance of its facets (CutRoundEdge).
    public IReadOnlyDictionary<FaceTag, double> Outward => _outward;

    // The faces whose true surface can be farther than their facets. A face with no curve, as a torus, is in the two lists.
    public IReadOnlyDictionary<FaceTag, double> Inward => _inward;

    // The curve of an outward face whose facets are all on it and between its two ends, or null.
    public SideCurve? Whole(FaceTag tag) => _whole.Contains(tag) ? _curves[tag] : null;

    // How far the true body can come out of one facet, and how far it can be behind one facet.
    public double Out(KernelPolygon facet) => _out.TryGetValue(facet, out var reach) ? reach : _outward.GetValueOrDefault(facet.Tag);

    public double Behind(KernelPolygon facet) => _in.TryGetValue(facet, out var reach) ? reach : _inward.GetValueOrDefault(facet.Tag);

    // True for a facet of a hole when the true hole can remove the wall behind it. The true body can then be at any distance.
    public bool IsThin(KernelPolygon facet) => _thin.Contains(facet);

    // The longest distance of a round face from its facets, on each side.
    public double Reach(FaceTag tag) => Math.Max(_outward.GetValueOrDefault(tag), _inward.GetValueOrDefault(tag));

    public double Depth => _outward.Values.Concat(_inward.Values).DefaultIfEmpty(0).Max();

    public bool IsRound(FaceTag tag) => IsRound(_solid, _curves, tag);

    public static bool IsRound(KernelSolid solid, IReadOnlyDictionary<FaceTag, SideCurve> curves, FaceTag tag) => curves.ContainsKey(tag) || MeasureTarget.IsCurved(solid, tag);

    private static bool Between(SideCurve curve, Vector3R vertex)
        => curve.Kind == SideCurveKind.Sphere || (vertex - curve.Base).Dot(curve.Axis).ToDouble() / curve.Axis.Dot(curve.Axis).ToDouble() is > -1e-9 and < 1 + 1e-9;

    // True for a facet of a hole: the base of the curve is on the axis, and the facet turns toward it. Null when the facet is not on this curve:
    // a body joined to its own copy has two round faces with one name, and the design gives the curve of one of them.
    internal static bool? Turns(SideCurve curve, NearestPoints.Piece facet)
    {
        var (radius, length) = (curve.Radius.ToDouble(), curve.Axis.Dot(curve.Axis).ToDouble());
        foreach (var vertex in facet.Vertices)
        {
            var arm = vertex - curve.Base;
            var along = curve.Kind == SideCurveKind.Sphere ? 0 : arm.Dot(curve.Axis).ToDouble() / length;
            var wanted = curve.Kind == SideCurveKind.Cone ? radius * (1 - along) : radius;
            var distance = Math.Sqrt(Math.Max(0, arm.Dot(arm).ToDouble() - (along * along * length)));
            if (distance > wanted + (1e-6 * radius) || distance < wanted - RoundGap.FacetDepth(curve, []) - (1e-6 * radius))
                return null;
        }

        return facet.Normal.Dot(facet.Vertices[0] - curve.Base).Sign < 0;
    }
}
