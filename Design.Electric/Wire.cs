namespace Design.Electric;

public static class Wire
{
    // The growth of the resistance of copper for each degree, from its value at 20 °C.
    internal const double GrowthPerCelsius = 0.00393;

    // The resistance of one wire, there or back: a load needs two.
    public static double Ohm(double ohmPerMetre20, double metres, double celsius)
        => ohmPerMetre20 * metres * (1 + GrowthPerCelsius * (celsius - 20));
}
