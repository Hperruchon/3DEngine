using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0301 and ADR-0304: the cut of the edges of one step, flat or round. The first apply and the step use it, so a rebuild makes the same cut.
internal static class EdgeCut
{
    // Fixed random guids that name the tool and the result of one edge in the backend.
    private static readonly Guid ToolKey = new("b7a90d35-2f4e-4c86-9d1b-0e53c7f6a214");
    private static readonly Guid ResultKey = new("e2645bd8-7c1a-4f09-a3e7-58d90b1c6f72");

    // The part of the radius between a circle and the middle of a chord of 1/64 turn, 1 - cos(π / 64), rounded up.
    private static readonly Rational Bulge = new(1205, 1_000_000);

    // ADR-0301 item 5: null for a flat face. For a face that is curved in the design, the largest distance of its facets from its true cylinder, or 0
    // for another surface, which each file and each volume reads as facets. A torus gives no curve (ADR-0143 item 1), so the name of its face says it.
    public static Func<FaceTag, Rational?> Curved(KernelWalk walk, Guid body)
    {
        var curves = KernelProjection.CurvesOf(walk, body);
        return tag => curves.TryGetValue(tag, out var curve) ? (curve.Kind == SideCurveKind.Cylinder ? curve.Radius * Bulge : Rational.Zero)
            : tag.Element == SurfaceStep.Element ? Rational.Zero : null;
    }

    // ADR-0301 items 4 and 5: the edges of the text in the solid of the body, or the code and the reason of the refusal. Curved is null for a step
    // that the engine accepted before: the solid is the same, so its law is not read again.
    public static (IReadOnlyList<SquareEdge>? Edges, string? Code, string? Message) Edges(string text, CutSection section, KernelSolid body, Func<FaceTag, Rational?>? curved)
    {
        var (names, fault) = EdgeName.Read(text);
        if (fault is not null)
            return (null, DiagnosticCodes.GeomInvalidParam, fault);
        var edges = new List<SquareEdge>();
        foreach (var name in names)
        {
            var (edge, reason) = SquareEdge.Find(body, name);
            if (edge is null)
                return (null, DiagnosticCodes.EdgeInvalid, reason);
            edges.Add(edge);
        }

        return curved is not null && SquareEdge.Fault(body, edges, section, curved) is var (code, message) ? (null, code, message) : (edges, null, null);
    }

    // ADR-0301 item 6: the one solid that the step takes away in the owned kernel.
    public static KernelSolid Tool(Guid feature, IReadOnlyList<SquareEdge> edges, CutSection section)
        => edges.Select(edge => edge.Tool(feature, section)).Aggregate((all, next) => PlanarBoolean.Union(all, next)!);

    // ADR-0301 item 6: the calls of the backend: one tool and one cut for each edge, each under its own key of the step.
    public static void Run(IExtrudeOps extrude, IBooleanOps boolean, Guid source, Guid result, IReadOnlyList<SquareEdge> edges, CutSection section)
    {
        var body = new BodyHandle(source);
        for (var i = 0; i < edges.Count; i++)
        {
            var key = GeometryKeys.Derive(result, edges[i].Name.Item);
            var (tool, cut) = (new BodyHandle(GeometryKeys.Derive(key, ToolKey)), new BodyHandle(i + 1 == edges.Count ? result : GeometryKeys.Derive(key, ResultKey)));
            extrude.Extrude(tool, edges[i].Backend(section));
            boolean.Subtract(cut, body, tool);
            body = cut;
        }
    }
}
