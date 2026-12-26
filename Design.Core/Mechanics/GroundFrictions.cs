using Design.Mechanics;

namespace Design.Core.Mechanics;

// One run of a motion with one friction for the whole floor. Slip: the longest slip of a body, in m, and null when the run has no numbers or the machine falls. IsStill: nothing slips, lands or
// leaves the floor. Gaps: the largest distance of each motor to its order, in rad or m.
internal readonly record struct FrictionLook(double Friction, double? Slip, bool IsStill, IReadOnlyList<double> Gaps);

// ADR-0843 (row S7.22; docs/design/sheets/sol-chocs-marche.md, section 6.7): the friction that a motion needs, when something slips. It gives numbers and no "good": a motion that slips has a
// landing or a slip that another start can change.
internal sealed record GroundFrictions(IReadOnlyList<FrictionLook> Runs, double? Gap)
{
    // Seven frictions from the lowest to the highest, and the six between them. All of them run at the same time, because the first one already slips.
    private const int Values = 13;
    private const int Halvings = 6;

    // The highest friction of a floor that nobody knows: the highest published value for the foot of a robot is 0.97.
    public const double Highest = 1;

    // The machine has numbers, does not fall and does not slip farther than the motion permits. No limit: each slip is permitted.
    private bool Holds(FrictionLook run) => run.Slip is { } slip && !(slip > Gap);

    // Each friction from this one to the highest one holds, as far as the runs show. Null: the highest one does not hold.
    public double? Need => Runs.Reverse().TakeWhile(Holds).Select(run => (double?)run.Friction).LastOrDefault();

    // Each friction holds, down to the lowest one.
    public bool IsEach => Runs.All(Holds);

    public double? MostSlip => Runs.Max(run => run.Slip);

    // No run holds: something else than the friction decides.
    public bool IsNone => !Runs.Any(Holds);

    // The largest distance of a motor to its order: the highest friction can be the worst one for a motor.
    public double? MostGap(int motor) => Runs.Where(run => run.Slip is not null).Max(run => (double?)run.Gaps[motor]);

    // Nothing slips with the lowest friction: this run is also the one of each higher friction.
    public static GroundFrictions Of(double low, double high, double? gap, Func<double, FrictionLook> run, int workers)
    {
        var all = new GroundFrictions([run(low)], gap);
        if (all.Runs[0] is { IsStill: true, Slip: not null })
            return all;
        all = new([.. all.Runs, .. ParallelRuns.Of(Values - 1, workers, number => run(low + (high - low) * (number + 1) / (Values - 1)))], gap);

        // The word can be another one only between two of these values: near the change that decides the need, then where the slip uses more than half of what remains.
        for (var halving = 0; halving < Halvings; halving++)
        {
            var next = all.Runs.Zip(all.Runs.Skip(1)).Select((pair, index) => (pair.First, pair.Second, After: index + 1)).Reverse().ToList();
            var place = next.Where(pair => all.Holds(pair.First) != all.Holds(pair.Second)).Concat(next.Where(pair => all.IsSteep(pair.First, pair.Second))).FirstOrDefault();
            if (place.After == 0)
                break;
            all = new([.. all.Runs.Take(place.After), run((place.First.Friction + place.Second.Friction) / 2), .. all.Runs.Skip(place.After)], gap);
        }

        return all;
    }

    private bool IsSteep(FrictionLook one, FrictionLook other)
        => Holds(one) && Holds(other) && Math.Abs(one.Slip!.Value - other.Slip!.Value) > (Gap - Math.Max(one.Slip.Value, other.Slip.Value)) / 2;
}
