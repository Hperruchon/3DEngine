using System.Globalization;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Making;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.Commands;

// ADR-0617 (row B6.6, TASK-1227): the numbers of a mirror. A placement is a turn and a move and never a mirror, so the mirror of an instance is
// in its shape: p' = R (H p) + t, with H the mirror about the plane through the origin of the shape with the normal of the record.
internal static class Mirrors
{
    // Item 3: the largest whole number that each double up to it holds.
    private const double Whole = 9007199254740992;

    public static PlaneR Plane(BodyDirection mirror) => new(Vector3R.FromDoubles(mirror.X, mirror.Y, mirror.Z), Rational.Zero);

    // Item 3: the copy of a body on the other side of a plane of the frame of its shape. H about a plane m . q = d of the project with q = R p + t
    // is R H' p + t + m 2 (d - m . t) / (m . m), with H' about R^T m. The turn stays, and the numbers of the offset stay exact until the last rounding.
    // A body that is a mirror already gives two mirrors, which are a turn: the copy is then no mirror.
    public static (BodyPlacement Placement, BodyDirection? Mirror) Copy(BodyRecord body, PlaneR plane)
    {
        var placement = Placements.Of(body);
        var m = Placements.Direction(placement, plane.Normal);
        var (dx, dy, dz) = (Placements.Offset(placement) + (m * (2 * plane.Offset / m.Dot(m)))).ToDoubles();
        var mirror = Stored(plane.Normal);
        if (body.Mirror is not { } first)
            return (placement with { Dx = dx + 0.0, Dy = dy + 0.0, Dz = dz + 0.0 }, mirror);

        // The turn from the first normal to the second one, taken two times: the quaternion of the two normals.
        var (a, b) = (Plane(first).Normal, Plane(mirror).Normal);
        var (w, v) = (a.Dot(b).ToDouble(), a.Cross(b));
        var (x, y, z) = v.ToDoubles();
        var turned = v.IsZero ? placement : Placements.Compose(placement, new BodyPlacement(w, x, y, z, 0, 0, 0));
        return (turned with { Dx = dx + 0.0, Dy = dy + 0.0, Dz = dz + 0.0 }, null);
    }

    // Item 3: the normal of a record. The length and the sign of a normal say nothing about a mirror, so the numbers become whole when they can, and the
    // first one that is not zero is positive: one plane has one normal, and one normal has one key.
    private static BodyDirection Stored(Vector3R normal)
    {
        Rational[] parts = [normal.X, normal.Y, normal.Z];
        var whole = parts.Select(part => part.Denominator).Aggregate((a, b) => a / System.Numerics.BigInteger.GreatestCommonDivisor(a, b) * b);
        var numbers = parts.Select(part => part.Numerator * (whole / part.Denominator)).ToArray();
        var common = numbers.Aggregate(System.Numerics.BigInteger.GreatestCommonDivisor);
        numbers = [.. numbers.Select(number => number / common * numbers.First(item => !item.IsZero).Sign)];
        if (numbers.All(number => System.Numerics.BigInteger.Abs(number) <= (System.Numerics.BigInteger)Whole))
            return new BodyDirection((double)numbers[0], (double)numbers[1], (double)numbers[2]);
        var first = parts.First(part => !part.IsZero);
        var (x, y, z) = (normal * (Rational.One / first)).ToDoubles();
        return new BodyDirection(x + 0.0, y + 0.0, z + 0.0);
    }

    // Item 4: the key of the mirrored shape of a source. It says the shape and the normal, so two copies with one normal share one solid.
    public static Guid Key(Guid source, BodyDirection mirror)
        => GeometryKeys.Derive(GeometryKeys.Named(string.Create(CultureInfo.InvariantCulture,
            $"mirror {BitConverter.DoubleToInt64Bits(mirror.X):x16} {BitConverter.DoubleToInt64Bits(mirror.Y):x16} {BitConverter.DoubleToInt64Bits(mirror.Z):x16}")), source);

    // Item 4: the key of the mirrored shape, with its solid in the backend. The reason tells why there is none.
    public static (Guid Key, string? Reason) Held(IGeometryBackend backend, Guid source, BodyDirection mirror)
    {
        var key = Key(source, mirror);
        if (IsHeld(backend, key))
            return (key, null);
        if (backend.TryGet<ISolidMeshOps>() is not { } mesh || backend.TryGet<ITessellationOps>() is not { } triangles)
            return (key, "the active backend does not implement ISolidMeshOps and ITessellationOps");
        try
        {
            Create(mesh, triangles, source, Plane(mirror), key);
            return (key, null);
        }
        catch (Exception ex)
        {
            return (key, $"the geometry backend cannot make the mirrored shape: {ex.Message}");
        }
    }

    private static bool IsHeld(IGeometryBackend backend, Guid key)
    {
        try
        {
            return backend.TryGet<IGeometryQuery>()?.GetBoundingBox(new BodyHandle(key)) is not null;
        }
        catch (Exception)
        {
            // A backend throws for a handle that it does not hold.
            return false;
        }
    }

    // The mirrored triangles of a solid as a new solid. Each triangle takes the opposite order, so it points out. A corner on the plane keeps its numbers,
    // so the two halves of a joined mirror share it bit for bit.
    public static void Create(ISolidMeshOps mesh, ITessellationOps ops, Guid source, PlaneR plane, Guid into)
    {
        var shape = ops.Tessellate(new BodyHandle(source));
        var (nx, ny, nz) = plane.Normal.ToDoubles();
        var offset = plane.Offset.ToDouble();
        var square = (nx * nx) + (ny * ny) + (nz * nz);
        var near = OnPlane * Math.Sqrt(square);
        var numbers = new Dictionary<(double, double, double), int>();
        var positions = new List<double>();
        var corners = new int[shape.Positions.Length / 3];
        for (var i = 0; i < corners.Length; i++)
        {
            var (x, y, z) = (shape.Positions[3 * i] + 0.0, shape.Positions[(3 * i) + 1] + 0.0, shape.Positions[(3 * i) + 2] + 0.0);
            if (!numbers.TryGetValue((x, y, z), out corners[i]))
            {
                numbers[(x, y, z)] = corners[i] = numbers.Count;
                var side = (nx * x) + (ny * y) + (nz * z) - offset;
                var step = Math.Abs(side) <= near ? 0 : 2 * side / square;
                positions.AddRange([x - (step * nx) + 0.0, y - (step * ny) + 0.0, z - (step * nz) + 0.0]);
            }
        }

        var triangles = new List<int>(shape.Indices.Length);
        for (var i = 0; i < shape.Indices.Length; i += 3)
        {
            var (a, b, c) = (corners[shape.Indices[i]], corners[shape.Indices[i + 1]], corners[shape.Indices[i + 2]]);
            if (a != b && b != c && c != a)
                triangles.AddRange([a, c, b]);
        }

        mesh.CreateSolid(new BodyHandle(into), positions.ToArray(), triangles.ToArray());
    }

    // Item 6: a corner is on the plane at this distance, in millimetres.
    public const double OnPlane = 0.000001;

    // The curves of the mirrored shape: the base as a point, the axis as a direction.
    public static SideCurve Curve(SideCurve curve, PlaneR plane) => curve with { Base = plane.Mirror(curve.Base), Axis = plane.MirrorDirection(curve.Axis) };

    public static KernelProjection.Placement Map(KernelProjection.Placement map, PlaneR plane) => map with
    {
        X = plane.MirrorDirection(map.X), Y = plane.MirrorDirection(map.Y), Z = plane.MirrorDirection(map.Z), Offset = plane.Mirror(map.Offset),
    };

    // Item 8: a direction of the source in the shape of the copy.
    public static BodyDirection Direction(BodyDirection direction, BodyDirection mirror)
    {
        var (x, y, z) = Plane(mirror).MirrorDirection(Vector3R.FromDoubles(direction.X, direction.Y, direction.Z)).ToDoubles();
        return new BodyDirection(x, y, z);
    }
}
