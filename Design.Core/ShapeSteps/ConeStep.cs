using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

internal sealed class ConeStep(CreateConeCommand cone) : FirstStep(cone)
{
    // ADR-0089 item 3: the faces of a cone. The side is curved, so only -z carries a datum.
    private static readonly IReadOnlyList<string> Faces = ["-z", "side"];

    public override ExtrudeCommand? Profile => null;

    public override IReadOnlyDictionary<string, double>? Sizes
        => new Dictionary<string, double>(StringComparer.Ordinal) { ["radius"] = cone.Radius, ["height"] = cone.Height };

    public override Command? Resized(Command size)
        => size is SetConeSizeCommand set ? cone with { Radius = set.Radius, Height = set.Height } : null;

    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        if (!run.HasNewSize(handle))
            return Kept(handle);
        var (positions, triangles) = CreateConeCommandHandler.Mesh(cone.Radius, cone.Height);
        return Again(run, handle, key, positions, triangles);
    }

    // ADR-0089 item 3: the polygon of the handler, read exactly.
    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
        => (KernelSolid.Cone(cone.CommandId, CylinderStep.Circle(cone.Radius), Rational.FromDouble(cone.Height)), null);

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
        => new() { [new FaceTag(cone.CommandId, "side")] = CylinderStep.Side(SideCurveKind.Cone, cone.Radius, cone.Height) };

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => KernelProjection.Placement.At(cone);

    public override string? FaceForm(DatumReference reference)
        => !Faces.Contains(reference.Element) ? $"The element '{reference.Element}' is not a face of a cone; the faces are {string.Join(", ", Faces)}."
            : reference.Element == "side" ? "The face 'side' of a cone is curved, so it has no plane for a datum (ADR-0089 item 3)."
            : reference.ItemId is not null ? "A face of a cone takes no itemId."
            : null;

    // ADR-0089 item 3: the base of a cone is the bottom of a cylinder of the same height.
    public override (DatumFrame? Frame, string? Reason) Face(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
        => (CylinderStep.End(cone.Height, reference.Element), null);

    public override (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFace(KernelWalk walk, DatumReference reference, DatumFrame face) => KernelProjection.Exact(face);

    public override string? PointForm(DatumReference reference) => "A cone gives no edge and no vertex to a sketch in this slice (ADR-0089 item 3).";

    public override (IReadOnlyList<DatumPoint>? Points, string? Reason) Points(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
        => (null, PointForm(reference));

    // The centre of a cone is a quarter of its height over its base, and the base is at -height / 2.
    public override (double Volume, Vector3R Centre)? Mass(Document document)
        => (Math.PI * cone.Radius * cone.Radius * cone.Height / 3, new Vector3R(Rational.Zero, Rational.Zero, -Rational.FromDouble(cone.Height) / 4));

    public override (MeasureCurve.Sector? Arc, string? Reason) CurvedFace(Document document, FaceTag tag, bool arcs, KernelProjection.Placement placed) => (null, null);

    public override CutMass.Tool? Tool(KernelProjection.Placement placed, Document document, FaceTag? tag, SideCurve? curve)
        => curve is null ? null : new CutMass.Tool(curve.Base, curve.Axis, curve.Radius, CutMass.Kind.Cone, cone.CommandId, tag!);
}
