using Design.Values;

namespace Design.Mechanics.Ground;

// The largest force between a part and a hard floor in a shock, in N (docs/design/sheets/sol-chocs-marche.md, section 6.5). It depends on how soft the leg is, so it
// has two ends, and the strength check uses the high one.
public static class ShockForce
{
    // mass       the mass that the point feels along the normal, in kg: 1 / Wnn.
    // speed      how fast the point comes to the plane, in m/s.
    // gravity    in m/s2.
    // softest    the lowest stiffness of the parts behind the contact, in N/m.
    // radius     the radius of the point, in m.
    // young      the stiffness of the material, in Pa. poisson: its Poisson number.
    //
    // The formula of Hertz does not count the weight. With it, the largest depth d has 0.4 K d^2.5 = m g d + m v²/2, so the force is 2.5 m g + 1.25 m v²/d, and d is
    // not smaller than with no weight. So the force of Hertz and 2.5 weights are never below the true force. When Hertz alone is not above the low end, the weight
    // decides and there is no high end.
    public static LowHigh Of(double mass, double speed, double gravity, double softest, double radius, LowHigh young, LowHigh poisson)
    {
        var low = OnSpring(mass, speed, gravity, softest);
        var high = young.High is { } most && poisson.High is { } wide ? OnBall(mass, speed, radius, most, wide) : (double?)null;
        return new(low, null, high > low ? high + 2.5 * mass * gravity : null, high > low ? (ValueState)Math.Min((int)young.State, (int)poisson.State) : ValueState.Unknown);
    }

    // The parts behind the contact bend like one spring.
    public static double OnSpring(double mass, double speed, double gravity, double stiffness)
    {
        var weight = mass * gravity;
        return weight + Math.Sqrt(weight * weight + stiffness * mass * speed * speed);
    }

    // Only the contact itself gives: a ball on a rigid floor (Hertz). F⁵ = K² (1.25 m v²)³.
    public static double OnBall(double mass, double speed, double radius, double young, double poisson)
    {
        var stiffness = 4.0 / 3 * (young / (1 - poisson * poisson)) * Math.Sqrt(radius);
        var energy = 1.25 * mass * speed * speed;
        return FifthRoot(stiffness * stiffness * energy * energy * energy);
    }

    // Newton steps from above the root: each one is smaller than the one before, until only the rounding is left. No Pow (CLAUDE.md, determinism rule 1).
    private static double FifthRoot(double number)
    {
        if (!(number > 0 && double.IsFinite(number)))
            return number;
        for (var root = Math.Max(number, 1); ;)
        {
            var next = (4 * root + number / (root * root * root * root)) / 5;
            if (!(next < root))
                return root;
            root = next;
        }
    }
}
