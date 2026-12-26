using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0283 (TASK-0630, finding E262 of the codebase review of 2026-11-29, answer 7 of the owner of 2026-12-20): the rule of the
// order of assembly for a convex prism in a passage of another body, such as a round pin in a through hole. The rule comes
// before the sweeps of the features. A sweep of a pin in its hole tests each facet of the pin against each facet of the hole,
// and passes the bound of work; the rule uses a few exact intersections of the kernel. Each test uses + - * / and comparisons on
// exact rationals.
internal static class PrismPassage
{
    // A convex solid whose faces are parallel or perpendicular to one axis of the Document, and whose vertices are all on its two
    // ends along that axis: the section (counter-clockwise in the coordinates (u, v) of the axis) and the two ends.
    internal sealed record Prism(int Axis, Rational Low, Rational High, IReadOnlyList<(Rational U, Rational V)> Section);

    // The result of the rule for one prism and one other body. Blocked gives, for each of the six directions of the order, if the
    // other body stops the prism in that direction. When Overlap is false, the other body never stops the prism along its axis,
    // and the distance of each stop is not known yet. When Overlap is true, the two bodies already share a volume, so each move
    // that Reach gives stops at the distance 0, as the sweep of the order also finds.
    internal sealed record Passage(bool[] Blocked, bool Overlap);

    // The prisms of the solid, one for each axis that fits: a box is a prism along each of the three (TASK-1650).
    internal static IReadOnlyList<Prism> PrismsOf(KernelSolid solid)
    {
        ArgumentNullException.ThrowIfNull(solid);
        var vertices = solid.Polygons.SelectMany(polygon => polygon.Vertices).Distinct().ToList();
        foreach (var polygon in solid.Polygons)
        {
            if (vertices.Any(w => polygon.Plane.Side(w) > 0))
                return [];
        }

        var prisms = new List<Prism>();
        for (var axis = 0; axis < 3; axis++)
        {
            var low = vertices.Min(w => Get(w, axis));
            var high = vertices.Max(w => Get(w, axis));
            if (!vertices.All(w => Get(w, axis) == low || Get(w, axis) == high))
                continue;
            if (!solid.Polygons.All(polygon => Parallel(polygon.Plane.Normal, axis) || Get(polygon.Plane.Normal, axis).IsZero))
                continue;
            prisms.Add(new Prism(axis, low, high, Hull([.. vertices.Select(w => Section(w, axis)).Distinct()])));
        }

        return prisms;
    }

    // The rule for the prism p of the body a and the other body q, or null when it does not apply. It applies when the section of
    // the prism, extended along its axis over both bodies, shares no volume with q: then q never stops the prism along its axis.
    // In each other direction q stops the prism when the volume that the prism sweeps up to the end of its reach shares a volume
    // with q. Reach gives the length of each move, or null when the boxes never meet. Work counts the intersections, and the rule
    // gives null with within false when the count passes the limit.
    internal static (Passage? Passage, bool Within) Of(
        Prism p,
        CheckAssemblyOrderQueryHandler.Part q,
        Func<int, Rational?> reach,
        CheckAssemblyOrderQueryHandler.Work work,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(p);
        ArgumentNullException.ThrowIfNull(q);
        ArgumentNullException.ThrowIfNull(reach);
        ArgumentNullException.ThrowIfNull(work);
        var (qLow, qHigh) = (Get(q.Low, p.Axis), Get(q.High, p.Axis));
        // ADR-0611 item 4: only the pairs of tiles whose boxes meet count.
        bool Count(KernelSolid moving) => work.Add(1 + ExactSweep.Features.Of(moving).Pairs(new Vector3R(0, 0, 0), q.Features));
        var column = Extrude(p.Section, p.Axis, qLow < p.Low ? qLow : p.Low, qHigh > p.High ? qHigh : p.High);
        var prism = Extrude(p.Section, p.Axis, p.Low, p.High);
        if (!Count(column))
            return (null, false);
        // A body that goes through the extended prism and not through the prism itself is before or behind it: the rule does not apply, and the sweeps
        // give the answer. This test needs no intersection.
        if (ExactSweep.Crosses(column, q.Features) && !ExactSweep.Crosses(prism, q.Features))
            return (null, true);
        var blocked = new bool[CheckAssemblyOrderQueryHandler.Directions.Length];
        if (CheckAssemblyOrderQueryHandler.ShareVolume(column, q.Tiles, ct))
        {
            // ADR-0283 item 4: a prism that already shares a volume with the other body, such as a round pin whose facets go
            // past the facets of its hole.
            if (!Count(prism))
                return (null, false);
            if (!CheckAssemblyOrderQueryHandler.ShareVolume(prism, q.Tiles, ct))
                return (null, true);
            for (var d = 0; d < blocked.Length; d++)
                blocked[d] = reach(d) is not null;
            return (new Passage(blocked, Overlap: true), true);
        }

        for (var d = 0; d < blocked.Length; d++)
        {
            var (_, axis, sign) = CheckAssemblyOrderQueryHandler.Directions[d];
            if (axis == p.Axis || reach(d) is not { } span)
                continue;
            ct.ThrowIfCancellationRequested();
            var step = Section(Unit(axis, sign) * span, p.Axis);
            var swept = Extrude(Hull([.. p.Section, .. p.Section.Select(s => (s.U + step.U, s.V + step.V))]), p.Axis, p.Low, p.High);
            if (!Count(swept))
                return (null, false);
            blocked[d] = CheckAssemblyOrderQueryHandler.ShareVolume(swept, q.Tiles, ct);
        }

        return (new Passage(blocked, Overlap: false), true);
    }

    // The convex hull of the points, counter-clockwise, with no point on a straight line between its neighbours (the monotone
    // chain of A. M. Andrew).
    internal static IReadOnlyList<(Rational U, Rational V)> Hull(IReadOnlyList<(Rational U, Rational V)> points)
    {
        var sorted = points.Distinct().OrderBy(p => p.U).ThenBy(p => p.V).ToList();
        if (sorted.Count < 3)
            return sorted;
        static Rational Turn((Rational U, Rational V) o, (Rational U, Rational V) a, (Rational U, Rational V) b)
            => ((a.U - o.U) * (b.V - o.V)) - ((a.V - o.V) * (b.U - o.U));
        var hull = new List<(Rational U, Rational V)>();
        foreach (var pass in new[] { sorted, Enumerable.Reverse(sorted).ToList() })
        {
            var start = hull.Count;
            foreach (var point in pass)
            {
                while (hull.Count >= start + 2 && Turn(hull[^2], hull[^1], point).Sign <= 0)
                    hull.RemoveAt(hull.Count - 1);
                hull.Add(point);
            }

            hull.RemoveAt(hull.Count - 1);
        }

        return hull;
    }

    // The prism of a section from low to high along the axis.
    private static KernelSolid Extrude(IReadOnlyList<(Rational U, Rational V)> section, int axis, Rational low, Rational high)
    {
        var (u, v, n) = Frame(axis);
        return KernelSolid.Extrude(
            Guid.Empty,
            [.. section.Select(s => new ProfileVertex(s.U, s.V, Guid.Empty))],
            n * low,
            u,
            v,
            n,
            high - low);
    }

    // The coordinates (u, v) of a point across the axis: (y, z) for x, (z, x) for y and (x, y) for z.
    private static (Rational U, Rational V) Section(Vector3R w, int axis)
        => axis == 0 ? (w.Y, w.Z) : axis == 1 ? (w.Z, w.X) : (w.X, w.Y);

    private static (Vector3R U, Vector3R V, Vector3R N) Frame(int axis) => (Unit((axis + 1) % 3, 1), Unit((axis + 2) % 3, 1), Unit(axis, 1));

    private static Vector3R Unit(int axis, int sign)
    {
        var (zero, one) = (Rational.Zero, sign > 0 ? Rational.One : -Rational.One);
        return axis == 0 ? new(one, zero, zero) : axis == 1 ? new(zero, one, zero) : new(zero, zero, one);
    }

    private static bool Parallel(Vector3R normal, int axis)
        => Enumerable.Range(0, 3).All(other => other == axis || Get(normal, other).IsZero);

    private static Rational Get(Vector3R v, int axis) => axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;
}
