using Design.Values;

namespace Design.Electric;

// Two clamps of a wire that turn about one axis (docs/design/sheets/electronique.md, section 4.15). Lengths in mm, angles in radians. The angle goes
// from the first clamp to the second one about the axis, and Along is the distance between them along the axis.
public readonly record struct ClampTravel(double FirstToAxis, double SecondToAxis, double Along)
{
    public double Distance(double angle)
    {
        var (across, half) = (FirstToAxis - SecondToAxis, SineCosine.Of(angle / 2).Sine);
        return Math.Sqrt((across * across) + (4 * FirstToAxis * SecondToAxis * half * half) + (Along * Along));
    }

    // The distance has its extremes at the two ends and at each half turn between them.
    public (double Least, double Largest, double LargestAt) Extremes(double from, double to)
    {
        var (least, largest, at) = (double.PositiveInfinity, double.NegativeInfinity, from);
        List<double> angles = [from, to];
        for (var turn = Math.Ceiling(from / Math.PI); turn * Math.PI <= to; turn++)
            angles.Add(turn * Math.PI);
        foreach (var angle in angles)
        {
            var distance = Distance(angle);
            least = Math.Min(least, distance);
            if (distance > largest)
                (largest, at) = (distance, angle);
        }

        return (least, largest, at);
    }
}

public static class MovingWire
{
    // A travel that has no proof in a part of a quarter of a degree has none.
    private const double SmallestHalf = Math.PI / 1440;

    // The wire stays in the tube with this radius around the straight line between its clamps.
    public static double TubeRadius(double length, double distance) => Math.Sqrt(Math.Max(0, (length - distance) * (length + distance))) / 2;

    // The largest movement of a point between a calculated position and the middle of the step to the next one.
    public static double HiddenDistance(double toAxis, double step) => toAxis * step / 2;

    // The part of the travel from the first to the last angle with no proof, or null. The test gets a middle and half a width, and covers each angle between.
    public static (double From, double To)? Unproved(double from, double to, Func<double, double, bool> isProved)
    {
        return End(from, to, true) is { } first ? (first.From, End(from, to, false)!.Value.To) : null;

        (double From, double To)? End(double low, double high, bool isFirst)
        {
            var half = (high - low) / 2;
            if (isProved(low + half, half))
                return null;
            if (half <= SmallestHalf)
                return (low, high);
            var middle = low + half;
            return isFirst ? End(low, middle, true) ?? End(middle, high, true) : End(middle, high, false) ?? End(low, middle, false);
        }
    }
}
