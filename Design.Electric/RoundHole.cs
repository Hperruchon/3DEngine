using Design.Values;

namespace Design.Electric;

// A plug and its wires in a round hole (docs/design/sheets/electronique.md, sections 4.8 and 4.12). Lengths in mm.
public static class RoundHole
{
    // The factors of the bundle have three decimals, so the true circle is a little larger or smaller than their product.
    private const double Rounding = 0.0002;

    // From 8 wires, the factor is only an upper limit: the circle is not smaller than the one of 7 wires.
    private const int LastExact = 7;
    private const double SevenWires = 3;

    // The smallest circle around the housing, across its way.
    public static double PlugDiagonal(double width, double height) => Math.Sqrt((width * width) + (height * height));

    public static Verdict Plug(double diagonal, double hole) => CircuitChecks.AtMost(diagonal, hole) ? Verdict.Good : Verdict.Refused;

    // The smallest circle around the wires together. Null: this rule does not cover so many wires.
    public static double? WiresDiameter(int count, double wire) => WireHeat.BundleFactor(count) * wire;

    // The wires have the diameters from the thinnest to the thickest one.
    public static Verdict Wires(int count, double thinnest, double thickest, double hole)
    {
        if (WiresDiameter(count, thickest) is not { } most || WiresDiameter(count, thinnest) is not { } equal)
            return Verdict.NotVerified;
        var least = Math.Max(thickest, count > LastExact ? SevenWires * thinnest : equal * (1 - Rounding));
        return CircuitChecks.AtMost(count is 1 or 2 ? most : most * (1 + Rounding), hole) ? Verdict.Good
            : CircuitChecks.AtMost(least, hole) ? Verdict.Depends : Verdict.Refused;
    }
}
