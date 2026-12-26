using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Queries;

namespace Client.App;

// Row B2.17 (TASK-0684): the place of an origin and its three directions. The project has its own, and a flat face has one: Z leaves the face, X is level when
// the part is not turned, and the three turn with the part.
internal sealed record AxesPlace(DatumPoint At, DatumPoint X, DatumPoint Y, DatumPoint Z)
{
    public static readonly AxesPlace Project = new(new(0, 0, 0), new(1, 0, 0), new(0, 1, 0), new(0, 0, 1));

    // Null for a face that is not flat.
    public static AxesPlace? On(FaceEntry face, BodyPlacement placement)
    {
        if (face.Normal is not { } normal || face.Outline.Count == 0)
            return null;
        var turned = Turned(placement);
        var z = Unit(new(normal.X, normal.Y, normal.Z));
        // The level direction of the face in the part, or the axis X of the part on a level face.
        var level = Cross(turned.Z, z);
        var x = Unit(Dot(level, level) > 1e-12 ? level : turned.X);
        var axes = new AxesPlace(new(0, 0, 0), x, Cross(z, x), z);
        return axes with { At = Middle(face.Outline, axes) };
    }

    // The middle of the extent of some lines along the axes of a part or of a face.
    public static DatumPoint Middle(IReadOnlyList<FaceSegment> lines, AxesPlace axes)
    {
        double Along(DatumPoint axis)
        {
            var on = lines.SelectMany(line => new[] { Dot(line.Start, axis), Dot(line.End, axis) }).ToList();
            return (on.Min() + on.Max()) / 2;
        }

        var (x, y, z) = (Along(axes.X), Along(axes.Y), Along(axes.Z));
        return new((axes.X.X * x) + (axes.Y.X * y) + (axes.Z.X * z), (axes.X.Y * x) + (axes.Y.Y * y) + (axes.Z.Y * z), (axes.X.Z * x) + (axes.Y.Z * y) + (axes.Z.Z * z));
    }

    // The axes of a part at its placement.
    public static AxesPlace Turned(BodyPlacement placement)
        => Rotation.FromQuaternion(placement.Qw, placement.Qx, placement.Qy, placement.Qz) is { } turn
            ? new(new(0, 0, 0), new(turn.Xx, turn.Xy, turn.Xz), new(turn.Yx, turn.Yy, turn.Yz), new(turn.Zx, turn.Zy, turn.Zz)) : Project;

    // A point of the project from this origin, to a tenth, with no minus zero.
    public (double X, double Y, double Z) Read(DatumPoint point)
    {
        var from = new DatumPoint(point.X - At.X, point.Y - At.Y, point.Z - At.Z);
        double Along(DatumPoint axis) => Math.Round(Dot(from, axis), 1, MidpointRounding.AwayFromZero) + 0.0;
        return (Along(X), Along(Y), Along(Z));
    }

    public static double Dot(DatumPoint a, DatumPoint b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static DatumPoint Cross(DatumPoint a, DatumPoint b) => new((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    private static DatumPoint Unit(DatumPoint a)
    {
        var length = Math.Sqrt(Dot(a, a));
        return new(a.X / length, a.Y / length, a.Z / length);
    }
}
