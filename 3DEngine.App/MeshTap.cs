using Engine.Contracts;
using ThreeDEngine.Core.Picking;

namespace ThreeDEngine.Desktop;

// ADR-0212 items 3 and 6 (phase R36, TASK-0520): the connector of a mesh body from the taps of a person, in the form of K26:
// a mode, "frame" or "rim", and three points in the frame of the body. The window is presentation (ADR-0007); the command records
// the nine numbers only. Each step uses + - * / and sqrt only.
internal sealed record MeshConnector(string Mode, (double X, double Y, double Z) P1, (double X, double Y, double Z) P2, (double X, double Y, double Z) P3)
{
    public const string Frame = "frame";
    public const string Rim = "rim";
}

// One tap on a mesh body, in the frame of the body: the point, and the direction from the point to the eye (the ray reversed).
internal readonly record struct MeshTapPoint((double X, double Y, double Z) Point, (double X, double Y, double Z) Eye);

internal static class MeshTap
{
    // Item 3: the point of the scene in the frame of the body: a point p of the shape is at R·p + t (BodyPlacement), so p is
    // R⁻¹·(point − t), and R⁻¹ is the turn by the conjugate of the unit quaternion.
    public static (double X, double Y, double Z) ToBody(BodyPlacement placement, (double X, double Y, double Z) point)
        => DirectionToBody(placement, (point.X - placement.Dx, point.Y - placement.Dy, point.Z - placement.Dz));

    // Item 3: a direction of the scene in the frame of the body, with no offset.
    public static (double X, double Y, double Z) DirectionToBody(BodyPlacement placement, (double X, double Y, double Z) direction)
    {
        var (w, x, y, z) = (placement.Qw, placement.Qx, placement.Qy, placement.Qz);
        var length = Math.Sqrt((w * w) + (x * x) + (y * y) + (z * z));
        if (length != 1.0)
            (w, x, y, z) = (w / length, x / length, y / length, z / length);
        return TurnHandle.Rotate((w, -x, -y, -z), direction);
    }

    // Items 5 and 6: the tap in the frame of the body, with the direction to the eye of the scene.
    public static MeshTapPoint Of(PickHit hit, BodyPlacement placement, (double X, double Y, double Z) eye)
        => new(ToBody(placement, hit.Point), DirectionToBody(placement, eye));

    // Item 3 (Q2 A): the connector of the mode "frame" of a tap: the tap point, the normal of the tapped triangle turned to the
    // eye, and the first corner of the triangle for U, each in the frame of the body.
    public static MeshConnector Frame(PickHit hit, BodyPlacement placement)
    {
        return new MeshConnector(MeshConnector.Frame, ToBody(placement, hit.Point), DirectionToBody(placement, hit.Normal), ToBody(placement, hit.Corner));
    }

    // Items 5 and 6 (Q1 A): the connector of the mode "rim" of three taps. The order of the points gives the normal by the
    // right-hand rule of K26; when that normal points away from the sum of the directions to the eye of the three taps, the
    // second and the third point change places, so the normal points to the side that the person sees. The directions to the
    // eye and not the normals of the triangles: a tap on the wall of a hole has a normal at a right angle to the rim.
    public static MeshConnector Rim(MeshTapPoint first, MeshTapPoint second, MeshTapPoint third)
    {
        var (p1, p2, p3) = (first.Point, second.Point, third.Point);
        var (a, b) = (Minus(p2, p1), Minus(p3, p1));
        var m = ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
        var seen = (first.Eye.X + second.Eye.X + third.Eye.X, first.Eye.Y + second.Eye.Y + third.Eye.Y, first.Eye.Z + second.Eye.Z + third.Eye.Z);
        var facing = (m.Item1 * seen.Item1) + (m.Item2 * seen.Item2) + (m.Item3 * seen.Item3);
        return facing < 0 ? new MeshConnector(MeshConnector.Rim, p1, p3, p2) : new MeshConnector(MeshConnector.Rim, p1, p2, p3);
    }

    private static (double X, double Y, double Z) Minus((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);
}
