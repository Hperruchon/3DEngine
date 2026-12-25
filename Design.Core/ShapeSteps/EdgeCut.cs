using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0301 and ADR-0304: the cut of the edges of one step, flat or round. The first apply and the step use it, so a rebuild makes the same cut.
internal static class EdgeCut
{
    // Fixed random guids that name the tool and the result of one cut in the backend.
    private static readonly Guid ToolKey = new("b7a90d35-2f4e-4c86-9d1b-0e53c7f6a214");
    private static readonly Guid ResultKey = new("e2645bd8-7c1a-4f09-a3e7-58d90b1c6f72");

    // The part of the radius between a circle and the middle of a chord of 1/64 turn, 1 - cos(π / 64), rounded up.
    internal static readonly Rational Bulge = new(1205, 1_000_000);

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

    // The solid of the body after the step in the owned kernel. The step keeps it for the body and the tools (KernelProjection.Boolean), so a reader
    // does not cut the edges again.
    public static KernelSolid? Solid(Guid document, Command step, KernelSolid body, IReadOnlyList<SquareEdge> edges, CutSection section)
        => KernelProjection.Boolean(document, step, body, KernelSolid.Apart(edges.Select(edge => edge.Tool(step.CommandId, section))));

    // ADR-0301 item 6 and ADR-0304 item 10: the body less the tools of the edges, and then the balls. Tools with a gap between them along an axis need
    // no boolean, so they go together: three groups for the twelve edges of a box.
    public static KernelSolid? Cut(Guid feature, KernelSolid body, IReadOnlyList<SquareEdge> edges, CutSection section)
    {
        var groups = new List<List<(KernelSolid Tool, Vector3R[] Points)>>();
        foreach (var tool in edges.Select(edge => edge.Tool(feature, section)))
        {
            var next = (tool, tool.Polygons.SelectMany(piece => piece.Vertices).Distinct().ToArray());
            if (groups.FirstOrDefault(group => group.All(other => SquareEdge.Apart(other.Points, next.Item2))) is { } free)
                free.Add(next);
            else
                groups.Add([next]);
        }

        var tools = groups.Select(group => KernelSolid.Apart(group.Select(tool => tool.Tool))).Aggregate((all, next) => PlanarBoolean.Union(all, next)!);
        var solid = PlanarBoolean.Subtract(body, tools);
        return section is RoundSection round ? BallCorner.Of(edges).Aggregate(solid, (all, corner) => all is null ? null : corner.Closed(all, feature, round) ?? Ball(all, feature, corner, round)) : solid;
    }

    // The ball by a boolean. Each face of its tool has the name of the ball: on a turned body, a side of the tool can leave a part with the width of
    // a rounding.
    internal static KernelSolid? Ball(KernelSolid solid, Guid feature, BallCorner corner, RoundSection section)
    {
        var (vertices, triangles) = corner.Mesh(section);
        var tag = new FaceTag(feature, section.Element, corner.Item);
        return PlanarBoolean.Subtract(solid, KernelSolid.Mesh(feature, section.Element, vertices, triangles).Retagged(_ => tag));
    }

    // ADR-0301 item 6: the calls of the backend: one tool and one cut for each edge and for each ball, each under its own key of the step. It gives
    // null and the reason when the backend cannot do one of them.
    public static (Action<Guid, Guid>? Run, string? Missing) Calls(IGeometryBackend backend, IReadOnlyList<SquareEdge> edges, CutSection section)
    {
        if (backend.TryGet<IExtrudeOps>() is not { } extrude || backend.TryGet<IBooleanOps>() is not { } boolean)
            return (null, "the active backend does not implement IExtrudeOps and IBooleanOps");
        var tools = edges.Select(edge => (edge.Name.Item, Make: (Action<BodyHandle>)(tool => extrude.Extrude(tool, edge.Backend(section))))).ToList();
        foreach (var (item, vertices, triangles) in Balls(edges, section))
        {
            if (backend.TryGet<ISolidMeshOps>() is not { } mesh)
                return (null, "the active backend does not implement ISolidMeshOps, which the ball of a corner needs");
            double[] positions = [.. vertices.Select(vertex => vertex.ToDoubles()).SelectMany(p => new[] { p.X, p.Y, p.Z })];
            tools.Add((item, tool => mesh.CreateSolid(tool, positions, triangles.ToArray())));
        }

        return ((source, result) =>
        {
            var body = new BodyHandle(source);
            foreach (var (item, make) in tools)
            {
                var key = GeometryKeys.Derive(result, item);
                var (tool, cut) = (new BodyHandle(GeometryKeys.Derive(key, ToolKey)), new BodyHandle(item == tools[^1].Item ? result : GeometryKeys.Derive(key, ResultKey)));
                make(tool);
                boolean.Subtract(cut, body, tool);
                body = cut;
            }
        }, null);
    }

    private static IEnumerable<(Guid Item, IReadOnlyList<Vector3R> Vertices, IReadOnlyList<int> Triangles)> Balls(IReadOnlyList<SquareEdge> edges, CutSection section)
    {
        if (section is not RoundSection round)
            yield break;
        foreach (var corner in BallCorner.Of(edges))
        {
            var (vertices, triangles) = corner.Mesh(round);
            yield return (corner.Item, vertices, triangles);
        }
    }
}
