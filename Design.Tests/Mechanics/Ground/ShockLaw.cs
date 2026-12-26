using Design.Mechanics.Ground;

namespace Design.Tests.Mechanics.Ground;

// Calculates the parts of a shock again in a second way, and reads the energy and the last speeds. It shares no line with GroundShock. eng/long-cases compiles this
// file too.
internal static class ShockLaw
{
    // Null, or the first fault. Energy: the energy of the parts before the shock, in J. Closing: the largest speed that still closes after the shock.
    public static string? Fault(double[,] answers, double[] speeds, IReadOnlyList<Push> contacts, double[] bounces, ShockPushes found, double energy, out double closing)
    {
        closing = double.NaN;
        if (ContactLaw.Fault(answers, speeds, contacts, found.Press) is { } press)
            return $"press: {press}";
        var end = ContactLaw.SpeedsAfter(answers, speeds, found.All);
        closing = contacts.Select((_, i) => -end[3 * i]).Append(0).Max();
        if (closing > 1e-7)
            return $"a contact still closes at {closing} m/s";
        if (Gain(speeds, end, found.All) is var gain && gain > 1e-9 * energy)
            return $"it gives {gain} J of {energy} J";

        var after = ContactLaw.SpeedsAfter(answers, speeds, found.Press);
        var alone = new double[speeds.Length];
        if (contacts.Select((_, i) => -speeds[3 * i]).Max() >= 0.01)
            for (var i = 0; i < contacts.Count; i++)
                alone[3 * i] = bounces[i] * Math.Max(0, found.Press[3 * i]);
        var none = new double[speeds.Length];
        var (removed, added) = (Twice(answers, none, found.Press), Twice(answers, none, alone));
        var part = added > removed ? Math.Sqrt(removed / added) : 1;
        for (var i = 0; i < contacts.Count; i++)
        {
            alone[3 * i] *= part;
            if (Math.Abs(alone[3 * i] - found.Return[3 * i]) > 1e-9 * (1 + alone[3 * i]))
                return $"contact {i}: a return of {found.Return[3 * i]}, and the second way gives {alone[3 * i]}";
            if (Math.Sqrt(Squares(found.Return, i)) > contacts[i].Limit * alone[3 * i] * (1 + 1e-9) + 1e-12)
                return $"contact {i}: the friction {Math.Sqrt(Squares(found.Return, i))} of the return is above its limit {contacts[i].Limit * alone[3 * i]}";
        }

        // The second way of the friction: one disc after the other, until nothing changes.
        var own = (double[])alone.Clone();
        for (var round = 0; round < 20000; round++)
        {
            var most = 0.0;
            for (var i = 0; i < contacts.Count; i++)
                most = Math.Max(most, Rub(answers, after, own, 3 * i + 1, contacts[i].Limit * alone[3 * i]));
            if (most < 1e-13)
                break;
        }
        var (one, two) = (Energy(answers, after, found.Return), Energy(answers, after, own));
        if (one > two + 1e-8 * (energy + Math.Abs(two)))
            return $"the friction of the return leaves {one - two} J more than the second way";

        var back = ContactLaw.SpeedsAfter(answers, after, found.Return);
        return found.Last.Any(push => push != 0) ? ContactLaw.Fault(answers, back, contacts, found.Last) is { } last ? $"last: {last}" : null : null;
    }

    // The energy that the pushes give.
    public static double Gain(double[] before, double[] after, double[] pushes) => pushes.Select((push, row) => push * (before[row] + after[row]) / 2).Sum();

    private static double Energy(double[,] answers, double[] speeds, double[] pushes) => Gain(speeds, ContactLaw.SpeedsAfter(answers, speeds, pushes), pushes);

    private static double Twice(double[,] answers, double[] none, double[] pushes) => 2 * Energy(answers, none, pushes);

    private static double Squares(double[] pushes, int i) => pushes[3 * i + 1] * pushes[3 * i + 1] + pushes[3 * i + 2] * pushes[3 * i + 2];

    // The push of one disc that leaves the least energy when the others do not change. Gives the size of the change.
    private static double Rub(double[,] answers, double[] speeds, double[] pushes, int row, double limit)
    {
        var (oldX, oldY) = (pushes[row], pushes[row + 1]);
        (pushes[row], pushes[row + 1]) = (0, 0);
        double Slip(int at) => speeds[at] + pushes.Select((push, column) => answers[at, column] * push).Sum();
        var (x, y) = (Slip(row), Slip(row + 1));
        var (a, b, c) = (answers[row, row], answers[row, row + 1], answers[row + 1, row + 1]);
        (double X, double Y) At(double more)
        {
            var (p, q) = (a + more, c + more);
            var size = p * q - b * b;
            return ((b * y - q * x) / size, (b * x - p * y) / size);
        }
        double Length((double X, double Y) push) => Math.Sqrt(push.X * push.X + push.Y * push.Y);
        var push = At(1e-12 * (a + c));
        if (Length(push) > limit)
        {
            var (low, high) = (0.0, limit > 0 ? Math.Sqrt(x * x + y * y) / limit : double.PositiveInfinity);
            for (var i = 0; i < 200 && double.IsFinite(high); i++)
                (low, high) = Length(At((low + high) / 2)) > limit ? ((low + high) / 2, high) : (low, (low + high) / 2);
            push = limit > 0 ? At(high) : default;
        }
        (pushes[row], pushes[row + 1]) = push;
        return Math.Abs(push.X - oldX) + Math.Abs(push.Y - oldY);
    }
}
