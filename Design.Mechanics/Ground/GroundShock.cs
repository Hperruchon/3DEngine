using Design.Values;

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

    // The proof of one answer (HasOneAnswer): the part of the matrix that must stay, the smallest number that is not rounding, and the most contacts that push on each
    // other. With one more contact, the proof takes eight times longer. A shock with more contacts has no proof.
    private const double Sure = 1e-3;
    private const double Smallest = 1e-12;
    private const int MostProved = 4;

    // The corners of the polygon of eight sides around a disc of radius 1: 1/cos 22.5° = sqrt(4 - 2 sqrt 2).
    private static readonly double Corner = Math.Sqrt(4 - 2 * Math.Sqrt(2));
    private static readonly (double X, double Y)[] Corners =
        [.. from x in new[] { 1.0, -1.0 } from y in new[] { 1.0, -1.0 } from tall in new[] { false, true } select tall ? (x * (Math.Sqrt(2) - 1), y) : (x, y * (Math.Sqrt(2) - 1))];

    // answers   what each push does to the speed of each row: W.
    // speeds    the speed of each row before the shock. A contact has three rows: the normal, then its two tangents.
    // contacts  each one is a contact, with its friction.
    // bounces   the push of the return for the push of the press, from 0 to 1, for each contact.
    // status    the weakest state of these numbers.
    // start     where the search of the press starts, or null.
    // slow      a slower shock has no bounce, in m/s.
    // Null: the shock has no solution, and the caller has no number.
    public static ShockPushes? Of(double[,] answers, double[] speeds, IReadOnlyList<Push> contacts, IReadOnlyList<double> bounces, ValueState status, double[]? start = null, double slow = Slow)
    {
        if (contacts.Any(push => push.Kind != PushKind.Contact) || bounces.Count != contacts.Count || !bounces.All(bounce => bounce is >= 0 and <= 1))
            throw new ArgumentException("A shock has contacts only, and each one has a bounce from 0 to 1.");
        var press = ContactSolver.Solve(answers, speeds, contacts, status, start);
        if (!press.IsSolved)
            return null;

        var none = new double[speeds.Length];
        var found = new ShockPushes(press.Pushes, none, none);
        if (contacts.Select((_, i) => -speeds[3 * i]).DefaultIfEmpty(0).Max() >= slow && bounces.Any(bounce => bounce > 0))
        {
            var after = After(answers, speeds, press.Pushes);
            if (Return(answers, after, press.Pushes, contacts, bounces, status) is not { } back)
                return null;
            after = After(answers, after, back);
            found = found with { Return = back };
            if (contacts.Where((_, i) => after[3 * i] < -Closing).Any())
            {
                var last = ContactSolver.Solve(answers, after, contacts, status);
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

    // The proof of section 6.5: no other pushes of the press follow the law of the contacts, so the speeds after the shock are the only ones. False: nobody knows,
    // because the condition is enough, but a shock without it can also have one answer. The arguments are those of Of.
    public static bool HasOneAnswer(double[,] answers, double[] speeds, IReadOnlyList<Push> contacts, bool hasBounce, ValueState status)
    {
        // Pushes along the normals alone that leave no slip are an answer with any friction, and then the only one. With a bounce, how the load goes around counts too.
        double[]? straight = null;
        if (!hasBounce && ContactSolver.Solve(answers, speeds, [.. contacts.Select(push => push with { Limit = 0 })], status) is { IsSolved: true } smooth)
            straight = After(answers, speeds, smooth.Pushes);

        var left = Enumerable.Range(0, contacts.Count).ToHashSet();
        while (left.Count > 0)
        {
            // The contacts that push on each other, directly or through others.
            var linked = new List<int> { left.First() };
            left.Remove(linked[0]);
            for (var i = 0; i < linked.Count; i++)
            {
                var near = left.Where(other => Touch(linked[i], other)).ToList();
                linked.AddRange(near);
                left.ExceptWith(near);
            }

            // One contact alone has one answer, and contacts that stand still get no push.
            if (linked.Count > 1 && linked.Any(i => -speeds[3 * i] >= Slowest) 
                && !(straight is not null && linked.All(i => Math.Abs(straight[3 * i + 1]) <= Smallest && Math.Abs(straight[3 * i + 2]) <= Smallest))
                && !HasOneAnswer(answers, contacts, linked))
                return false;
        }
        return true;

        bool Touch(int one, int two) => Enumerable.Range(0, 9).Any(at =>
            Math.Abs(answers[3 * one + at / 3, 3 * two + at % 3]) > Smallest * Math.Sqrt(answers[3 * one, 3 * one] * answers[3 * two, 3 * two]));
    }

    // Two answers differ by D, with DᵀWD + sum of f g·(slip of D) D along the normal <= 0, and each g is in a disc of radius 1. The sum is a matrix that is linear in
    // each g, so it is positive for the whole discs when it is positive at the corners of a polygon around each one.
    private static bool HasOneAnswer(double[,] answers, IReadOnlyList<Push> contacts, List<int> linked)
    {
        if (linked.Count > MostProved)
            return false;
        int[] rows = [.. linked.SelectMany(i => new[] { 3 * i, 3 * i + 1, 3 * i + 2 })];
        double[] sizes = [.. linked.SelectMany(i => Enumerable.Repeat(1 / Math.Sqrt((answers[3 * i, 3 * i] + answers[3 * i + 1, 3 * i + 1] + answers[3 * i + 2, 3 * i + 2]) / 3), 3))];
        double Own(int row, int column) => answers[rows[row], rows[column]] * sizes[row] * sizes[column];

        var count = linked.Aggregate(1, (all, i) => contacts[i].Limit > 0 ? all * Corners.Length : all);
        for (var at = 0; at < count; at++)
        {
            var matrix = new double[rows.Length, rows.Length];
            for (var row = 0; row < rows.Length; row++)
                for (var column = 0; column < rows.Length; column++)
                    matrix[row, column] = (1 - Sure) * Own(row, column) + (row == column ? Smallest : 0);
            var rest = at;
            for (var normal = 0; normal < rows.Length; normal += 3)
            {
                if (!(contacts[linked[normal / 3]].Limit is > 0 and var friction))
                    continue;
                var (x, y) = Corners[rest % Corners.Length];
                rest /= Corners.Length;
                for (var column = 0; column < rows.Length; column++)
                {
                    var half = friction / 2 * (x * Own(normal + 1, column) + y * Own(normal + 2, column));
                    matrix[normal, column] += half;
                    matrix[column, normal] += half;
                }
            }
            if (!IsPositive(matrix))
                return false;
        }
        return true;
    }

    // Cholesky, in the lower half of the matrix. SymmetricSolver also refuses a matrix that is weak in a direction, and here two feet of one part always are.
    private static bool IsPositive(double[,] matrix)
    {
        for (var column = 0; column < matrix.GetLength(0); column++)
            for (var row = column; row < matrix.GetLength(0); row++)
            {
                for (var before = 0; before < column; before++)
                    matrix[row, column] -= matrix[row, before] * matrix[column, before];
                if (row == column && !(matrix[row, row] > 0))
                    return false;
                matrix[row, column] = row == column ? Math.Sqrt(matrix[row, row]) : matrix[row, column] / matrix[column, column];
            }
        return true;
    }

    private static double[]? Return(double[,] answers, double[] speeds, double[] press, IReadOnlyList<Push> contacts, IReadOnlyList<double> bounces, ValueState status)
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
        var friction = ContactSolver.Solve(own, [.. rows.Select(row => slips[row])], [.. rubs.Select(i => new Push(PushKind.Disc, contacts[i].Limit * back[3 * i]))], status);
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
