using Design.Mechanics.Motion;

namespace Design.Mechanics.Motors;

// What the program wants from one motor, part after part (docs/design/sheets/pieces-reliees.md, section 3.11). A move has three equal parts of time: it
// speeds up, it goes at one speed, it brakes. The last part has no end: the motor holds the place, keeps the speed or stays released.
// Each instant is known before the calculation. A program that waits for a sensor gives the instant of the touch (ADR-0415), and one that waits for a late
// part is not here.
public sealed class JointOrder
{
    private enum Kind
    {
        Place,
        Speed,
        Released,
    }

    // From and To are places. For a speed, To is the speed. Enters and Leaves are the speeds at the two ends of a part that turns with its place known: the
    // speed changes evenly between them. Reverses: the joint rests at the end only to change its direction, and no order ends there.
    private sealed record Part(double Start, double End, Kind Kind, double From, double To, double Enters = 0, double Leaves = 0, bool Reverses = false);

    private readonly Part[] parts;

    private JointOrder(params Part[] parts) => this.parts = parts;

    public static JointOrder Hold(double place) => new(new Part(0, 0, Kind.Place, place, place));

    // "Va à".
    public JointOrder GoTo(double place, double duration)
    {
        if (parts[^1].Kind != Kind.Place || Turns)
            throw new InvalidOperationException("After a speed or a release, nobody knows the place where the move starts.");
        return Then(duration, Kind.Place, parts[^1].To, place);
    }

    // A joint that turns goes on.
    public JointOrder Wait(double duration) => Turns ? TurnTo(parts[^1].Leaves, duration) : GoTo(parts[^1].To, duration);

    // The joint turns at the end of the last part, and it goes on after it.
    public bool Turns => parts[^1].Leaves != 0;

    // "Tourne à", then "arrête" with the speed 0. The motor follows a place in time, so its lag is known (ADR-0415). A change of direction is cut where the joint
    // rests: between two instants, a joint goes one way.
    public JointOrder TurnTo(double speed, double duration)
    {
        var last = parts[^1];
        if (last.Kind != Kind.Place)
            throw new InvalidOperationException("After a speed or a release, nobody knows the place where the turn starts.");
        var toRest = last.Leaves * speed < 0 ? duration * (last.Leaves / (last.Leaves - speed)) : 0;
        // A rest that has the same double as an end of the order is not cut.
        if (last.End + toRest > last.End && last.End + toRest < last.End + duration)
        {
            var rests = TurnTo(0, toRest);
            rests.parts[^1] = rests.parts[^1] with { Reverses = true };
            return rests.TurnTo(speed, duration - toRest);
        }

        if (last.Leaves == 0 && speed == 0)
            return GoTo(last.To, duration);
        var next = Then(duration, Kind.Place, last.To, last.To + (last.Leaves + speed) / 2 * duration);
        next.parts[^1] = next.parts[^1] with { Enters = last.Leaves, Leaves = speed };
        return next;
    }

    // The motor keeps a speed, and nobody knows the place.
    public JointOrder Turn(double speed, double duration) => Then(duration, Kind.Speed, 0, speed);

    // "Relâche": the motor gives nothing, and its friction and its rotor stay.
    public JointOrder Release(double duration) => Then(duration, Kind.Released, 0, 0);

    private JointOrder Then(double duration, Kind kind, double from, double to)
    {
        if (!(duration > 0 && double.IsFinite(duration + to)))
            throw new ArgumentException("An order takes more than 0 s, and it has a number.");
        return new([.. parts, new(parts[^1].End, parts[^1].End + duration, kind, from, to)]);
    }

    // The instants when the order changes at once. Each one must be the limit of a step.
    public IEnumerable<double> Instants => parts.SelectMany(part => Moves(part)
        ? new[] { part.Start + (part.End - part.Start) / 3, part.Start + (part.End - part.Start) / 3 * 2, part.End } : [part.End]).Where(time => time > 0);

    // The planned ends of the moves and of the turns: the joint comes to rest.
    public IEnumerable<double> Ends => parts.Where(part => Moves(part) || (Runs(part) && part.Leaves == 0 && !part.Reverses)).Select(part => part.End);

    public double LargestAcceleration => parts.Where(part => Moves(part) || Runs(part)).Select(part => Math.Abs(AccelerationOf(part))).DefaultIfEmpty(0).Max();

    private static bool Runs(Part part) => part.Enters != 0 || part.Leaves != 0;

    private static bool Moves(Part part) => part.Kind == Kind.Place && part.From != part.To && !Runs(part);

    private static double AccelerationOf(Part part) => Runs(part) ? (part.Leaves - part.Enters) / (part.End - part.Start) : 4.5 * (part.To - part.From) / ((part.End - part.Start) * (part.End - part.Start));

    // The place, the speed and the acceleration that the order wants, with the part of the order that has the instant inside. So the caller can read each
    // side of a corner. Null: the order gives no place then.
    public JointMotion? Wanted(double time, double inside)
    {
        var part = PartWith(inside);
        if (part.Kind != Kind.Place)
            return null;
        if (Runs(part))
        {
            var (change, gone) = (AccelerationOf(part), time - part.Start);
            // After the last part, a joint that turns goes on.
            return inside >= part.End ? new(part.To + part.Leaves * (time - part.End), part.Leaves, 0) : new(part.From + gone * (part.Enters + change * gone / 2), part.Enters + change * gone, change);
        }

        if (!Moves(part) || inside >= part.End)
            return new(part.To, 0, 0);
        var (acceleration, third) = (AccelerationOf(part), (part.End - part.Start) / 3);
        return inside < part.Start + third
            ? new(part.From + acceleration * (time - part.Start) * (time - part.Start) / 2, acceleration * (time - part.Start), acceleration)
            : inside < part.Start + 2 * third
                ? new(part.From + acceleration * third * (time - part.Start - third / 2), acceleration * third, 0)
                : new(part.To - acceleration * (part.End - time) * (part.End - time) / 2, acceleration * (part.End - time), -acceleration);
    }

    // The driver of the motor (section 3.10): the speed that it aims at for the end of a step. The gap is what stays at the end of the step if the joint
    // comes to the wanted speed. The driver closes it in one step, but never faster than a brake of the largest wanted acceleration can stop on the place. Null: the
    // motor is released.
    internal double? Aim(double time, double step, double value, double speed)
    {
        // The kind of the order is that of the middle of the step. A corner of the shape can be inside the step, so the end gives the wanted place.
        var (middle, end) = (PartWith(time + step / 2), time + step);
        if (middle.Kind != Kind.Place)
            return middle.Kind == Kind.Speed ? middle.To : null;
        var wanted = Wanted(end, PartWith(end).Kind == Kind.Place ? end : time + step / 2)!.Value;
        var gap = wanted.Value - value - step * ((speed + wanted.Speed) / 2);
        if (Math.Abs(gap) <= Rounding * (1 + Math.Abs(wanted.Value)))
            return wanted.Speed;
        var (size, brake) = (Math.Abs(gap), LargestAcceleration * step);
        var more = brake > 0 ? Math.Min(size / step, (Math.Sqrt(brake * brake + 8 * LargestAcceleration * size) - brake) / 2) : size / step;
        return wanted.Speed + (gap > 0 ? more : -more);
    }

    private const double Rounding = 1e-14;

    private Part PartWith(double inside) => parts.FirstOrDefault(part => inside < part.End) ?? parts[^1];
}
