using Design.Contracts;
using Design.Core.Commands;

namespace Design.Core;

// The one question about a body of a mesh file (R-0500, TASK-1651): has it an exact solid, with faces and edges? A mesh body
// of ImportStl has triangles only. No other code compares the kind of a body with the kind of the import step
// (ExactSolidGateTests). A new step that makes a body with no exact solid changes this class only.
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
    public static bool HasExactSolid(string kind) => kind != ImportStlCommandHandler.MeshKind;
}
