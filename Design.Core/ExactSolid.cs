using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;

namespace Design.Core;

// The one question about a body of a mesh file (R-0500, TASK-1651): has it an exact solid, with faces and edges? A mesh body
// of ImportStl has triangles only. No other code compares the kind of a body with the kind of the import step
// (ExactSolidGateTests). A free form has the triangles of its skin only (ADR-0879). A new step that makes a body with no exact solid changes this class only.
// The answer is about the record of the body. An instance has the kind of an instance, so it answers true, also for an
// instance of a mesh body: a caller that needs the shape of an instance asks its source, as UnreadBodies does.
public static class ExactSolid
{
    public static bool HasExactSolid(this BodyRecord body)
    {
        ArgumentNullException.ThrowIfNull(body);
        return HasExactSolid(body.Kind);
    }

    // For a host that holds the kind of a body and not its record.
    public static bool HasExactSolid(string kind) => kind is not (ImportStlCommandHandler.MeshKind or FreeKind);

    // ADR-0879: a box or a cylinder that a FreeBase made free. Its shape is the mesh of its skin.
    public const string FreeKind = "Free";

    internal const string FreeText = "A free form is a mesh with no exact face, edge or volume. Make its base exact again, or use an exact part.";

    // The kind of a body after its creator ran again: FreeBase and UnfreeBase are the only edits that change it.
    internal static string Kind(string before, FeatureGraph graph, Guid body)
        => FreeForm.MixedShape.Root(graph, body) is not null ? FreeKind : before != FreeKind ? before : (graph.Step(body) as IFreeableStep)?.BodyKind ?? "Solid";

    // Why a check has no solid of these bodies: a free form has none and has no fault.
    internal static string WhyNoSolid(this Document document, params Guid[] bodies)
        => document.Bodies.Any(body => body.Kind == FreeKind && body.Fault is null && bodies.Contains(body.Handle.Id)) ? FitReason.FreeForm : FitReason.BodyFault;

    // The words of a refusal that needs an exact solid, after "the body X is".
    internal static string MeshName(this BodyRecord body)
        => body.Kind == FreeKind ? "a free form (a mesh until its base is exact again)" : "a mesh body of an STL file";
}
