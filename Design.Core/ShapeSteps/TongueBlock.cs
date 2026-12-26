using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0315 item 2 (row B5.12, TASK-0693): one block of a tongue or of a groove, along the axes of its body. Item is the item of its edge.
internal sealed record TongueBlock(Vector3R Min, Vector3R Max, Guid Item)
{
    public static Rational On(Vector3R point, int axis) => axis switch { 0 => point.X, 1 => point.Y, _ => point.Z };

    public static Vector3R Unit(int axis, int sign = 1) => new(axis == 0 ? sign : 0, axis == 1 ? sign : 0, axis == 2 ? sign : 0);

    // The corners in any order.
    public static TongueBlock Of(Vector3R a, Vector3R b, Guid item)
    {
        static Rational Low(Rational x, Rational y) => x < y ? x : y;
        return new(new(Low(a.X, b.X), Low(a.Y, b.Y), Low(a.Z, b.Z)), new(-Low(-a.X, -b.X), -Low(-a.Y, -b.Y), -Low(-a.Z, -b.Z)), item);
    }

    // The block of another plane at one side: the side goes to the value.
    public TongueBlock To(int axis, int sign, Rational value)
    {
        var from = sign > 0 ? Max : Min;
        var moved = from + (Unit(axis) * (value - On(from, axis)));
        return sign > 0 ? this with { Max = moved } : this with { Min = moved };
    }

    public Rational Side(int axis, int sign) => On(sign > 0 ? Max : Min, axis);

    // The slab that touches the block at one side.
    public TongueBlock Beside(int axis, int sign, Rational depth, Grid grid)
        => To(axis, sign, grid.Snap(axis, Side(axis, sign) + (sign * depth))).To(axis, -sign, Side(axis, sign));

    public TongueBlock Snapped(Grid grid)
    {
        Vector3R Snap(Vector3R p) => new(grid.Snap(0, p.X), grid.Snap(1, p.Y), grid.Snap(2, p.Z));
        return this with { Min = Snap(Min), Max = Snap(Max) };
    }

    public KernelSolid Solid(Guid feature, Func<string, string>? names = null)
    {
        var size = Max - Min;
        return KernelSolid.Box(feature, size.X, size.Y, size.Z).Translate((Min + Max) * new Rational(1, 2))
            .Retagged(tag => new FaceTag(feature, names?.Invoke(tag.Element) ?? tag.Element, Item));
    }

    public static Vector3R Centre(IEnumerable<Vector3R> points)
    {
        var all = points.Select(point => Of(point, point, Guid.Empty)).Aggregate((a, b) => a.Around(b));
        return (all.Min + all.Max) * new Rational(1, 2);
    }

    // The block that holds the two.
    public TongueBlock Around(TongueBlock other)
    {
        var block = this;
        for (var axis = 0; axis < 3; axis++)
        {
            foreach (var sign in (int[])[1, -1])
            {
                if ((other.Side(axis, sign) - block.Side(axis, sign)).Sign == sign)
                    block = block.To(axis, sign, other.Side(axis, sign));
            }
        }

        return block;
    }

    // Item 3: the coordinates of the corners of a body. A side of a block that the rounding of a double moved goes back to the face of the body.
    internal sealed class Grid(KernelSolid solid)
    {
        private static readonly Rational Near = new(1, 1_000_000);

        private readonly Rational[][] _planes = [.. Enumerable.Range(0, 3).Select(axis => solid.Polygons.SelectMany(face => face.Vertices).Select(point => On(point, axis)).Distinct().ToArray())];

        public Rational Snap(int axis, Rational value)
        {
            var best = value;
            var least = Near;
            foreach (var plane in _planes[axis])
            {
                var distance = plane > value ? plane - value : value - plane;
                if (distance <= least)
                    (best, least) = (plane, distance);
            }

            return best;
        }
    }

    // Item 8: the backend joins each block to the body or cuts it, one after another.
    public static (Action<Guid, Guid>? Run, string? Missing) Calls(IGeometryBackend backend, IReadOnlyList<KernelSolid> blocks, bool cut)
    {
        if (backend.TryGet<ISolidMeshOps>() is not { } mesh)
            return (null, "the active backend does not implement ISolidMeshOps");
        if (backend.TryGet<IBooleanOps>() is not { } boolean)
            return (null, "the active backend does not implement IBooleanOps");
        return ((source, result) =>
        {
            BodyHandle Key(string part, int index) => new(GeometryKeys.Derive(result, new Guid($"b51293a7-0c4e-4f18-8a26-93d5e1c0{part}{index:d3}")));
            var from = new BodyHandle(source);
            for (var i = 0; i < blocks.Count; i++)
            {
                var (positions, triangles) = HollowShape.Mesh(blocks[i]);
                mesh.CreateSolid(Key("a", i), positions, triangles);
                var to = i + 1 == blocks.Count ? new BodyHandle(result) : Key("b", i);
                if (cut)
                    boolean.Subtract(to, from, Key("a", i));
                else
                    boolean.Union(to, from, Key("a", i));
                from = to;
            }
        }, null);
    }
}
