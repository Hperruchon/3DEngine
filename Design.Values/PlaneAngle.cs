namespace Design.Values;

// Our own arc tangent and arc sine: the functions of the system can give other bits on another platform (CLAUDE.md, "Determinism rules").
public static class PlaneAngle
{
    // The angle in [0, π/2] whose sine is between 0 and 1.
    public static double OfSine(double sine) => Of(Math.Sqrt(Math.Max(0, (1 - sine) * (1 + sine))), sine);

    // The angle in [0, 2π] of the direction (x, y), not both zero, counter-clockwise from the axis x. It uses + - *
    // / and sqrt only, so it gives the same bits on each platform, and the determinism gate refuses
    // Math.Atan2 (CLAUDE.md, determinism rule 1). TASK-0438 (finding E232): a direction just under the axis x, as (1, -1e-17),
    // gives exactly 2π, because 2π less a very small angle rounds up to 2π. The caller takes 2π as a full turn.
    public static double Of(double x, double y)
    {
        if (y == 0)
            return x > 0 ? 0 : Math.PI;
        if (x == 0)
            return y > 0 ? Math.PI / 2 : 3 * Math.PI / 2;
        var a = Atan(Math.Abs(y) / Math.Abs(x));
        return x > 0 ? (y > 0 ? a : (2 * Math.PI) - a) : (y > 0 ? Math.PI - a : Math.PI + a);
    }

    // The angle in (0, π/2) whose tangent is t > 0. Above 1 it is π/2 less the angle of 1 / t. Each step tan(φ / 2) =
    // tan φ / (1 + √(1 + tan² φ)) halves the angle, until the tangent is below 1e-3; there the series t - t³/3 + t⁵/5 - t⁷/7
    // has an error below 1e-24 of the angle. The halvings then double the angle back exactly. TASK-0438 (finding E232): each
    // halving rounds, so the result is at most about ten units of the last place from the true angle (8.8 in the probe of
    // the review against a reference of 240 bits); MeasureQueryTests holds ten units against Math.Atan.
    private static double Atan(double t)
    {
        if (t > 1)
            return (Math.PI / 2) - Atan(1 / t);
        var halvings = 0;
        while (t > 1e-3)
        {
            t /= 1 + Math.Sqrt(1 + (t * t));
            halvings++;
        }

        var t2 = t * t;
        return t * (1 - (t2 * ((1.0 / 3) - (t2 * ((1.0 / 5) - (t2 / 7)))))) * (1 << halvings);
    }
}
