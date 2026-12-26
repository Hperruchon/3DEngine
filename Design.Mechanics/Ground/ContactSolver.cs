using Design.Values;

namespace Design.Mechanics.Ground;

// What one push can be. A contact has three rows: its normal, then its two tangents. A disc has the two tangents. Each other push has one row.
public enum PushKind
{
    // It pushes and never pulls, and its friction is at most the coefficient times the push, in each direction the same.
    Contact,

    // It pushes and never pulls: a stop of a joint, or a wire that is taut.
    OneSided,

    // It stays between two limits: the dry friction of a joint, or a motor.
    Bounded,

    // The friction of a contact whose push along the normal is known: its size stays below one limit, in each direction the same.
    Disc,
}

// Limit is the friction coefficient of a contact, or the largest push of a bounded row in its two directions or of a disc. A one-sided row has none.
public readonly record struct Push(PushKind Kind, double Limit = 0)
{
    public int Rows => Kind switch { PushKind.Contact => 3, PushKind.Disc => 2, _ => 1 };
}

// Pushes: one number for each row, in N.s or N.m.s. Error: how far the answer is from the law, in m/s or rad/s. Status: the weakest state of the numbers
// that the pushes come from: the masses, the speeds, the frictions. Not solved, or from a number that nobody knows: the pushes have no use, and the caller
// takes a smaller step or says "not verified".
public sealed record PushAnswer(double[] Pushes, double Error, int Rounds, ValueState Status)
{
    // 1e-7 m/s is 0.001 mm in 10 s.
    public const double LargestError = 1e-7;

    public bool IsSolved => Error <= LargestError && Status != ValueState.Unknown;
}

// Finds all pushes at one instant (ADR-0402, docs/design/sheets/sol-chocs-marche.md, section 6.2). The speed after them is u = W p + b, with W the
// answer of the machine to each push, and b the speed with no push. The law of a contact: p and u are never negative along the normal, and one of
// the two is 0; a contact that slips has its whole friction against the slip.
public static class ContactSolver
{
    private const double Aim = 1e-9;

    // Above this friction, the error no longer shows a small fault along the normal. The largest one that somebody read for a robot foot is 0.97.
    private const double MostFriction = 5;
    private const int MostRounds = 1500;
    private const int MostTurns = 30;

    // 2^-52, the step between 1 and the next double.
    private const double Rounding = 2.220446049250313e-16;

    // How strongly the loop holds the answer near the limits of the pushes, and the most rounds. Most machines need less than 160 rounds of the first weight. The next
    // two are for feet that hold a machine more often than it can move, while its motors turn a little too much: the law then needs a tension that is as large as the
    // friction. One round moves the tension by this small speed divided by the weight, so only a small weight comes there.
    private static readonly (double Weight, int Most)[] Weights =
        [(0.1, 160), (1e-4, MostRounds), (1e-5, MostRounds), (0.1, MostRounds), (0.01, MostRounds), (0.001, MostRounds)];

    // Status: the weakest state of the numbers of the caller. Start: the pushes of the last step, or null. A machine that stands keeps them.
    public static PushAnswer Solve(double[,] answers, double[] speeds, IReadOnlyList<Push> pushes, ValueState status, double[]? start = null)
    {
        var rows = pushes.Sum(push => push.Rows);
        if (answers.GetLength(0) != rows || answers.GetLength(1) != rows || speeds.Length != rows || start is not null && start.Length != rows)
            throw new ArgumentException("The matrix, the speeds and the pushes do not have the same rows.");
        if (pushes.Any(push => !(push.Limit >= 0 && (push.Kind != PushKind.Contact || push.Limit <= MostFriction))))
            throw new ArgumentException("The limit of a push is a number of 0 or more, and a friction is at most 5.");
        return rows == 0 ? new([], 0, 0, status) : new Scaled(answers, speeds, pushes).Solve(start) with { Status = status };
    }

    // The same law with each push divided by its scale and each speed multiplied by it. Each push then has an answer near 1, so a light part and a heavy
    // part count the same. The three rows of a contact have one scale, so its cone stays round.
    private sealed class Scaled
    {
        private readonly double[,] answers;
        private readonly double[] speeds;
        private readonly int size;
        private readonly double[] scale;
        private readonly double[,] w;
        private readonly double[] b;
        private readonly (Push Push, int First)[] blocks;

        public Scaled(double[,] answers, double[] speeds, IReadOnlyList<Push> pushes)
        {
            (this.answers, this.speeds, size) = (answers, speeds, speeds.Length);
            (scale, b, w) = (new double[size], new double[size], new double[size, size]);
            blocks = new (Push, int)[pushes.Count];
            var first = 0;
            for (var block = 0; block < pushes.Count; block++)
            {
                blocks[block] = (pushes[block], first);
                var mean = 0.0;
                for (var row = first; row < first + pushes[block].Rows; row++)
                    mean += answers[row, row] / pushes[block].Rows;
                for (var row = first; row < first + pushes[block].Rows; row++)
                    scale[row] = 1 / Math.Sqrt(mean);
                first += pushes[block].Rows;
            }
            for (var row = 0; row < size; row++)
            {
                b[row] = speeds[row] * scale[row];
                for (var column = 0; column < size; column++)
                    w[row, column] = answers[row, column] * (scale[row] * scale[column]);
            }
        }

        public PushAnswer Solve(double[]? start)
        {
            var best = new double[size];
            if (start is not null)
                for (var row = 0; row < size; row++)
                    best[row] = start[row] / scale[row];
            var error = Finish(best);
            var rounds = 0;
            // The first weight goes to the aim. The next ones start from its best pushes, and only when the error is above the limit of an answer.
            foreach (var (weight, most) in Weights)
                if (error > (rounds == 0 ? Aim : PushAnswer.LargestError))
                    (best, error, rounds) = Loop(weight, most, best, error, rounds);
            if (error > PushAnswer.LargestError && blocks.Length > 1)
                (best, error, rounds) = OneByOne(best, error, rounds);
            for (var row = 0; row < size; row++)
                best[row] *= scale[row];
            return new(best, error, rounds, ValueState.Unknown);
        }

        // Many small rounds find which pushes are at a limit. The Newton steps then finish. The best pushes come out.
        private (double[] Best, double Error, int Rounds) Loop(double weight, int most, double[] best, double error, int rounds)
        {
            // Null: a row that nothing can move, or a number that is not finite.
            if (SymmetricSolver.Of(Weighted(weight)) is not { } solver)
                return (best, error, rounds);
            // Y: the pushes inside their limits. Z: the speeds.
            var (y, z, right) = ((double[])best.Clone(), new double[size], new double[size]);
            var next = 10;
            for (var round = 1; round <= most && error > Aim; round++, rounds++)
            {
                for (var row = 0; row < size; row++)
                    right[row] = weight * y[row] + z[row] - b[row];
                foreach (var (push, first) in blocks)
                    if (push.Kind == PushKind.Contact)
                        right[first] -= push.Limit * Length(z[first + 1], z[first + 2]);
                var x = solver.Solve(right);
                for (var row = 0; row < size; row++)
                    y[row] = x[row] - z[row] / weight;
                Project(y);
                for (var row = 0; row < size; row++)
                    z[row] -= weight * (x[row] - y[row]);
                if (round != next)
                    continue;
                next = round < 160 ? 2 * round : round + 200;
                var tried = (double[])y.Clone();
                var found = Finish(tried);
                if (found < error)
                    (best, error) = (tried, found);
            }
            return (best, error, rounds);
        }

        // Many contacts along one edge leave it with nearly the same speed, and the loop needs many thousand rounds to find which of them push. Here the contact that
        // goes in the most comes in, one at a time, and one with no push goes out. When three contacts of one edge cannot share a push, the new one takes the place of
        // the contact that gives the smallest error. The error counts all contacts, so a wrong choice is never an answer.
        private (double[] Best, double Error, int Rounds) OneByOne(double[] best, double error, int rounds)
        {
            int[] always = [.. Enumerable.Range(0, blocks.Length).Where(at => !IsPushOnly(at))];
            var (kept, pushes) = (always, Of(always).Pushes);
            for (var turn = 0; turn < MostTurns; turn++)
            {
                var after = Speeds(pushes);
                int[] others = [.. Enumerable.Range(0, blocks.Length).Except(kept)];
                if (others.Length == 0)
                    break;
                var next = others.MinBy(at => after[blocks[at].First] / scale[blocks[at].First]);
                var tried = Of([.. kept, next]);
                if (!tried.IsSolved)
                    tried = kept.Except(always).Select(gone => Of([.. kept.Where(at => at != gone), next])).Where(few => few.IsSolved).DefaultIfEmpty(tried).MinBy(few => few.Error);
                pushes = tried.Pushes;
                kept = [.. tried.Kept.Where(at => !IsPushOnly(at) || pushes[blocks[at].First] > 0)];
                if (tried.Error < error)
                    (best, error) = (pushes, tried.Error);
                if (error <= PushAnswer.LargestError)
                    break;
            }
            return (best, error, rounds);

            bool IsPushOnly(int at) => blocks[at].Push.Kind is PushKind.Contact or PushKind.OneSided;

            // The answer with these pushes only, and its error with all of them.
            (int[] Kept, double[] Pushes, double Error, bool IsSolved) Of(int[] some)
            {
                var all = new double[size];
                int[] rows = [.. some.SelectMany(at => Enumerable.Range(blocks[at].First, blocks[at].Push.Rows))];
                if (rows.Length == 0)
                    return (some, all, Left(all).Error, true);
                var part = new double[rows.Length, rows.Length];
                for (var row = 0; row < rows.Length; row++)
                    for (var column = 0; column < rows.Length; column++)
                        part[row, column] = answers[rows[row], rows[column]];
                var (found, own, more) = new Scaled(part, [.. rows.Select(row => speeds[row])], [.. some.Select(at => blocks[at].Push)])
                    .Loop(Weights[0].Weight, MostRounds, new double[rows.Length], double.PositiveInfinity, 0);
                rounds += more;
                for (var row = 0; row < rows.Length; row++)
                    all[rows[row]] = found[row];
                return (some, all, Left(all).Error, own <= PushAnswer.LargestError);
            }
        }

        private double[,] Weighted(double weight)
        {
            var sum = (double[,])w.Clone();
            for (var row = 0; row < size; row++)
                sum[row, row] += weight;
            return sum;
        }

        // Newton steps on what is left of the law. They change the pushes and give their error.
        private double Finish(double[] p)
        {
            var (left, error, square) = Left(p);
            for (var turn = 0; turn < 12 && error > Aim * 1e-3 && square > 0; turn++)
            {
                if (LinearSystem.Solve(Slope(p), left) is not { } step)
                    break;
                var found = false;
                var part = 1.0;
                for (var halving = 0; halving <= 8 && !found; halving++, part /= 2)
                {
                    var tried = new double[size];
                    for (var row = 0; row < size; row++)
                        tried[row] = p[row] - part * step[row];
                    var (leftThen, errorThen, squareThen) = Left(tried);
                    if (!(squareThen < square))
                        continue;
                    found = true;
                    tried.CopyTo(p, 0);
                    (left, error, square) = (leftThen, errorThen, squareThen);
                }
                if (!found)
                    break;
            }
            return error;
        }

        // p - projection(p - u), with the friction times the slip added to the speed along the normal. It is 0 for the right pushes only.
        private (double[] Left, double Error, double Square) Left(double[] p)
        {
            var q = Aimed(p, Speeds(p));
            Project(q);
            var (error, square) = (0.0, 0.0);
            for (var row = 0; row < size; row++)
            {
                q[row] = p[row] - q[row];
                // The rounding of a speed that comes from large pushes against each other counts too.
                var rounding = 0.0;
                for (var column = 0; column < size; column++)
                    rounding += Math.Abs(w[row, column] * p[column]) * Rounding;
                error = Math.Max(error, (Math.Abs(q[row]) + rounding) / scale[row]);
                square += q[row] * q[row];
            }
            return (q, double.IsFinite(square) ? error : double.PositiveInfinity, square);
        }

        private double[] Speeds(double[] p)
        {
            var u = (double[])b.Clone();
            for (var row = 0; row < size; row++)
                for (var column = 0; column < size; column++)
                    u[row] += w[row, column] * p[column];
            return u;
        }

        private double[] Aimed(double[] p, double[] u)
        {
            var q = new double[size];
            for (var row = 0; row < size; row++)
                q[row] = p[row] - u[row];
            foreach (var (push, first) in blocks)
                if (push.Kind == PushKind.Contact)
                    q[first] -= push.Limit * Length(u[first + 1], u[first + 2]);
            return q;
        }

        // The nearest pushes that the limits permit.
        private void Project(double[] q)
        {
            foreach (var (push, first) in blocks)
            {
                if (push.Kind == PushKind.OneSided)
                    q[first] = Math.Max(0, q[first]);
                else if (push.Kind == PushKind.Bounded)
                    q[first] = Math.Clamp(q[first], -push.Limit / scale[first], push.Limit / scale[first]);
                else if (push.Kind == PushKind.Disc)
                {
                    var part = push.Limit / scale[first] / Length(q[first], q[first + 1]);
                    if (part < 1)
                        (q[first], q[first + 1]) = (q[first] * part, q[first + 1] * part);
                }
                else
                {
                    var (friction, normal, side) = (push.Limit, q[first], Length(q[first + 1], q[first + 2]));
                    if (normal >= 0 && side <= friction * normal)
                        continue;
                    // The floor never pulls, also with no friction and no side.
                    var isApart = friction * side <= -normal;
                    var pushed = isApart ? 0 : (normal + friction * side) / (1 + friction * friction);
                    q[first] = pushed;
                    q[first + 1] = isApart ? 0 : q[first + 1] * (friction * pushed / side);
                    q[first + 2] = isApart ? 0 : q[first + 2] * (friction * pushed / side);
                }
            }
        }

        // The slope of Left: I - P' (I - W - friction x normal row x direction of the slip x W of the tangents). A little on the diagonal, because many
        // contacts of one flat face have more than one answer.
        private double[,] Slope(double[] p)
        {
            var u = Speeds(p);
            var q = Aimed(p, u);
            var inside = new double[size, size];
            for (var row = 0; row < size; row++)
                for (var column = 0; column < size; column++)
                    inside[row, column] = (row == column ? 1 : 0) - w[row, column];
            var slope = new double[size, size];
            foreach (var (push, first) in blocks)
            {
                if (push.Kind == PushKind.Disc)
                {
                    var length = Length(q[first], q[first + 1]);
                    var part = Math.Min(1, push.Limit / scale[first] / length);
                    var (x, y) = part < 1 ? (q[first] / length, q[first + 1] / length) : (0, 0);
                    for (var column = 0; column < size; column++)
                    {
                        var along = x * inside[first, column] + y * inside[first + 1, column];
                        slope[first, column] = -part * (inside[first, column] - x * along);
                        slope[first + 1, column] = -part * (inside[first + 1, column] - y * along);
                    }
                    continue;
                }
                if (push.Kind != PushKind.Contact)
                {
                    var limit = push.Kind == PushKind.OneSided ? double.PositiveInfinity : push.Limit / scale[first];
                    if (q[first] > (push.Kind == PushKind.OneSided ? 0 : -limit) && q[first] < limit)
                        for (var column = 0; column < size; column++)
                            slope[first, column] = -inside[first, column];
                    continue;
                }
                var slip = Length(u[first + 1], u[first + 2]);
                if (slip > 0)
                    for (var column = 0; column < size; column++)
                        inside[first, column] -= push.Limit * (u[first + 1] * w[first + 1, column] + u[first + 2] * w[first + 2, column]) / slip;
                var (friction, normal, side) = (push.Limit, q[first], Length(q[first + 1], q[first + 2]));
                if (normal >= 0 && side <= friction * normal)
                {
                    for (var row = first; row < first + 3; row++)
                        for (var column = 0; column < size; column++)
                            slope[row, column] = -inside[row, column];
                }
                else if (friction * side > -normal)
                {
                    var pushed = (normal + friction * side) / (1 + friction * friction);
                    var (alongX, alongY) = (q[first + 1] / side, q[first + 2] / side);
                    for (var column = 0; column < size; column++)
                    {
                        var (n, s, t) = (inside[first, column], inside[first + 1, column], inside[first + 2, column]);
                        var along = alongX * s + alongY * t;
                        var pushedMore = (n + friction * along) / (1 + friction * friction);
                        slope[first, column] = -pushedMore;
                        slope[first + 1, column] = -friction * (pushedMore * alongX + pushed / side * (s - alongX * along));
                        slope[first + 2, column] = -friction * (pushedMore * alongY + pushed / side * (t - alongY * along));
                    }
                }
            }
            for (var row = 0; row < size; row++)
                slope[row, row] += 1 + 1e-10;
            return slope;
        }

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);
    }
}
