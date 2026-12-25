using Design.Mechanics.Ground;

namespace Design.Tests.Mechanics.Ground;

// Reads the law of the pushes again from the speeds that they give. It shares no line with the solver. eng/long-cases compiles this file too.
internal static class ContactLaw
{
    // The largest fault that the law permits here, in m/s and in N.s for a part of 1 kg.
    private const double Small = 1e-6;

    public static double[] SpeedsAfter(double[,] answers, double[] speeds, double[] pushes)
        => [.. speeds.Select((speed, row) => speed + pushes.Select((push, column) => answers[row, column] * push).Sum())];

    // Null, or the first fault.
    public static string? Fault(double[,] answers, double[] speeds, IReadOnlyList<Push> pushes, double[] found)
    {
        if (!found.All(double.IsFinite))
            return "a push is not a number";
        var after = SpeedsAfter(answers, speeds, found);
        var row = 0;
        foreach (var push in pushes)
        {
            // The mass that the push feels.
            var mass = 1 / answers[row, row];
            var (p, u) = (found[row], after[row]);
            if (push.Kind == PushKind.Bounded)
            {
                if (Math.Abs(p) > push.Limit + Small * mass || Math.Abs(u) > Small && Math.Abs(p + Math.Sign(u) * push.Limit) > Small * mass)
                    return $"row {row}: a push of {p} with a limit of {push.Limit} and a speed of {u}";
            }
            else if (p < -Small * mass || u < -Small || p * u > Small * mass)
                return $"row {row}: a push of {p} and a speed of {u}";
            if (push.Kind == PushKind.Contact)
            {
                var side = Math.Sqrt(found[row + 1] * found[row + 1] + found[row + 2] * found[row + 2]);
                var slip = Math.Sqrt(after[row + 1] * after[row + 1] + after[row + 2] * after[row + 2]);
                var lost = -(found[row + 1] * after[row + 1] + found[row + 2] * after[row + 2]);
                if (side > push.Limit * p + Small * mass || lost < push.Limit * p * slip - Small * mass * (1 + slip))
                    return $"row {row}: a friction of {side} for a push of {p}, with a slip of {slip}";
            }
            row += push.Rows;
        }
        return null;
    }
}
