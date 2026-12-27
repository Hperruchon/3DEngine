using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.FreeForm;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

internal sealed class CylinderStep(CreateCylinderCommand cylinder) : FirstStep(cylinder), IFreeableStep
{
    // ADR-0076 item 3: the faces of a cylinder. The side is curved, so only +z and -z carry a datum (item 4).
    private static readonly IReadOnlyList<string> Faces = ["+z", "-z", "side"];

    public override ExtrudeCommand? Profile => null;

    public override IReadOnlyDictionary<string, double>? Sizes
        => new Dictionary<string, double>(StringComparer.Ordinal) { ["radius"] = cylinder.Radius, ["height"] = cylinder.Height };

    public override Command? Resized(Command size)
        => size is SetCylinderSizeCommand set ? cylinder with { Radius = set.Radius, Height = set.Height }
            : size is FreeBaseCommand free ? new FreedBase(cylinder, FreeFormRecord.Start(free.CellsX, free.CellsY, free.CellsZ)) : null;

    public string BodyKind => "Cylinder";

    public (StartGrid? Grid, ErrorDetail? Fault) Grid(long x, long y, long z)
        => StartGrid.OfCylinder(cylinder.Radius, cylinder.Height, x, y, z);

    // P0.295: as for a box.
    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        if (!run.HasNewSize(handle))
            return Kept(handle);
        return run.Backend.TryGet<IExtrudeOps>() is { } ops
            ? Regeneration.Solids.Call(handle, key, () => ops.Extrude(new BodyHandle(key), CreateCylinderCommandHandler.Extrusion(cylinder.Radius, cylinder.Height)))
            : (handle, false, $"the active backend cannot make the {cylinder.Name} '{handle}' again");
    }

    // ADR-0076 item 3: the polygon of the handler, read exactly.
    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
        => (KernelSolid.Cylinder(cylinder.CommandId, Circle(cylinder.Radius), Rational.FromDouble(cylinder.Height)), null);

    internal static List<(Rational X, Rational Y)> Circle(double radius)
        => [.. CreateCylinderCommandHandler.Circle(radius).Select(p => (Rational.FromDouble(p.X), Rational.FromDouble(p.Y)))];

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
        => new() { [new FaceTag(cylinder.CommandId, "side")] = Side(SideCurveKind.Cylinder, cylinder.Radius, cylinder.Height) };

    // The curve of the side of a cylinder or of a cone with its centre at the origin: its axis goes from the base to the other end.
    internal static SideCurve Side(SideCurveKind kind, double radius, double size)
    {
        var height = Rational.FromDouble(size);
        return new(kind, new Vector3R(Rational.Zero, Rational.Zero, -height / 2), new Vector3R(Rational.Zero, Rational.Zero, height), Rational.FromDouble(radius));
    }

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => KernelProjection.Placement.At(cylinder);

    public override string? FaceForm(DatumReference reference)
        => !Faces.Contains(reference.Element) ? $"The element '{reference.Element}' is not a face of a cylinder; the faces are {string.Join(", ", Faces)}."
            : reference.Element == "side" ? "The face 'side' of a cylinder is curved, so it has no plane for a datum (ADR-0076 item 4)."
            : reference.ItemId is not null ? "A face of a cylinder takes no itemId."
            : null;

    public override (DatumFrame? Frame, string? Reason) Face(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
        => (End(cylinder.Height, reference.Element), null);

    // ADR-0076 item 4: the top or the bottom of a cylinder with its centre at the origin, as the face of a box of the
    // same height. FaceForm refuses the side before this.
    internal static DatumFrame End(double height, string element)
    {
        var (x, y, z) = (new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1));
        var half = height / 2;
        return element == "+z"
            ? new DatumFrame(new DatumPoint(0, 0, half), x, y, z)
            : new DatumFrame(new DatumPoint(0, 0, -half), y, x, DatumResolver.Negative(z));
    }

    public override (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFace(KernelWalk walk, DatumReference reference, DatumFrame face) => KernelProjection.Exact(face);

    public override string? PointForm(DatumReference reference) => "A cylinder gives no edge and no vertex to a sketch in this slice (ADR-0076 item 4).";

    public override (IReadOnlyList<DatumPoint>? Points, string? Reason) Points(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
        => (null, PointForm(reference));

    public override (double Volume, Vector3R Centre)? Mass(Document document) => (Math.PI * cylinder.Radius * cylinder.Radius * cylinder.Height, Origin);

    public override (MeasureCurve.Sector? Arc, string? Reason) CurvedFace(Document document, FaceTag tag, bool arcs, KernelProjection.Placement placed) => (null, null);

    public override CutMass.Tool? Tool(KernelProjection.Placement placed, Document document, FaceTag? tag, SideCurve? curve)
        => curve is null ? null : new CutMass.Tool(curve.Base, curve.Axis, curve.Radius, CutMass.Kind.Cylinder, cylinder.CommandId, tag!);
}
