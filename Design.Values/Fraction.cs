using System.Numerics;

namespace Design.Values;

// An exact fraction in its lowest terms: the sign is in Up, and Down is above 0. Design.Kernel.Rational is not used, because
// this project references no project (ADR-0295 item 1).
internal readonly struct Fraction
{
    public BigInteger Up { get; }

    public BigInteger Down { get; }

    public Fraction(BigInteger up, BigInteger down)
    {
        var common = BigInteger.GreatestCommonDivisor(up, down) * down.Sign;
        (Up, Down) = (up / common, down / common);
    }

    // The bits of the longer of the two whole numbers.
    public long Bits => Math.Max(BigInteger.Abs(Up).GetBitLength(), Down.GetBitLength());

    public static Fraction operator +(Fraction a, Fraction b) => new(a.Up * b.Down + b.Up * a.Down, a.Down * b.Down);

    public static Fraction operator -(Fraction a, Fraction b) => new(a.Up * b.Down - b.Up * a.Down, a.Down * b.Down);

    public static Fraction operator *(Fraction a, Fraction b) => new(a.Up * b.Up, a.Down * b.Down);

    public static Fraction operator /(Fraction a, Fraction b) => new(a.Up * b.Down, a.Down * b.Up);

    // The nearest double; a tie goes to the even one.
    public double ToDouble() => Up.Sign < 0 ? -Units.Round(-Up, Down, 0) : Units.Round(Up, Down, 0);
}
