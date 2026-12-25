using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0602 item 3: a step that makes a body from other bodies. The faces that a datum or a sketch can name, the sizes and the first curve
// belong to the first step of each body, so this class gives those answers; the class of the step gives each other answer.
internal abstract class LaterStep(Command command) : ShapeStep(command)
{
    public sealed override ExtrudeCommand? Profile => null;

    public sealed override IReadOnlyDictionary<string, double>? Sizes => null;

    public sealed override Command? Resized(Command size) => null;

    public sealed override string? FaceForm(DatumReference reference) => DatumResolver.NoFeature(reference);

    public sealed override (DatumFrame? Frame, string? Reason) Face(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
        => (null, DatumResolver.NoFeature(reference));

    public sealed override (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFace(KernelWalk walk, DatumReference reference, DatumFrame face) => null;

    public sealed override string? PointForm(DatumReference reference) => DatumResolver.NoFeature(reference);

    public sealed override (IReadOnlyList<DatumPoint>? Points, string? Reason) Points(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
        => (null, DatumResolver.NoFeature(reference));

    public sealed override (double Volume, Vector3R Centre)? Mass(Document document) => null;

    public sealed override (MeasureCurve.Sector? Arc, string? Reason) CurvedFace(Document document, FaceTag tag, bool arcs, KernelProjection.Placement placed)
        => (null, null);

    public sealed override CutMass.Tool? Tool(KernelProjection.Placement placed, Document document, FaceTag? tag, SideCurve? curve) => null;

    // A step that no rebuild runs again.
    protected (Guid Key, bool Changed, string? Failure) Unknown(Guid handle)
        => (handle, false, $"the command '{Command.Name}' that creates the body '{handle}' is not a step that the feature graph knows");
}
