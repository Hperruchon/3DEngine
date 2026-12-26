using System.Numerics;
using Design.Core.Mechanics;

namespace Client.App;

// Row S7.15 (TASK-0834): the drawing of the motion that the calculation found on the floor, between two of its instants.
internal static class WalkPlay
{
    public static IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, Vector3 Shift)> Poses(FloorMotion motion, double time)
    {
        var at = IndexOf(motion, time);
        var (one, two) = (motion.Instants[at], motion.Instants[Math.Min(at + 1, motion.Instants.Count - 1)]);
        var part = two.Time > one.Time ? Math.Clamp((time - one.Time) / (two.Time - one.Time), 0, 1) : 0;
        return motion.Bodies.Index().ToDictionary(body => body.Item, body => Between(one.Places[body.Index], two.Places[body.Index], part));
    }

    public static FloorInstant At(FloorMotion motion, double time) => motion.Instants[IndexOf(motion, time)];

    // The last instant that is not after the time.
    private static int IndexOf(FloorMotion motion, double time)
    {
        var (low, high) = (0, motion.Instants.Count - 1);
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            (low, high) = motion.Instants[middle].Time <= time ? (middle, high) : (low, middle - 1);
        }

        return low;
    }

    // Two instants are 10 ms apart, so a straight line between the two turns is near enough for a drawing.
    private static (SessionMotion.Quaterniond Turn, Vector3 Shift) Between(BodyPlace one, BodyPlace two, double part)
    {
        var (a, b, shift) = (one.Turn, two.Turn, one.Shift + (two.Shift - one.Shift) * part);
        var side = (a.W * b.W) + (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z) < 0 ? -part : part;
        var (w, x, y, z) = (Mix(a.W, b.W), Mix(a.X, b.X), Mix(a.Y, b.Y), Mix(a.Z, b.Z));
        var size = Math.Sqrt((w * w) + (x * x) + (y * y) + (z * z));
        return (new(w / size, x / size, y / size, z / size), new((float)shift.X, (float)shift.Y, (float)shift.Z));

        double Mix(double from, double to) => ((1 - part) * from) + (side * to);
    }
}
