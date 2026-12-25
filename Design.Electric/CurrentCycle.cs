namespace Design.Electric;

// A part of a cycle with one current.
public readonly record struct CurrentPart(double Seconds, double Amps);

// One current for a cycle that repeats (docs/design/sheets/electronique.md, sections 4.8 and 4.10).
public static class CurrentCycle
{
    // Each part is looked at in so many places, because the core can be the hottest inside a part.
    private const int Places = 16;

    // The battery empties with this mean.
    public static double Mean(IReadOnlyCollection<CurrentPart> cycle) => cycle.Sum(part => part.Seconds * part.Amps) / cycle.Sum(part => part.Seconds);

    // The mean heat of a cycle is the one of this constant current. A thin wire follows a long part, so its highest temperature needs HeatAmps.
    public static double RootMeanSquare(IReadOnlyCollection<CurrentPart> cycle)
        => Math.Sqrt(cycle.Sum(part => part.Seconds * part.Amps * part.Amps) / cycle.Sum(part => part.Seconds));

    // The constant current that gives the highest temperature of the cycle, for a wire as two masses: the core, and the insulation around it. Inside
    // and outside are the degrees for each W from the core to the insulation and from there to the air. Core and insulation are in J for each
    // degree. All four are for one length.
    public static double HeatAmps(IReadOnlyList<CurrentPart> cycle, double inside, double outside, double core, double insulation)
    {
        // How far the two masses are from the end of a part follows from one matrix for the time of the part.
        Matrix rate = new(-1 / (core * inside), 1 / (core * inside), 1 / (insulation * inside), -1 / (insulation * inside) - 1 / (insulation * outside));
        (double, double) After((double Core, double Insulation) now, double amps, Matrix left)
        {
            var (ofInsulation, ofCore) = (amps * amps * outside, amps * amps * (inside + outside));
            var (x, y) = (now.Core - ofCore, now.Insulation - ofInsulation);
            return (ofCore + left.A * x + left.B * y, ofInsulation + left.C * x + left.D * y);
        }

        // The state that comes back after a cycle: x = M x + c, with c as the end of a cycle that starts cold.
        var (cold, all) = ((Core: 0.0, Insulation: 0.0), new Matrix(1, 0, 0, 1));
        foreach (var part in cycle)
        {
            var left = rate.Left(part.Seconds);
            cold = After(cold, part.Amps, left);
            all = left.Times(all);
        }
        var start = new Matrix(1 - all.A, -all.B, -all.C, 1 - all.D).Inverse();
        var state = (Core: start.A * cold.Core + start.B * cold.Insulation, Insulation: start.C * cold.Core + start.D * cold.Insulation);
        var hottest = state.Core;
        foreach (var part in cycle)
        {
            var left = rate.Left(part.Seconds / Places);
            for (var place = 0; place < Places; place++)
            {
                state = After(state, part.Amps, left);
                hottest = Math.Max(hottest, state.Core);
            }
        }
        return Math.Sqrt(hottest / (inside + outside));
    }

    // Rows (A, B) and (C, D).
    private readonly record struct Matrix(double A, double B, double C, double D)
    {
        private const int Halvings = 14;

        public Matrix Times(Matrix other) => new(A * other.A + B * other.C, A * other.B + B * other.D, C * other.A + D * other.C, C * other.B + D * other.D);

        public Matrix Inverse() => A * D - B * C is var size ? new(D / size, -B / size, -C / size, A / size) : default;

        // The part of a difference that is left after a time, for a matrix of rates. In place of the exponential function: many equal steps, each one
        // solved for its end. This is stable for each time, and it leaves a little more than the exact part.
        public Matrix Left(double seconds)
        {
            var step = seconds / (1 << Halvings);
            var left = new Matrix(1 - A * step, -B * step, -C * step, 1 - D * step).Inverse();
            for (var i = 0; i < Halvings; i++)
                left = left.Times(left);
            return left;
        }
    }
}
