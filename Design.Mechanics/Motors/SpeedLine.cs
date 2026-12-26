namespace Design.Mechanics.Motors;

// The largest effort of a motor at each speed, as a falling broken line (docs/design/sheets/pieces-reliees.md, section 3.8). A motor on a sheet with two
// numbers has two points: its blocked effort at the speed 0, and the effort 0 at its free speed. The points of a stepper can end above the effort 0: nobody
// then knows what comes after the last one. Efforts are in N.m or N, and speeds in rad/s or m/s.
public sealed class SpeedLine
{
    private readonly (double Speed, double Effort)[] points;

    public SpeedLine(params IReadOnlyList<(double Speed, double Effort)> points)
    {
        this.points = [.. points];
        var follow = points.Zip(points.Skip(1)).ToList();
        if (points.Count < 2 || points[0].Speed != 0 || !(points[^1].Effort >= 0) || !(points[0].Effort > 0) || !double.IsFinite(points[0].Effort + points[^1].Speed)
            || !follow.All(two => two.First.Speed < two.Second.Speed && two.First.Effort >= two.Second.Effort))
            throw new ArgumentException("A line starts at the speed 0. Its speeds rise, and its efforts fall and do not go below 0.", nameof(points));
    }

    public static SpeedLine Of(double stall, double free) => new((0, stall), (free, 0));

    public IReadOnlyList<(double Speed, double Effort)> Points => points;

    public double Stall => points[0].Effort;

    // The line comes to the effort 0, so it says what the motor does at each speed.
    public bool IsComplete => points[^1].Effort == 0;

    public double LastSpeed => points[^1].Speed;

    // The effort at a speed, and how much it falls for each unit of speed. The last part goes on: above its free speed, a motor brakes.
    public (double Effort, double Fall) At(double speed)
    {
        var last = 1;
        while (last < points.Length - 1 && points[last].Speed < speed)
            last++;
        var ((low, more), (high, less)) = (points[last - 1], points[last]);
        var fall = (more - less) / (high - low);
        return (more - fall * (speed - low), fall);
    }

    // The same line for a motor that has all its efforts and all its speeds times a number.
    public SpeedLine Times(double effort, double speed) => new([.. points.Select(point => (point.Speed * speed, point.Effort * effort))]);
}
