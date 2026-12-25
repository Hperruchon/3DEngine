using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0083 (TASK-0258): a mesh body of an STL file. The owned kernel does not build it, and it has no named face and no size.
internal sealed class MeshFileStep(ImportStlCommand import) : FirstStep(import)
{
    public override ExtrudeCommand? Profile => null;

    public override IReadOnlyDictionary<string, double>? Sizes => null;

    public override Command? Resized(Command size) => null;

    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key) => Kept(handle);

    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
        => (null, $"The body '{handle}' is a mesh body of an STL file, which the owned kernel does not build (ADR-0083 item 4).");

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => [];

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    public override string? FaceForm(DatumReference reference)
        => $"The feature '{reference.FeatureId}' is a mesh body of an STL file, which has no named faces (ADR-0083 item 4).";

    public override (DatumFrame? Frame, string? Reason) Face(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
        => (null, FaceForm(reference));

    public override (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFace(KernelWalk walk, DatumReference reference, DatumFrame face) => null;

    public override string? PointForm(DatumReference reference) => DatumResolver.NoFeature(reference);

    public override (IReadOnlyList<DatumPoint>? Points, string? Reason) Points(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
        => (null, PointForm(reference));

    public override (double Volume, Vector3R Centre)? Mass(Document document) => null;

    public override (MeasureCurve.Sector? Arc, string? Reason) CurvedFace(Document document, FaceTag tag, bool arcs, KernelProjection.Placement placed) => (null, null);

    public override CutMass.Tool? Tool(KernelProjection.Placement placed, Document document, FaceTag? tag, SideCurve? curve) => null;
}
