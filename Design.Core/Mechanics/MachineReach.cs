using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Exact;
using Design.Core.Queries;
using Design.Kernel;
using Design.Mechanics;
using Design.Mechanics.Air;
using Design.Mechanics.Ground;

namespace Design.Core.Mechanics;

// ADR-0809 item 3: no point of a moving part leaves a ball about the first joint that moves it. Joint is the place of the last joint before the part, and this place stays at
// most at Arm from Centre. In m. The ball is much larger than the travel: it only proves that a body far away is not touched.
internal sealed record MachineReach(Vector3D Centre, Vector3D Joint, double Arm)
{
    // The kernel draws a circle with flat facets inside it. With 8 facets or more, the circle is at most 8 % of its radius outside them.
    private const double ForFacets = 0.1;

    // The rounding of the sums.
    private const double ForRounding = 1 + 1e-9;

    // The part after one more joint, at a place, with a travel in m. A pivot has the travel 0.
    public static MachineReach After(MachineReach? before, Vector3D joint, double travel)
        => before is null ? new(joint, joint, travel) : new(before.Centre, joint, before.Arm + (joint - before.Joint).Length() + travel);

    // The box of the body at its place, or null when no shape gives one.
    public static (Vector3D Low, Vector3D High)? BoxOf(Document document, IGeometryBackend backend, BodyRecord body)
    {
        return PartOf(document, backend, body) is { } part ? BoxOf(part) : null;
    }

    // The shape for the high estimate of the air, or null when no shape gives one. The facets of a curve are inside it, so its surface gets more, as its box does.
    public static AirShape? AirOf(Document document, IGeometryBackend backend, BodyRecord body)
    {
        if (PartOf(document, backend, body) is not { } part || BoxOf(part) is not { } box)
            return null;
        var surface = part.Solid is { } solid ? LengthTolerance.Area(solid) * (MeasureTarget.HasCurve(solid) ? 1 + 2 * ForFacets : 1) : AreaOf(part.Mesh!);
        return surface > 0 && double.IsFinite(surface) ? new(surface * 1e-6, Corners(box)) : null;
    }

    private static double AreaOf(Tessellation mesh)
    {
        return mesh.Indices.Chunk(3).Sum(facet => (Point(facet[1]) - Point(facet[0])).Cross(Point(facet[2]) - Point(facet[0])).Length() / 2);
        Vector3D Point(uint at) => new(mesh.Positions[3 * at], mesh.Positions[3 * at + 1], mesh.Positions[3 * at + 2]);
    }

    private static CheckInterferenceQueryHandler.Part? PartOf(Document document, IGeometryBackend backend, BodyRecord body)
        => body.Fault is null ? CheckInterferenceQueryHandler.Prepare(document, backend, body).Part : null;

    private static (Vector3D Low, Vector3D High)? BoxOf(CheckInterferenceQueryHandler.Part part)
    {
        if (part.Solid is { } solid)
        {
            var (least, most) = CheckInterferenceQueryHandler.BoxOf(solid);
            var (from, to) = (At(least), At(most));
            var more = MeasureTarget.HasCurve(solid) ? (to - from).Length() * ForFacets : 0;
            return (from - new Vector3D(more, more, more), to + new Vector3D(more, more, more));
        }

        var points = part.Mesh!.Positions.Chunk(3).ToList();
        return points.Count == 0 ? null
            : (new Vector3D(points.Min(at => at[0]), points.Min(at => at[1]), points.Min(at => at[2])) * 1e-3, new Vector3D(points.Max(at => at[0]), points.Max(at => at[1]), points.Max(at => at[2])) * 1e-3);
    }

    public static Vector3D[] Corners((Vector3D Low, Vector3D High) box)
        => [.. from x in new[] { box.Low.X, box.High.X } from y in new[] { box.Low.Y, box.High.Y } from z in new[] { box.Low.Z, box.High.Z } select new Vector3D(x, y, z)];

    // The corners of the box of a ball, a wheel or a solid, in the unit of the shape.
    public static Vector3D[] Corners(SolidShape shape)
    {
        Vector3D[] axes = [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)];
        var low = axes.Select(shape.Lowest).ToList();
        var high = axes.Select(axis => -shape.Lowest(axis * -1)).ToList();
        return Corners((new(low[0], low[1], low[2]), new(high[0], high[1], high[2])));
    }

    private static Vector3D At(Vector3R point) => new Vector3D(point.X.ToDouble(), point.Y.ToDouble(), point.Z.ToDouble()) * 1e-3;

    // False only when the ball of the moving part does not come to the box of the other body. A box that is not known proves nothing.
    public static bool CanTouch((Vector3D Low, Vector3D High)? body, MachineReach reach, (Vector3D Low, Vector3D High)? part)
    {
        if (body is not { } still || part is not { } moving)
            return true;
        static double Most(double low, double high, double at) => Math.Max(Math.Abs(low - at), Math.Abs(high - at));
        static double Least(double low, double high, double at) => Math.Max(0, Math.Max(low - at, at - high));
        static Vector3D Of(Func<double, double, double, double> side, (Vector3D Low, Vector3D High) box, Vector3D at)
            => new(side(box.Low.X, box.High.X, at.X), side(box.Low.Y, box.High.Y, at.Y), side(box.Low.Z, box.High.Z, at.Z));
        return !(Of(Least, still, reach.Centre).Length() > (reach.Arm + Of(Most, moving, reach.Joint).Length()) * ForRounding);
    }
}
