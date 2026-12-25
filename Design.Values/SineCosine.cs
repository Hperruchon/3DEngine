namespace Design.Values;

// Our own sine and cosine (docs/design/sheets/pieces-reliees.md, section 3.3). The functions of the system can give other bits on another
// platform (CLAUDE.md, "Determinism rules"). This file uses additions, subtractions, products and Math.Floor only, so each platform gives
// the same bits. A result is less than 1e-12 from the exact one for the given double, and the test sees less than 1e-15.
public static class SineCosine
{
    // One degree in radians.
    public const double Degree = 0.017453292519943295;

    // A quarter turn in two parts. The first part has 33 bits, so its product with a count below 2^20 is exact.
    private const double QuarterTurn = 1.57079632673412561417;
    private const double QuarterTurnRest = 6.07710050650619224932e-11;
    private const double QuarterTurnsPerRadian = 0.63661977236758134308;
    private const double TooManyQuarterTurns = 1 << 20;

    public static (double Sine, double Cosine) Of(double radians)
    {
        // The angle less the nearest whole count of quarter turns is between minus and plus one eighth of a turn.
        var quarters = Math.Floor(radians * QuarterTurnsPerRadian + 0.5);
        if (!(Math.Abs(quarters) < TooManyQuarterTurns))
            throw new ArgumentOutOfRangeException(nameof(radians), "The angle is too large for our own sine, or it is not a number.");
        var rest = radians - quarters * QuarterTurn - quarters * QuarterTurnRest;

        // The Taylor series, to the power 17 for the sine and 18 for the cosine. Each divisor is a factorial, which a double holds exactly.
        var square = rest * rest;
        var sine = rest + rest * square * (-1.0 / 6 + square * (1.0 / 120 + square * (-1.0 / 5040 + square * (1.0 / 362880
            + square * (-1.0 / 39916800 + square * (1.0 / 6227020800 + square * (-1.0 / 1307674368000 + square * (1.0 / 355687428096000))))))));
        var cosine = 1 + square * (-1.0 / 2 + square * (1.0 / 24 + square * (-1.0 / 720 + square * (1.0 / 40320 + square * (-1.0 / 3628800
            + square * (1.0 / 479001600 + square * (-1.0 / 87178291200 + square * (1.0 / 20922789888000 + square * (-1.0 / 6402373705728000)))))))));

        return ((int)quarters & 3) switch
        {
            0 => (sine, cosine),
            1 => (cosine, -sine),
            2 => (-sine, -cosine),
            _ => (-cosine, sine),
        };
    }
}
