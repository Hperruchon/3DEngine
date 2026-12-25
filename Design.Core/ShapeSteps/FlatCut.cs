using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0301: the cut of a ChamferEdges. The first apply and the step use it, so a rebuild makes the same cut.
internal static class FlatCut
{
    // Item 3: the element of the face of each cut.
    public const string Element = "chamfer";

    // Item 5: a smaller cut has corners that the numbers of the backend and of a STEP file cannot keep apart.
    public const double LeastSize = 0.001;

    // Fixed random guids that name the tool and the result of one edge in the backend.
    private static readonly Guid ToolKey = new("b7a90d35-2f4e-4c86-9d1b-0e53c7f6a214");
    private static readonly Guid ResultKey = new("e2645bd8-7c1a-4f09-a3e7-58d90b1c6f72");

    // Item 5: the faces that are curved in the design. A torus gives no curve (ADR-0143 item 1), so the name of its face says it.
    public static Func<FaceTag, bool> Curved(KernelWalk walk, Guid body)
    {
        var curves = KernelProjection.CurvesOf(walk, body);
        return tag => curves.ContainsKey(tag) || tag.Element == SurfaceStep.Element;
    }

    // Items 4 and 5: the edges of the command in the solid of the body, or the code and the reason of the refusal. Curved is null for a step
    // that the engine accepted before: the solid is the same, so its law is not read again.
    public static (IReadOnlyList<SquareEdge>? Edges, string? Code, string? Message) Edges(ChamferEdgesCommand chamfer, KernelSolid body, Func<FaceTag, bool>? curved)
    {
        var (names, fault) = EdgeName.Read(chamfer.Edges);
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

        return curved is not null && SquareEdge.Fault(body, edges, chamfer.Size, curved) is var (code, message) ? (null, code, message) : (edges, null, null);
    }

    // Item 6: the one solid that the step takes away in the owned kernel.
    public static KernelSolid Tool(ChamferEdgesCommand chamfer, IReadOnlyList<SquareEdge> edges)
        => edges.Select(edge => edge.Tool(chamfer.CommandId, Element, chamfer.Size)).Aggregate((all, next) => PlanarBoolean.Union(all, next)!);

    // Item 6: the calls of the backend: one tool and one cut for each edge, each under its own key of the step.
    public static void Run(IExtrudeOps extrude, IBooleanOps boolean, Guid source, Guid result, IReadOnlyList<SquareEdge> edges, double size)
    {
        var body = new BodyHandle(source);
        for (var i = 0; i < edges.Count; i++)
        {
            var key = GeometryKeys.Derive(result, edges[i].Name.Item);
            var (tool, cut) = (new BodyHandle(GeometryKeys.Derive(key, ToolKey)), new BodyHandle(i + 1 == edges.Count ? result : GeometryKeys.Derive(key, ResultKey)));
            extrude.Extrude(tool, edges[i].Backend(size));
            boolean.Subtract(cut, body, tool);
            body = cut;
        }
    }
}
