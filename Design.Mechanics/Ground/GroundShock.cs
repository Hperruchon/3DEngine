namespace Design.Mechanics.Ground;

// The pushes of one shock, in N.s, one number for each row. Press: they stop the parts. Return: they throw the parts back. Last: they stop what the return pushed
// into a plane. Their sum is the push of the shock.
public sealed record ShockPushes(double[] Press, double[] Return, double[] Last)
{
    public double[] All => [.. Press.Select((push, row) => push + Return[row] + Last[row])];
}

// All the contacts of one instant push at the same time (docs/design/sheets/sol-chocs-marche.md, section 6.5). The energy never rises:
//
// - The press removes at least half of PᵀWP, with P its pushes: no contact moves along its normal while it pushes, and a friction never helps a slip.
// - A contact that pushed does not move along its normal after the press, so the pushes R of the return along the normals add half of RᵀWR. They become smaller
//   when this is more than the press removed.
// - The friction of the return starts at 0 and only removes energy. Its limit comes from the smaller pushes. A part that becomes smaller after its friction is
//   known has no such proof.
// - The last pushes are a press again.
public static class GroundShock
{
    // A slower shock has no bounce, in m/s: against the weight, it would be 5 micrometres high. Where no weight brings the point back, the bounce goes on.
    // GroundRun then does the motion again with the second limit: 1 micrometre in one second.
    public const double Slow = 0.01;
    public const double Slowest = 1e-6;

    // A contact that closes faster than this after the return gets the last pushes, in m/s.
    private const double Closing = 1e-9;

    // The part of the energy of the press that is only rounding.
    private const double Rounding = 1e-9;

    // answers   what each push does to the speed of each row: W.
    // speeds    the speed of each row before the shock. A contact has three rows: the normal, then its two tangents.
    // contacts  each one is a contact, with its friction.
    // bounces   the push of the return for the push of the press, from 0 to 1, for each contact.
    // start     where the search of the press starts, or null.
    // slow      a slower shock has no bounce, in m/s.
    // Null: the shock has no solution, and the caller has no number.
    public static ShockPushes? Of(double[,] answers, double[] speeds, IReadOnlyList<Push> contacts, IReadOnlyList<double> bounces, double[]? start = null, double slow = Slow)
    {
        if (contacts.Any(push => push.Kind != PushKind.Contact) || bounces.Count != contacts.Count || !bounces.All(bounce => bounce is >= 0 and <= 1))
            throw new ArgumentException("A shock has contacts only, and each one has a bounce from 0 to 1.");
        var press = ContactSolver.Solve(answers, speeds, contacts, start);
        if (!press.IsSolved)
            return null;

        var none = new double[speeds.Length];
        var found = new ShockPushes(press.Pushes, none, none);
        if (contacts.Select((_, i) => -speeds[3 * i]).DefaultIfEmpty(0).Max() >= slow && bounces.Any(bounce => bounce > 0))
        {
            var after = After(answers, speeds, press.Pushes);
            if (Return(answers, after, press.Pushes, contacts, bounces) is not { } back)
                return null;
            after = After(answers, after, back);
            found = found with { Return = back };
            if (contacts.Where((_, i) => after[3 * i] < -Closing).Any())
            {
                var last = ContactSolver.Solve(answers, after, contacts);
                if (!last.IsSolved)
                    return null;
                found = found with { Last = last.Pushes };
            }
        }

        // The solver can stop a little before the law. A shock that then gives energy has no solution.
        var all = found.All;
        var change = After(answers, speeds, all).Select((speed, row) => all[row] * (speed + speeds[row]) / 2).Sum();
        return change <= Rounding * Work(answers, press.Pushes) + Closing * press.Pushes.Sum(Math.Abs) ? found : null;
    }

    private static double[]? Return(double[,] answers, double[] speeds, double[] press, IReadOnlyList<Push> contacts, IReadOnlyList<double> bounces)
    {
        var back = new double[press.Length];
        for (var i = 0; i < contacts.Count; i++)
            back[3 * i] = bounces[i] * Math.Max(0, press[3 * i]);
        var (before, more) = (Work(answers, press), Work(answers, back));
        if (more > before)
            for (var i = 0; i < contacts.Count; i++)
                back[3 * i] *= Math.Sqrt(before / more);

        // The friction that leaves the least energy.
        int[] rubs = [.. Enumerable.Range(0, contacts.Count).Where(i => contacts[i].Limit * back[3 * i] > 0)];
        int[] rows = [.. rubs.SelectMany(i => new[] { 3 * i + 1, 3 * i + 2 })];
        var (slips, own) = (After(answers, speeds, back), new double[rows.Length, rows.Length]);
        for (var row = 0; row < rows.Length; row++)
            for (var column = 0; column < rows.Length; column++)
                own[row, column] = answers[rows[row], rows[column]];
        var friction = ContactSolver.Solve(own, [.. rows.Select(row => slips[row])], [.. rubs.Select(i => new Push(PushKind.Disc, contacts[i].Limit * back[3 * i]))]);
        for (var row = 0; row < rows.Length; row++)
            back[rows[row]] = friction.Pushes[row];
        return friction.IsSolved ? back : null;
    }

    private static double[] After(double[,] answers, double[] speeds, double[] pushes) => [.. speeds.Select((speed, row) => speed + Along(answers, row, pushes))];

    // PᵀWP: two times the energy that the pushes give to parts that do not move.
    private static double Work(double[,] answers, double[] pushes) => pushes.Select((push, row) => push * Along(answers, row, pushes)).Sum();

    private static double Along(double[,] answers, int row, double[] pushes)
    {
        var sum = 0.0;
        for (var column = 0; column < pushes.Length; column++)
            sum += answers[row, column] * pushes[column];
        return sum;
    }
}
