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

internal sealed class BoxStep(CreateBoxCommand box) : FirstStep(box), IFreeableStep
{
    // ADR-0051 item 1: the names of the faces.
    private static readonly IReadOnlyList<string> Faces = ["+x", "-x", "+y", "-y", "+z", "-z"];

    public override ExtrudeCommand? Profile => null;

    public override IReadOnlyDictionary<string, double>? Sizes
        => new Dictionary<string, double>(StringComparer.Ordinal) { ["sizeX"] = box.SizeX, ["sizeY"] = box.SizeY, ["sizeZ"] = box.SizeZ };

    public override Command? Resized(Command size)
        => size is SetBoxSizeCommand set ? box with { SizeX = set.SizeX, SizeY = set.SizeY, SizeZ = set.SizeZ }
            : size is FreeBaseCommand free ? new FreedBase(box, FreeFormRecord.Start(free.CellsX, free.CellsY, free.CellsZ)) : null;

    public string BodyKind => "Box";

    public (StartGrid? Grid, ErrorDetail? Fault) Grid(long x, long y, long z)
        => StartGrid.OfBox(new(box.SizeX, box.SizeY, box.SizeZ), x, y, z);

    // P0.295: the solid of the handle has the first size of the box. With a new size in effect, the step runs again with that size, also
    // when the edit has another target.
    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        if (!run.HasNewSize(handle))
            return Kept(handle);
        return run.Backend.TryGet<IMeshOps>() is { } mesh
            ? Regeneration.Solids.Call(handle, key, () => mesh.CreateBox(new BodyHandle(key), new BoxParameters(box.SizeX, box.SizeY, box.SizeZ)))
            : (handle, false, $"the active backend cannot make the {box.Name} '{handle}' again");
    }

    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
        => (KernelSolid.Box(box.CommandId, Rational.FromDouble(box.SizeX), Rational.FromDouble(box.SizeY), Rational.FromDouble(box.SizeZ)), null);

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => [];

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => KernelProjection.Placement.At(box);

    public override string? FaceForm(DatumReference reference)
        => !Faces.Contains(reference.Element)
            ? $"The element '{reference.Element}' is not a face of a box; the faces are {string.Join(", ", Faces)}. An edge or a vertex is a reference of a sketch (AddSketchReference, ADR-0052)."
            : reference.ItemId is not null ? "A face of a box takes no itemId." : null;

    // ADR-0051 item 3: a face of a box with its centre at the origin. Each axis holds 0 and ±1.
    public override (DatumFrame? Frame, string? Reason) Face(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var (x, y, z) = (new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1));
        var (hx, hy, hz) = (box.SizeX / 2, box.SizeY / 2, box.SizeZ / 2);
        return (reference.Element switch
        {
            "+x" => new DatumFrame(new DatumPoint(hx, 0, 0), y, z, x),
            "-x" => new DatumFrame(new DatumPoint(-hx, 0, 0), z, y, DatumResolver.Negative(x)),
            "+y" => new DatumFrame(new DatumPoint(0, hy, 0), z, x, y),
            "-y" => new DatumFrame(new DatumPoint(0, -hy, 0), x, z, DatumResolver.Negative(y)),
            "+z" => new DatumFrame(new DatumPoint(0, 0, hz), x, y, z),
            _ => new DatumFrame(new DatumPoint(0, 0, -hz), y, x, DatumResolver.Negative(z)),
        }, null);
    }

    public override (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFace(KernelWalk walk, DatumReference reference, DatumFrame face) => KernelProjection.Exact(face);

    public override string? PointForm(DatumReference reference)
        => Axes(reference.Element) is not { Count: 2 or 3 }
            ? $"The element '{reference.Element}' is not an edge or a vertex of a box: an edge has two signed axes and a vertex three, in the order x, y, z, for example '+x-z' or '+x-y+z'."
            : reference.ItemId is not null ? "An edge or a vertex of a box takes no itemId." : null;

    // ADR-0052 item 1: the points of an edge or a vertex of a box with its centre at the origin. An
    // edge runs along its free axis from -h to +h.
    public override (IReadOnlyList<DatumPoint>? Points, string? Reason) Points(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var half = new[] { box.SizeX / 2, box.SizeY / 2, box.SizeZ / 2 };
        var axes = Axes(reference.Element)!;
        var ends = axes.Count == 3 ? new[] { 1 } : new[] { -1, 1 };
        // An edge runs along the one axis that its name does not give; a vertex has no free axis.
        var free = axes.Count == 2 ? Enumerable.Range(0, 3).First(axis => axes.All(item => item.Axis != axis)) : -1;
        return (
        [
            .. ends.Select(end =>
            {
                var at = new double[3];
                foreach (var (axis, sign) in axes)
                    at[axis] = sign * half[axis];
                if (axes.Count == 2)
                    at[free] = end * half[free];
                return new DatumPoint(at[0], at[1], at[2]);
            }),
        ], null);
    }

    // ADR-0052 item 1: the signed axes of the name of an edge or a vertex of a box, in the order x, y,
    // z, or null. "+x-z" gives [(0, 1), (2, -1)].
    private static IReadOnlyList<(int Axis, int Sign)>? Axes(string element)
    {
        if (element.Length is 0 || element.Length % 2 != 0)
            return null;
        var axes = new List<(int Axis, int Sign)>();
        for (var i = 0; i < element.Length; i += 2)
        {
            var axis = "xyz".IndexOf(element[i + 1]);
            if (element[i] is not ('+' or '-') || axis < 0 || (axes.Count > 0 && axes[^1].Axis >= axis))
                return null;
            axes.Add((axis, element[i] == '+' ? 1 : -1));
        }

        return axes;
    }

    // A box has plane faces only, so its solid in the kernel is exact.
    public override (double Volume, Vector3R Centre)? Mass(Document document) => null;

    public override (MeasureCurve.Sector? Arc, string? Reason) CurvedFace(Document document, FaceTag tag, bool arcs, KernelProjection.Placement placed) => (null, null);

    public override CutMass.Tool? Tool(KernelProjection.Placement placed, Document document, FaceTag? tag, SideCurve? curve) => null;
}
