using ThreeDEngine.Core.Models;

namespace ThreeDEngine.Core.Picking;

// A ray in the space of the scene: an origin and a direction of length 1.
public readonly record struct Ray((double X, double Y, double Z) Origin, (double X, double Y, double Z) Direction);

// The triangles of one body, as the desktop holds them for a pick: the positions of the
// tessellation in double precision, three values for each vertex, and three indices for each
// triangle. A hidden body is not picked (ADR-0029 item 3).
public sealed record PickBody(Guid Id, double[] Positions, uint[] Indices, bool Visible);

// The body that a ray hits first, and the distance from the origin of the ray to the hit. ADR-0053 item 5 (phase K0i,
// TASK-0171): the point of the hit, and the normal of length 1 of the hit triangle, turned toward the origin of the ray,
// so the order of the vertices of the tessellation does not matter.
public readonly record struct PickHit(Guid Id, double Distance)
{
    public (double X, double Y, double Z) Point { get; init; }

    public (double X, double Y, double Z) Normal { get; init; }

    // ADR-0212 item 3 (phase R36, TASK-0520): the first corner of the hit triangle, in the order of the vertices of the
    // tessellation, for the direction U of the connector of a tap on a mesh body.
    public (double X, double Y, double Z) Corner { get; init; }
}

// The pick of the desktop (ADR-0029 item 1, TASK-0086): the ray of a pixel, and the nearest
// visible body that it hits. It needs no GPU, so a test reads it. A pick is presentation: it
// does not enter the log, only the identifier of the body that a later command names does.
public static class Picker
{
    // The ray from the eye of the camera through a point of a picture of this size in pixels,
    // with x to the right and y down, as the samples of the window give it. It agrees with
    // Camera.View and Camera.Projection: the centre of the picture gives the direction of the
    // target.
    public static Ray RayThrough(Camera camera, double x, double y, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(camera);
        if (!(width > 0 && height > 0))
            throw new ArgumentOutOfRangeException(nameof(width), "A picture has a positive size.");

        var eye = camera.Eye();
        // ADR-0137 item 3 (phase R21a, TASK-0369): the axes of the camera, as Camera.View takes them.
        var (right, up, forward) = camera.Axes();

        var tanHalf = Math.Tan(camera.FieldOfViewDegrees * Math.PI / 360.0);
        var aspect = width / height;
        // ADR-0140 item 1 (phase R21c, TASK-0372): the centre of the picture is at the shift of the camera.
        var nx = (2 * x / width - 1 - camera.Shift.X) * tanHalf * aspect;
        var ny = (1 - 2 * y / height - camera.Shift.Y) * tanHalf;

        // A flat view has no perspective: each ray goes along the forward direction, from the point of the plane of the eye
        // under the pixel, at the scale of the target.
        if (camera.Flat is not null)
        {
            var (sx, sy) = (nx * camera.ScaleDistance, ny * camera.ScaleDistance);
            return new Ray((eye.X + right.X * sx + up.X * sy, eye.Y + right.Y * sx + up.Y * sy, eye.Z + right.Z * sx + up.Z * sy), forward);
        }

        var direction = Normal((
            forward.X + right.X * nx + up.X * ny,
            forward.Y + right.Y * nx + up.Y * ny,
            forward.Z + right.Z * nx + up.Z * ny));
        return new Ray(eye, direction);
    }

    // The nearest visible body that the ray hits in front of its origin, or null. Each face
    // counts, so the inside of an open mesh is a hit too.
    public static PickHit? Nearest(Ray ray, IEnumerable<PickBody> bodies)
    {
        ArgumentNullException.ThrowIfNull(bodies);
        PickHit? nearest = null;

        foreach (var body in bodies)
        {
            if (!body.Visible)
                continue;

            for (var i = 0; i + 2 < body.Indices.Length; i += 3)
            {
                var (a, b, c) = (Vertex(body, body.Indices[i]), Vertex(body, body.Indices[i + 1]), Vertex(body, body.Indices[i + 2]));
                if (Hit(ray, a, b, c) is { } distance && (nearest is null || distance < nearest.Value.Distance))
                {
                    var normal = Normal(Cross(Minus(b, a), Minus(c, a)));
                    if (Dot(normal, ray.Direction) > 0)
                        normal = (-normal.X, -normal.Y, -normal.Z);
                    nearest = new PickHit(body.Id, distance)
                    {
                        Point = (ray.Origin.X + (distance * ray.Direction.X), ray.Origin.Y + (distance * ray.Direction.Y), ray.Origin.Z + (distance * ray.Direction.Z)),
                        Normal = normal,
                        Corner = a,
                    };
                }
            }
        }

        return nearest;
    }

    // ADR-0034 item 2: the position (x, y) in the frame of a plane where the ray meets it, or null
    // when the ray is parallel to the plane or meets it behind its origin. The plane goes through
    // origin and has the axes u and v, of length 1 and at a right angle; its normal is u × v. It
    // uses + - * / only. The position is a number of a command, as a value of the pad is: the log
    // never holds the ray.
    public static (double X, double Y)? OnPlane(Ray ray, (double X, double Y, double Z) origin, (double X, double Y, double Z) u, (double X, double Y, double Z) v)
    {
        const double Parallel = 1e-9;
        var normal = Cross(u, v);
        var facing = Dot(ray.Direction, normal);
        if (Math.Abs(facing) < Parallel)
            return null;

        var t = Dot(Minus(origin, ray.Origin), normal) / facing;
        if (!(t > 0))
            return null;

        var offset = Minus((ray.Origin.X + t * ray.Direction.X, ray.Origin.Y + t * ray.Direction.Y, ray.Origin.Z + t * ray.Direction.Z), origin);
        return (Dot(offset, u), Dot(offset, v));
    }

    // The distance along the ray to a triangle, or null: the method of Möller and Trumbore.
    private static double? Hit(Ray ray, (double X, double Y, double Z) a, (double X, double Y, double Z) b, (double X, double Y, double Z) c)
    {
        const double Epsilon = 1e-12;
        var edge1 = Minus(b, a);
        var edge2 = Minus(c, a);
        var p = Cross(ray.Direction, edge2);
        var determinant = Dot(edge1, p);
        if (Math.Abs(determinant) < Epsilon)
            return null;

        var inverse = 1 / determinant;
        var s = Minus(ray.Origin, a);
        var u = Dot(s, p) * inverse;
        if (u < 0 || u > 1)
            return null;

        var q = Cross(s, edge1);
        var v = Dot(ray.Direction, q) * inverse;
        if (v < 0 || u + v > 1)
            return null;

        var t = Dot(edge2, q) * inverse;
        return t > Epsilon ? t : null;
    }

    private static (double X, double Y, double Z) Vertex(PickBody body, uint index)
        => (body.Positions[3 * index], body.Positions[3 * index + 1], body.Positions[3 * index + 2]);

    private static (double X, double Y, double Z) Minus((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => (a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    private static (double X, double Y, double Z) Normal((double X, double Y, double Z) v)
    {
        var length = Math.Sqrt(Dot(v, v));
        return (v.X / length, v.Y / length, v.Z / length);
    }
}
