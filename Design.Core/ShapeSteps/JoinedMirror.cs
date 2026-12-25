using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0617 items 5 and 6 (row B6.6, TASK-1227): a body and its mirrored half in one solid. The numbers are in the frame of the body.
internal sealed class JoinedMirror
{
    private static readonly Guid ToolKey = new("5b1f0b52-6f0e-4d0c-9a53-6d1a0c2b6e27");

    // A half that gives less volume than this, in cubic millimetres, gives nothing.
    private const double Nothing = 0.000001;

    private readonly PlaneR _plane;
    private readonly Guid _mirror;
    private readonly Dictionary<FaceTag, SideCurve> _curves;
    private readonly HashSet<FaceTag> _kept;

    private JoinedMirror(Guid mirror, PlaneR plane, KernelSolid body, Dictionary<FaceTag, SideCurve> curves)
    {
        (_mirror, _curves) = (mirror, curves);
        var flat = body.Polygons.GroupBy(polygon => polygon.Tag).Where(face => !curves.ContainsKey(face.Key))
            .Select(face => (face.Key, Planes: face.Select(piece => piece.Plane.Canonical()).Distinct().ToList()))
            .Where(face => face.Planes.Count == 1).Select(face => (Tag: face.Key, Plane: face.Planes[0])).ToList();
        _plane = Snapped(plane, body, flat.Select(face => face.Plane));

        // Item 6: a face that its mirror makes longer in its own plane stays one face with one name. A curve that is its own mirror too.
        _kept = [.. flat.Where(face => Mirrored(face.Plane) == face.Plane).Select(face => face.Tag),
            .. curves.Where(entry => Mirrors.Curve(entry.Value, _plane) == entry.Value).Select(entry => entry.Key)];
        Kernel = body.Mirror(_plane).Retagged(Name);
    }

    // The mirrored half.
    public KernelSolid Kernel { get; }

    // The curves of the two halves.
    public Dictionary<FaceTag, SideCurve> Curves
    {
        get
        {
            var all = new Dictionary<FaceTag, SideCurve>(_curves);
            foreach (var (tag, curve) in _curves)
                all[Name(tag)] = Mirrors.Curve(curve, _plane);
            return all;
        }
    }

    // The half of the command on the solid of the body, or the reason. The placement is the one of the body at the step.
    public static (JoinedMirror? Half, string? Reason) Of(MirrorBodyCommand mirror, KernelSolid body, KernelWalk walk, BodyPlacement placement)
    {
        // A datum can follow a face of the result, so the plane of a joined mirror is a plane of the project that never moves, or a face of the body.
        if (mirror.DatumId is { } datum && DatumResolver.OriginPlane(datum) is null)
            return (null, "A mirror that joins the two halves takes a plane of the project or a flat face of the body, and no other datum.");
        var curves = KernelProjection.CurvesOf(walk, mirror.BodyId);
        var (plane, reason) = MirrorPlane.Of(mirror, walk, placement, () => (body, null), () => curves);
        return plane is { } found ? (new JoinedMirror(mirror.CommandId, found, body, curves), null) : (null, reason);
    }

    // Item 5: the half and the one solid, or the code and the reason of the refusal. The first apply, the change and the rebuild call it.
    public static (JoinedMirror? Half, KernelSolid? Result, string? Code, string? Message) Made(MirrorBodyCommand mirror, KernelSolid body, KernelWalk walk, BodyPlacement placement)
    {
        var (half, reason) = Of(mirror, body, walk, placement);
        if (half is null)
            return (null, null, DiagnosticCodes.MirrorPlane, reason);
        if (KernelProjection.Boolean(walk.Document, mirror, body, half.Kernel) is not { } result)
            return (null, null, DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot join the two halves of the body '{mirror.BodyId}'.");
        if ((result.Volume() - body.Volume()).ToDouble() <= Nothing)
            return (null, null, DiagnosticCodes.MirrorEmpty, "The body is its own mirror about this plane, so the mirror adds nothing.");
        return IsOnePiece(result)
            ? (half, result, null, null)
            : (null, null, DiagnosticCodes.MirrorApart, "The body does not reach the plane with a face, so the two halves are not one piece. Take a plane that the body touches, or make a new part.");
    }

    // One closed outer shell, and no edge or corner that two parts only touch.
    private static bool IsOnePiece(KernelSolid solid)
    {
        var brep = Brep.Of(solid);
        return brep.Valid && brep.Edges.All(edge => edge.Faces.Count == 2) && brep.Shells.Count(shell => Export.StepExport.Volume(brep, shell).Sign > 0) == 1;
    }

    // Item 5: the same work in the backend, on the triangles of the body.
    public void Run(ISolidMeshOps mesh, ITessellationOps triangles, IBooleanOps boolean, Guid source, Guid result)
    {
        var tool = GeometryKeys.Derive(result, ToolKey);
        Mirrors.Create(mesh, triangles, source, _plane, tool);
        boolean.Union(new BodyHandle(result), new BodyHandle(source), new BodyHandle(tool));
    }

    // Item 6: the name of the mirrored face: the mirror, the word of the face, and an item that says the face.
    private FaceTag Name(FaceTag tag) => _kept.Contains(tag) ? tag : new FaceTag(_mirror, tag.Element, GeometryKeys.Derive(tag.Feature, tag.Item ?? Guid.Empty));

    private PlaneR Mirrored(PlaneR face)
    {
        var normal = _plane.MirrorDirection(face.Normal);
        return new PlaneR(normal, normal.Dot(_plane.Mirror(face.Normal * (face.Offset / face.Normal.Dot(face.Normal))))).Canonical();
    }

    // Item 5: a flat face at 0.000001 mm from the plane, or less, is on it: the plane of the face is then the plane of the mirror, so the halves have no
    // gap. The face must also give each corner the same mirrored place, or a small face with a small slope would turn the whole half.
    private static PlaneR Snapped(PlaneR plane, KernelSolid body, IEnumerable<PlaneR> faces)
    {
        var corners = body.Polygons.SelectMany(polygon => polygon.Vertices).Distinct().Select(corner => corner.ToDoubles()).ToList();
        var asked = Unit(plane);
        var (best, least) = (plane, double.PositiveInfinity);
        foreach (var face in faces)
        {
            var own = Unit(face);
            var moved = corners.Max(corner => Apart(asked, own, corner));
            if (moved <= 2 * Mirrors.OnPlane && moved < least)
                (best, least) = (face, moved);
        }

        return best;
    }

    private static (double X, double Y, double Z, double D) Unit(PlaneR plane)
    {
        var (x, y, z) = plane.Normal.ToDoubles();
        var length = Math.Sqrt((x * x) + (y * y) + (z * z));
        return (x / length, y / length, z / length, plane.Offset.ToDouble() / length);
    }

    // The distance between the mirrored places of a corner about two planes.
    private static double Apart((double X, double Y, double Z, double D) a, (double X, double Y, double Z, double D) b, (double X, double Y, double Z) p)
    {
        var (s, t) = (2 * ((a.X * p.X) + (a.Y * p.Y) + (a.Z * p.Z) - a.D), 2 * ((b.X * p.X) + (b.Y * p.Y) + (b.Z * p.Z) - b.D));
        var (x, y, z) = ((s * a.X) - (t * b.X), (s * a.Y) - (t * b.Y), (s * a.Z) - (t * b.Z));
        return Math.Sqrt((x * x) + (y * y) + (z * z));
    }
}
