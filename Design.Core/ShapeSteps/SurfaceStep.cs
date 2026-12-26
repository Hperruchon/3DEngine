using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0089 item 5: a closed mesh of a handler with the one face 'surface', which is curved: a sphere or a torus.
internal abstract class SurfaceStep(Command command) : FirstStep(command)
{
    public const string Element = "surface";

    public sealed override ExtrudeCommand? Profile => null;

    public sealed override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
        => run.HasNewSize(handle) ? Again(run, handle, key, Mesh.Positions, Mesh.Triangles) : Kept(handle);

    // The mesh of the handler, which the kernel reads exactly.
    protected abstract (double[] Positions, int[] Triangles) Mesh { get; }

    public sealed override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (positions, triangles) = Mesh;
        var vertices = new Vector3R[positions.Length / 3];
        for (var i = 0; i < vertices.Length; i++)
            vertices[i] = Vector3R.FromDoubles(positions[3 * i], positions[(3 * i) + 1], positions[(3 * i) + 2]);
        return (KernelSolid.Mesh(Command.CommandId, Element, vertices, triangles), null);
    }

    public sealed override KernelProjection.Placement? Placed(FeatureGraph graph) => KernelProjection.Placement.At(Command);

    public sealed override string? FaceForm(DatumReference reference)
        => reference.Element != "surface"
            ? $"The element '{reference.Element}' is not a face of a sphere or a torus; the face is surface."
            : "The face 'surface' is curved, so it has no plane for a datum (ADR-0089 item 5).";

    public sealed override (DatumFrame? Frame, string? Reason) Face(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
        => (null, FaceForm(reference));

    public sealed override (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFace(KernelWalk walk, DatumReference reference, DatumFrame face) => null;

    public sealed override string? PointForm(DatumReference reference) => "A sphere or a torus gives no edge and no vertex to a sketch (ADR-0089 item 5).";

    public sealed override (IReadOnlyList<DatumPoint>? Points, string? Reason) Points(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
        => (null, PointForm(reference));
}

internal sealed class SphereStep(CreateSphereCommand sphere) : SurfaceStep(sphere)
{
    public override IReadOnlyDictionary<string, double>? Sizes
        => new Dictionary<string, double>(StringComparer.Ordinal) { ["radius"] = sphere.Radius };

    public override Command? Resized(Command size) => size is SetSphereSizeCommand set ? sphere with { Radius = set.Radius } : null;

    protected override (double[] Positions, int[] Triangles) Mesh => CreateSphereCommandHandler.Mesh(sphere.Radius);

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
        => new() { [new FaceTag(sphere.CommandId, "surface")] = new(SideCurveKind.Sphere, Origin, Origin, Rational.FromDouble(sphere.Radius)) };

    public override (double Volume, Vector3R Centre)? Mass(Document document) => (4 * Math.PI * sphere.Radius * sphere.Radius * sphere.Radius / 3, Origin);

    public override (MeasureCurve.Sector? Arc, string? Reason) CurvedFace(Document document, FaceTag tag, bool arcs, KernelProjection.Placement placed) => (null, null);

    // The segment is the diameter along z.
    public override CutMass.Tool? Tool(KernelProjection.Placement placed, Document document, FaceTag? tag, SideCurve? curve)
    {
        var r = Rational.FromDouble(sphere.Radius);
        var zero = Rational.Zero;
        return new CutMass.Tool(
            placed.Point(new Vector3R(zero, zero, -r)), placed.Direction(new Vector3R(zero, zero, r * 2)), r, CutMass.Kind.Sphere, sphere.CommandId, new FaceTag(sphere.CommandId, "surface"));
    }
}

internal sealed class TorusStep(CreateTorusCommand torus) : SurfaceStep(torus)
{
    public override IReadOnlyDictionary<string, double>? Sizes => null;

    public override Command? Resized(Command size) => null;

    protected override (double[] Positions, int[] Triangles) Mesh => CreateTorusCommandHandler.Mesh(torus.Radius, torus.TubeRadius);

    // ADR-0143 item 1: a torus gives no curve.
    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => [];

    public override (double Volume, Vector3R Centre)? Mass(Document document)
        => (2 * Math.PI * Math.PI * torus.Radius * torus.TubeRadius * torus.TubeRadius, Origin);

    public override (MeasureCurve.Sector? Arc, string? Reason) CurvedFace(Document document, FaceTag tag, bool arcs, KernelProjection.Placement placed)
        => (null, "it is the surface of a torus, which has no curve of the design");

    public override CutMass.Tool? Tool(KernelProjection.Placement placed, Document document, FaceTag? tag, SideCurve? curve) => null;
}
