namespace ThreeDEngine.Core.Measuring;

// ADR-0234 items 2 and 3 (phase R40, TASK-0546, the answers Q1 A and Q2 A of 2026-12-11): the openings and the spacings of the
// selected body, from the boxes of the bodies in the space of the Document. A box is the faces of a body only when the body is
// not turned off the axes, so the caller gives only such bodies (AxisAligned). They are presentation (ADR-0007): nothing here
// reaches the log, and the code uses + - * / and comparisons only.
public static class Gaps
{
    // A box of one body.
    public sealed record Box(Guid Id, (double X, double Y, double Z) Min, (double X, double Y, double Z) Max);

    // One gap: its kind (Opening or Spacing), its axis, the two ends of its line on the two faces, its value, and the other body.
    public sealed record Gap(Dimensions.Kind Kind, Dimensions.Axis Along, (double X, double Y, double Z) From, (double X, double Y, double Z) To, double Value, Guid Other);

    // Two extents are equal, and a gap is more than zero, past this length of the Document.
    public const double Tolerance = 1e-6;

    // True when the rotation of the quaternion (w, x, y, z) of length 1 takes each axis of the body onto an axis of the Document:
    // each entry of its matrix is 0, 1 or -1 within the tolerance.
    public static bool AxisAligned(double w, double x, double y, double z)
    {
        const double close = 1e-9;
        double[] matrix =
        [
            1 - (2 * ((y * y) + (z * z))), 2 * ((x * y) - (z * w)), 2 * ((x * z) + (y * w)),
            2 * ((x * y) + (z * w)), 1 - (2 * ((x * x) + (z * z))), 2 * ((y * z) - (x * w)),
            2 * ((x * z) - (y * w)), 2 * ((y * z) + (x * w)), 1 - (2 * ((x * x) + (y * y))),
        ];
        foreach (var entry in matrix)
        {
            var size = entry < 0 ? -entry : entry;
            if (size > close && (size - 1 > close || 1 - size > close))
                return false;
        }

        return true;
    }

    // Item 2: on each side of the selected box along each axis, the opening to the nearest other box beyond it whose box overlaps
    // it in the two other axes, when the gap is more than zero. Item 3: when the selected body is a board, along its thin axis,
    // the spacing to the nearest equal box on each side that overlaps it in the two other axes. Openings come first, in the order
    // of the axes and of the sides (- then +), then the spacings.
    public static IReadOnlyList<Gap> Of(Box selected, IReadOnlyList<Box> others, bool board)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(others);
        var gaps = new List<Gap>();
        var candidates = others.Where(other => other.Id != selected.Id).ToList();
        foreach (var axis in new[] { Dimensions.Axis.X, Dimensions.Axis.Y, Dimensions.Axis.Z })
        {
            foreach (var side in new[] { -1, 1 })
            {
                Gap? nearest = null;
                foreach (var other in candidates)
                {
                    var value = side > 0 ? At(other.Min, axis) - At(selected.Max, axis) : At(selected.Min, axis) - At(other.Max, axis);
                    if (!(value > Tolerance) || Overlap(selected, other, axis) is not { } middle)
                        continue;
                    if (nearest is null || value < nearest.Value)
                    {
                        var from = With(middle, axis, side > 0 ? At(selected.Max, axis) : At(selected.Min, axis));
                        var to = With(middle, axis, side > 0 ? At(other.Min, axis) : At(other.Max, axis));
                        nearest = new Gap(Dimensions.Kind.Opening, axis, from, to, value, other.Id);
                    }
                }

                if (nearest is not null)
                    gaps.Add(nearest);
            }
        }

        if (board)
            gaps.AddRange(Spacings(selected, candidates));
        return gaps;
    }

    // Item 3: the spacings along the thin axis of a board. Each line runs from the near face of the selected board to the same face
    // of the other board, at a quarter of the overlap in the first other axis, so it does not lie on the line of an opening.
    private static IEnumerable<Gap> Spacings(Box selected, IReadOnlyList<Box> others)
    {
        var thin = Thin(selected);
        foreach (var side in new[] { -1, 1 })
        {
            Gap? nearest = null;
            foreach (var other in others)
            {
                if (!Equal(selected, other))
                    continue;
                var value = side > 0 ? At(other.Min, thin) - At(selected.Min, thin) : At(selected.Min, thin) - At(other.Min, thin);
                if (!(value > At(selected.Max, thin) - At(selected.Min, thin) - Tolerance) || Overlap(selected, other, thin) is not { } middle
                    || (nearest is not null && value >= nearest.Value))
                    continue;
                var first = Others(thin).First;
                var low = Math.Max(At(selected.Min, first), At(other.Min, first));
                var high = Math.Min(At(selected.Max, first), At(other.Max, first));
                var quarter = With(middle, first, low + ((high - low) / 4));
                nearest = new Gap(Dimensions.Kind.Spacing, thin, With(quarter, thin, At(selected.Min, thin)), With(quarter, thin, At(other.Min, thin)), value, other.Id);
            }

            if (nearest is not null)
                yield return nearest;
        }
    }

    // The axis of the smallest extent of a box; the first such axis when two are equal.
    public static Dimensions.Axis Thin(Box box)
    {
        ArgumentNullException.ThrowIfNull(box);
        var (dx, dy, dz) = (box.Max.X - box.Min.X, box.Max.Y - box.Min.Y, box.Max.Z - box.Min.Z);
        return dx <= dy && dx <= dz ? Dimensions.Axis.X : dy <= dz ? Dimensions.Axis.Y : Dimensions.Axis.Z;
    }

    // Two boxes of equal extents along each axis.
    private static bool Equal(Box a, Box b)
    {
        foreach (var axis in new[] { Dimensions.Axis.X, Dimensions.Axis.Y, Dimensions.Axis.Z })
        {
            var difference = (At(a.Max, axis) - At(a.Min, axis)) - (At(b.Max, axis) - At(b.Min, axis));
            if (difference > Tolerance || -difference > Tolerance)
                return false;
        }

        return true;
    }

    // The middle of the overlap of two boxes in the two axes other than the axis, with the middle of the first box along the axis,
    // or null when they do not overlap by more than the tolerance in one of the two axes.
    private static (double X, double Y, double Z)? Overlap(Box a, Box b, Dimensions.Axis axis)
    {
        var middle = ((a.Min.X + a.Max.X) / 2, (a.Min.Y + a.Max.Y) / 2, (a.Min.Z + a.Max.Z) / 2);
        var (first, second) = Others(axis);
        foreach (var other in new[] { first, second })
        {
            var low = Math.Max(At(a.Min, other), At(b.Min, other));
            var high = Math.Min(At(a.Max, other), At(b.Max, other));
            if (!(high - low > Tolerance))
                return null;
            middle = With(middle, other, (low + high) / 2);
        }

        return middle;
    }

    private static (Dimensions.Axis First, Dimensions.Axis Second) Others(Dimensions.Axis axis) => axis switch
    {
        Dimensions.Axis.X => (Dimensions.Axis.Y, Dimensions.Axis.Z),
        Dimensions.Axis.Y => (Dimensions.Axis.X, Dimensions.Axis.Z),
        _ => (Dimensions.Axis.X, Dimensions.Axis.Y),
    };

    private static double At((double X, double Y, double Z) point, Dimensions.Axis axis) => axis switch
    {
        Dimensions.Axis.X => point.X,
        Dimensions.Axis.Y => point.Y,
        _ => point.Z,
    };

    private static (double X, double Y, double Z) With((double X, double Y, double Z) point, Dimensions.Axis axis, double value) => axis switch
    {
        Dimensions.Axis.X => (value, point.Y, point.Z),
        Dimensions.Axis.Y => (point.X, value, point.Z),
        _ => (point.X, point.Y, value),
    };
}
