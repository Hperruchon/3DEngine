using System.Numerics;

namespace Design.Values;

// A decimal number as the person typed it, with its exact value: Digits / Scale. "1.10" stays "1.10" (ADR-0295 item 4).
// The form is an optional minus, digits, and an optional point with digits. The window changes a comma to a point before it
// sends the text.
public sealed class DecimalText
{
    // With this limit, a number and its exact change of unit stay far inside the range of a double.
    private const int MaxLength = 40;

    public string Text { get; }

    internal BigInteger Digits { get; }

    internal BigInteger Scale { get; }

    private DecimalText(string text, BigInteger digits, BigInteger scale) => (Text, Digits, Scale) = (text, digits, scale);

    // Gives null when the text has another form.
    public static DecimalText? Read(string text)
    {
        var start = text.StartsWith('-') ? 1 : 0;
        var point = text.IndexOf('.');
        if (text.Length > MaxLength || text.Length == start || point == start || point == text.Length - 1)
            return null;

        var (digits, scale) = (BigInteger.Zero, BigInteger.One);
        for (var i = start; i < text.Length; i++)
        {
            if (i == point)
                continue;
            if (!char.IsAsciiDigit(text[i]))
                return null;
            digits = digits * 10 + (text[i] - '0');
            if (point >= 0 && i > point)
                scale *= 10;
        }
        return new DecimalText(text, start == 1 ? -digits : digits, scale);
    }
}
