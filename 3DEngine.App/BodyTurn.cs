using Engine.Contracts;
using ThreeDEngine.Core.Models;

namespace ThreeDEngine.Desktop;

// ADR-0202 items 1 and 2 (phase R27, TASK-0503): the turn of a body that no joint holds. The window is presentation (ADR-0007), so
// the pad takes an angle in degrees; the command PlaceBody records the seven numbers of the new placement only (CLAUDE.md,
// determinism rule 2). The axis is the axis x, y or z of the Document that is nearest to the direction of the view, and the turn
// is about the line of that axis through the centre of the box of the body, so the body stays in its place on the screen.
internal static class BodyTurn
{
    // The names of the three axes of the Document, in the order of their index.
    public static readonly IReadOnlyList<string> AxisNames = ["x", "y", "z"];

    // Item 2: the index of the axis of the Document nearest to the direction of the view: the part of the forward direction with
    // the largest size. Two equal parts give the first of them.
    public static int ViewAxis(Camera camera)
    {
        ArgumentNullException.ThrowIfNull(camera);
        var (_, _, forward) = camera.Axes();
        double[] parts = [Math.Abs(forward.X), Math.Abs(forward.Y), Math.Abs(forward.Z)];
        var best = 0;
        for (var i = 1; i < parts.Length; i++)
        {
            if (parts[i] > parts[best])
                best = i;
        }

        return best;
    }

    // Item 2: the cosine and the sine of half the angle. A whole number of quarter turns gives exact numbers: the square root of
    // one half is the one correct result of sqrt on each platform. An angle that is a whole turn, or that is not finite, gives null.
    public static (double Cos, double Sin)? Half(double degrees)
    {
        if (!double.IsFinite(degrees))
            return null;
        var turn = degrees % 360.0;
        if (turn < 0)
            turn += 360.0;
        if (turn == 0)
            return null;
        var half = Math.Sqrt(0.5);
        return turn switch
        {
            90.0 => (half, half),
            180.0 => (0.0, 1.0),
            270.0 => (-half, half),
            _ => (Math.Cos(turn * Math.PI / 360.0), Math.Sin(turn * Math.PI / 360.0)),
        };
    }

    // Item 2: the placement after a turn of the body by the angle about the axis through the centre. A point p of the shape is at
    // R·p + t (BodyPlacement); after the turn T about the centre c it is at T·(R·p + t - c) + c, so the new turn is the product
    // T R and the new offset is T·(t - c) + c. The new quaternion has the length 1. Null when the turn changes nothing.
    public static BodyPlacement? Turned(BodyPlacement placement, (double X, double Y, double Z) centre, int axis, double degrees)
    {
        if (axis is < 0 or > 2 || Half(degrees) is not { } half)
            return null;
        var (tw, tx, ty, tz) = (half.Cos, axis == 0 ? half.Sin : 0.0, axis == 1 ? half.Sin : 0.0, axis == 2 ? half.Sin : 0.0);
        var (w, x, y, z) = Unit(placement.Qw, placement.Qx, placement.Qy, placement.Qz);

        var qw = (tw * w) - (tx * x) - (ty * y) - (tz * z);
        var qx = (tw * x) + (tx * w) + (ty * z) - (tz * y);
        var qy = (tw * y) - (tx * z) + (ty * w) + (tz * x);
        var qz = (tw * z) + (tx * y) - (ty * x) + (tz * w);
        (qw, qx, qy, qz) = Unit(qw, qx, qy, qz);

        var moved = Rotate((tw, tx, ty, tz), (placement.Dx - centre.X, placement.Dy - centre.Y, placement.Dz - centre.Z));
        return new BodyPlacement(qw, qx, qy, qz, moved.X + centre.X, moved.Y + centre.Y, moved.Z + centre.Z);
    }

    // The quaternion divided by its length, as Geometry.Rotation.FromQuaternion reads it.
    private static (double W, double X, double Y, double Z) Unit(double w, double x, double y, double z)
    {
        var length = Math.Sqrt((w * w) + (x * x) + (y * y) + (z * z));
        return length == 1.0 ? (w, x, y, z) : (w / length, x / length, y / length, z / length);
    }

    // The turn of a point by a unit quaternion: v + 2w (u × v) + 2 u × (u × v).
    private static (double X, double Y, double Z) Rotate((double W, double X, double Y, double Z) q, (double X, double Y, double Z) v)
    {
        var cx = (q.Y * v.Z) - (q.Z * v.Y);
        var cy = (q.Z * v.X) - (q.X * v.Z);
        var cz = (q.X * v.Y) - (q.Y * v.X);
        var dx = (q.Y * cz) - (q.Z * cy);
        var dy = (q.Z * cx) - (q.X * cz);
        var dz = (q.X * cy) - (q.Y * cx);
        return (v.X + (2 * ((q.W * cx) + dx)), v.Y + (2 * ((q.W * cy) + dy)), v.Z + (2 * ((q.W * cz) + dz)));
    }
}
