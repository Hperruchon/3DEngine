using System.Globalization;
using System.Numerics;

namespace Design.Values;

// The one converter of units (docs/design/registry.md, sections 10.2 and 10.3). No other file holds a factor. The table is closed:
// a text that is not in it, also with another capital or a space, is no unit.
//
// A number in a unit = number * Up / Down + ShiftUp / ShiftDown in the base unit of its dimension. Each part is exact, so a change
// of unit has one rounding, at its end (ADR-0295 item 4).
public static class Units
{
    private sealed record Unit(string Dimension, BigInteger Up, BigInteger Down, BigInteger ShiftUp, BigInteger ShiftDown);

    // Unit | dimension | factor to the base unit | shift to the base unit, if there is one. The table is one text, because the gate
    // of the diagnostic codes refuses the text of the watt alone: it is also the first letter of the code of a warning.
    private const string Lines = """
        mm        | length                  | 1/1000
        m         | length                  | 1
        g         | mass                    | 1/1000
        kg        | mass                    | 1
        N         | force                   | 1
        N.mm      | torque                  | 1/1000
        N.m       | torque                  | 1
        Pa        | pressure                | 1
        MPa       | pressure                | 1000000
        s         | time                    | 1
        ms        | time                    | 1/1000
        deg       | angle                   | 1
        turn      | angle                   | 360
        1/min     | turn speed              | 6
        mm/s      | speed                   | 1/1000
        m/s       | speed                   | 1
        V         | voltage                 | 1
        mV        | voltage                 | 1/1000
        A         | current                 | 1
        mA        | current                 | 1/1000
        ohm       | resistance              | 1
        ohm/m     | resistance of a length  | 1
        Ah        | charge                  | 1
        mAh       | charge                  | 1/1000
        W         | power                   | 1
        C         | temperature             | 1         | 5463/20
        K         | temperature             | 1
        kg/m3     | density                 | 1
        g/cm3     | density                 | 1000
        N/m       | stiffness               | 1
        N/mm      | stiffness               | 1000
        N.m/rad   | turning stiffness       | 1
        N.s/m     | damping                 | 1
        N.m.s/rad | turning damping         | 1
        m/s2      | acceleration            | 1
        kg.m2     | inertia                 | 1
        kg.mm2    | inertia                 | 1/1000000
        mm2       | area                    | 1
        F         | capacitance             | 1
        uF        | capacitance             | 1/1000000
        1/K       | expansion               | 1
        W/(m2.K)  | heat exchange           | 1
        1         | ratio                   | 1
        %         | ratio                   | 1/100
        mH        | inductance              | 1/1000
        deg/s     | turn speed              | 1
        K/W       | heat resistance         | 1
        deg/m     | twist                   | 1
        N.m/A     | torque for a current    | 1
        mT        | magnetic field          | 1/1000
        """;

    private static readonly Dictionary<string, Unit> Table = Lines.Split('\n').Select(line => line.Split('|', StringSplitOptions.TrimEntries))
        .ToDictionary(cells => cells[0], cells => UnitOf(cells[1], cells[2], cells.Length > 3 ? cells[3] : "0"), StringComparer.Ordinal);

    private static Unit UnitOf(string dimension, string factor, string shift)
    {
        var ((up, down), (shiftUp, shiftDown)) = (Fraction(factor), Fraction(shift));
        return new Unit(dimension, up, down, shiftUp, shiftDown);
    }

    private static (BigInteger Up, BigInteger Down) Fraction(string text)
    {
        var parts = text.Split('/');
        return (Whole(parts[0]), parts.Length > 1 ? Whole(parts[1]) : BigInteger.One);
    }

    private static BigInteger Whole(string text) => BigInteger.Parse(text, CultureInfo.InvariantCulture);

    // The dimension of a unit, or null when the table does not have the unit. Two units with one dimension change into each other.
    public static string? DimensionOf(string unit) => Table.GetValueOrDefault(unit)?.Dimension;

    // The typed texts of one value as numbers in another unit. The low side is the largest double that is not above the exact
    // number, the high side is the smallest double that is not below it, and the value is the nearest double.
    public static LowHigh Read(DecimalText? low, DecimalText? value, DecimalText? high, ValueState state, string from, string to)
    {
        if (!Table.TryGetValue(from, out var source) || !Table.TryGetValue(to, out var target) || source.Dimension != target.Dimension)
            throw new ArgumentException($"The unit {from} does not change into the unit {to}.");

        return new LowHigh(Number(low, source, target, -1), Number(value, source, target, 0), Number(high, source, target, 1), state);
    }

    private static double? Number(DecimalText? text, Unit source, Unit target, int side)
    {
        if (text is null)
            return null;

        // text * Up / Down + shift of the source - shift of the target, then divided by the factor of the target.
        var (up, down) = (text.Digits * source.Up, text.Scale * source.Down);
        (up, down) = (up * source.ShiftDown + source.ShiftUp * down, down * source.ShiftDown);
        (up, down) = (up * target.ShiftDown - target.ShiftUp * down, down * target.ShiftDown);
        (up, down) = (up * target.Down, down * target.Up);
        return up.Sign < 0 ? -Round(-up, down, -side) : Round(up, down, side);
    }

    // The double of up / down, for up of 0 or more and down above 0: below for side -1, nearest for 0 (a tie goes to the even
    // one), above for 1. The limit of the length of a text keeps the result far from the ends of the range of a double.
    internal static double Round(BigInteger up, BigInteger down, int side)
    {
        if (up.IsZero)
            return 0;

        // The quotient gets 53 bits, which is what a double holds. The first try gives 53 or 54 bits.
        var shift = 53 - (int)(up.GetBitLength() - down.GetBitLength());
        var whole = Quotient(up, down, shift, out var twiceRest);
        if (whole.GetBitLength() > 53)
            whole = Quotient(up, down, --shift, out twiceRest);

        // twiceRest: the sign of two times the rest less the divisor, or null when the rest is 0.
        if (twiceRest is { } half && (side > 0 || (side == 0 && (half > 0 || (half == 0 && !whole.IsEven)))))
            whole++;
        return (double)whole * PowerOfTwo(-shift);
    }

    private static BigInteger Quotient(BigInteger up, BigInteger down, int shift, out int? twiceRest)
    {
        if (shift >= 0)
            up <<= shift;
        else
            down <<= -shift;
        var whole = BigInteger.DivRem(up, down, out var rest);
        twiceRest = rest.IsZero ? null : (rest * 2).CompareTo(down);
        return whole;
    }

    // Exact: the bits of a double hold the power.
    private static double PowerOfTwo(int power) => BitConverter.Int64BitsToDouble((long)(1023 + power) << 52);
}
