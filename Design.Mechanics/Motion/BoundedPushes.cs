namespace Design.Mechanics.Motion;

// The pushes that a joint can get from its friction and its stops, in its positive direction. While it stays, the push is between Low and High. When it
// starts in the positive direction it feels LowMoving, and HighMoving in the other one. Two equal limits are a push that is known.
public readonly record struct PushRange(double Low, double High, double LowMoving, double HighMoving)
{
    public static PushRange Of(double push) => new(push, push, push, push);

    // A joint that nothing moves.
    public static PushRange Held => new(double.NegativeInfinity, double.PositiveInfinity, double.NegativeInfinity, double.PositiveInfinity);
}

// M a = e + p, with a push p in its range at each joint (docs/design/sheets/pieces-reliees.md, section 3.8). Either the joint stays and its push is what
// holds it, or it moves and its push is at the limit against this motion.
//
// Moves   a: the acceleration of each joint, or its speed after a shock. It is exactly 0 where Held is true.
// Pushes  p.
public sealed record BoundedPushes(double[] Moves, double[] Pushes, bool[] Held)
{
    private const int MostRounds = 2000;

    // The pushes, or null with the reason. The solver supposes for each joint that it stays or that it moves, solves directly and checks. It then changes
    // the first joint of the list that does not fit. The matrix is positive in each direction, so this rule never comes back to the same list and there is
    // one answer. A joint that starts loses the difference between the two frictions, and this can start another one: the calculation goes on from there.
    //
    // slack  a joint holds a push that is above its limit by no more than this rounding.
    public static BoundedPushes? Of(double[,] matrix, double[] efforts, PushRange[] ranges, double[] slack, out MotionFault? fault)
    {
        var count = efforts.Length;
        var known = ranges.Select(range => range.Low.Equals(range.High)).ToArray();
        var side = known.Select(isKnown => isKnown ? 1 : 0).ToArray();
        var started = new bool[count];
        double Low(int joint) => started[joint] ? ranges[joint].LowMoving : ranges[joint].Low;
        double High(int joint) => started[joint] ? ranges[joint].HighMoving : ranges[joint].High;

        for (var round = 0; round < MostRounds; round++)
        {
            var held = side.Select(at => at == 0).ToArray();
            if (SymmetricSolver.Of(Without(matrix, held)) is not { } solver)
            {
                fault = MotionFault.AlmostNoMass;
                return null;
            }
            double[] pushes = [.. side.Select((at, joint) => at == 0 ? 0 : at > 0 ? Low(joint) : High(joint))];
            var moves = solver.Solve([.. efforts.Select((effort, joint) => held[joint] ? 0 : effort + pushes[joint])]);
            for (var row = 0; row < count; row++)
            {
                if (!held[row])
                    continue;
                pushes[row] = -efforts[row];
                for (var column = 0; column < count; column++)
                    pushes[row] += matrix[row, column] * moves[column];
            }

            int Side(int joint) => known[joint] ? 1
                : !held[joint] ? (moves[joint] * side[joint] < 0 ? 0 : side[joint])
                : pushes[joint] < Low(joint) - slack[joint] ? 1
                : pushes[joint] > High(joint) + slack[joint] ? -1 : 0;
            if (Enumerable.Range(0, count).Where(joint => Side(joint) != side[joint]).Select(joint => (int?)joint).FirstOrDefault() is { } wrong)
            {
                side[wrong] = Side(wrong);
                continue;
            }
            var starts = Enumerable.Range(0, count).Where(joint => !held[joint] && !known[joint] && !started[joint]).ToList();
            if (starts.Count == 0)
            {
                fault = null;
                return new(moves, pushes, held);
            }
            starts.ForEach(joint => started[joint] = true);
        }
        fault = MotionFault.Limits;
        return null;
    }

    // The matrix of the joints that move. A held one keeps a row that gives 0.
    public static double[,] Without(double[,] matrix, bool[] held)
    {
        var left = (double[,])matrix.Clone();
        for (var row = 0; row < held.Length; row++)
            for (var column = 0; column < held.Length; column++)
                if (held[row] || held[column])
                    left[row, column] = row == column ? 1 : 0;
        return left;
    }
}
