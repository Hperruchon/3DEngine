using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace Design.Values;

// What a formula must give: a length in mm, a number, or a whole number.
public enum SizeKind { Length, Number, Count }

// A named size, with its formula in the stored form.
public sealed record NamedSize(string Id, string Name, string Formula, SizeKind Kind);

// Why a formula has no value. At is the position in the typed formula, or in the formula of the size InSize. Detail is the same in
// each language: the names of a circle, or the number that is not whole.
public sealed record SizeFault(string Code, string Message, int At, string? InSize, string? Detail);

// The value and the stored text, or the fault alone.
public sealed record SizeResult(double? Value, string? Stored, SizeFault? Fault);

// The reader of the formulas of the named sizes (row B17.18, sheet plus-de-formes, E6). It calculates with exact fractions and gives
// the nearest double at the end. The grammar, with spaces permitted between two parts:
//
//   sum     = product { ("+" | "-") product }
//   product = unary { ("*" | "/") unary }
//   unary   = "-" unary | number | name | "{" id "}" | "(" sum ")" | ("min" | "max") "(" sum "," sum { "," sum } ")"
//
// Client.Core/Numeric/Expression.cs stays the reader of the number pad: it has sqrt and pi, which are no fractions, and no names.
public static partial class SizeFormula
{
    public const string Unreadable = "E-NAMEDSIZE-FORMULA";
    public const string WrongUnit = "E-NAMEDSIZE-UNIT";
    public const string Circle = "E-NAMEDSIZE-CIRCLE";
    public const string OverLimit = "E-NAMEDSIZE-LIMIT";
    public const string NotWhole = "E-NAMEDSIZE-COUNT";

    private const int MaximumLength = 64;
    private const int MaximumSizes = 200;
    private const int MaximumBits = 512;

    // With decimalComma, the comma is the decimal mark and ";" separates two arguments. find gets a name as typed, or an id in its
    // braces, and gives null for a size that does not exist.
    public static SizeResult Read(string text, SizeKind kind, bool decimalComma, Func<string, NamedSize?> find)
    {
        try
        {
            // Each change is one sign for one sign, so a position stays true.
            var (value, stored) = new Reader(find).Formula(decimalComma ? text.Replace(',', '.').Replace(';', ',') : text, kind);
            return new SizeResult(value.ToDouble(), stored, null);
        }
        catch (RefusedException refused)
        {
            return new SizeResult(null, null, refused.Fault);
        }
    }

    [GeneratedRegex(@"\G\s*(\{[^{}]*\}|\p{L}[\p{L}\p{M}\p{Nd}_]*|[0-9]+(?:\.[0-9]+)?|\.[0-9]+|[-+*/(),])", RegexOptions.CultureInvariant)]
    private static partial Regex Part();

    private sealed class RefusedException(SizeFault fault) : Exception(fault.Message)
    {
        public SizeFault Fault { get; } = fault;
    }

    // Power is the power of length: 1 for mm, 2 for mm x mm. A bare value comes from typed numbers only, and counts as mm beside a length.
    private readonly record struct Quantity(Fraction Value, int Power, bool Bare);

    private sealed class Reader(Func<string, NamedSize?> find)
    {
        // The sizes that have their value, by "{id}": each is calculated one time.
        private readonly Dictionary<string, Quantity> _known = [];
        private readonly List<NamedSize> _open = [];
        private List<(string Text, int At)> _parts = [];
        private int _next;

        public (Fraction Value, string Stored) Formula(string text, SizeKind kind)
        {
            var parts = Parts(text);

            // The sizes come before the formula that uses them, so the depth of the calls does not multiply.
            for (var i = 0; i < parts.Count; i++)
            {
                var (part, at) = parts[i];
                if (Function(part) is { } function)
                    parts[i] = (function, at);
                else if ((part[0] == '{' || char.IsLetter(part[0])) && find(part) is { } size)
                {
                    parts[i] = ($"{{{size.Id}}}", at);
                    if (!_known.ContainsKey(parts[i].Text))
                        _known[parts[i].Text] = ValueOf(size, at);
                }
            }

            (_parts, _next) = (parts, 0);
            var result = Sum();
            if (_next < _parts.Count)
                throw Unexpected();
            if (result.Power != (kind == SizeKind.Length && !result.Bare ? 1 : 0))
                throw Refused(WrongUnit, kind == SizeKind.Length ? "The result of the formula is not a length." : "The result of the formula has a unit, and a number is needed.", 0);
            if (kind == SizeKind.Count && !result.Value.Down.IsOne)
            {
                var number = result.Value.ToDouble().ToString("R", CultureInfo.InvariantCulture);
                throw Refused(NotWhole, $"{number} is not a whole number.", 0, number);
            }

            return (result.Value, string.Concat(parts.Select(part => part.Text)));
        }

        private Quantity ValueOf(NamedSize size, int at)
        {
            var start = _open.FindIndex(open => open.Id == size.Id);
            if (start >= 0)
            {
                var chain = string.Join(", ", _open.Skip(start).Append(size).Select(open => open.Name));
                throw Refused(Circle, $"A size cannot depend on itself: {chain}.", at, chain);
            }

            if (_open.Count + _known.Count >= MaximumSizes)
                throw Refused(OverLimit, $"A formula uses {MaximumSizes} named sizes at most.", at);
            _open.Add(size);
            var (value, _) = Formula(size.Formula, size.Kind);
            _open.RemoveAt(_open.Count - 1);
            return new Quantity(value, size.Kind == SizeKind.Length ? 1 : 0, false);
        }

        private List<(string Text, int At)> Parts(string text)
        {
            text = text.Replace('×', '*').Replace('÷', '/').Replace('−', '-');
            var parts = new List<(string, int)>();
            var (end, length) = (0, text.Length);
            for (var match = Part().Match(text); match.Success; match = match.NextMatch())
            {
                var part = match.Groups[1];
                parts.Add((part.Value, part.Index));
                end = part.Index + part.Length;

                // An id is not what the person typed: it counts as one character.
                if (part.Value[0] == '{')
                    length -= part.Length - 1;
            }

            if (length > MaximumLength)
                throw Refused(OverLimit, $"A formula has {MaximumLength} characters at most.", 0);
            while (end < text.Length && char.IsWhiteSpace(text[end]))
                end++;
            if (end < text.Length)
                throw Refused(Unreadable, $"The formula cannot be read at character {end + 1}.", end);
            if (parts.Count == 0)
                throw Refused(Unreadable, "The formula is empty.", 0);
            return parts;
        }

        private Quantity Sum()
        {
            var left = Product();
            while (Take("+", "-") is { } sign)
            {
                var right = Product();
                left = Checked(sign.Text == "+" ? left.Value + right.Value : left.Value - right.Value, Same(left, right, sign.At), left.Bare && right.Bare, sign.At);
            }

            return left;
        }

        private Quantity Product()
        {
            var left = Unary();
            while (Take("*", "/") is { } sign)
            {
                var right = Unary();
                var times = sign.Text == "*";
                if (!times && right.Value.Up.IsZero)
                    throw Refused(Unreadable, "A division by zero has no value.", sign.At);
                left = Checked(times ? left.Value * right.Value : left.Value / right.Value, times ? left.Power + right.Power : left.Power - right.Power, left.Bare && right.Bare, sign.At);
            }

            return left;
        }

        private Quantity Unary()
        {
            if (Take("-") is not null)
            {
                var value = Unary();
                return value with { Value = new Fraction(-value.Value.Up, value.Value.Down) };
            }

            if (Take("(") is not null)
            {
                var inside = Sum();
                Need(")");
                return inside;
            }

            if (Take("min", "max") is { } function)
                return Extreme(function.Text == "min" ? -1 : 1);
            if (_next == _parts.Count)
                throw Unexpected();

            var (text, at) = _parts[_next];
            if (_known.TryGetValue(text, out var known))
            {
                _next++;
                return known;
            }

            if (text[0] == '{' || char.IsLetter(text[0]))
                throw Refused(Unreadable, $"'{text}' is not a named size.", at);
            if (text[0] != '.' && !char.IsAsciiDigit(text[0]))
                throw Unexpected();
            _next++;
            var point = text.IndexOf('.');
            var decimals = point < 0 ? 0 : text.Length - point - 1;
            var digits = BigInteger.Parse(text.Replace(".", ""), NumberStyles.None, CultureInfo.InvariantCulture);
            return Checked(new Fraction(digits, BigInteger.Parse("1" + new string('0', decimals), CultureInfo.InvariantCulture)), 0, true, at);
        }

        // The largest argument for side 1, the smallest for side -1.
        private Quantity Extreme(int side)
        {
            Need("(");
            var best = Sum();
            for (var comma = Need(","); ;)
            {
                var other = Sum();
                var value = (other.Value - best.Value).Up.Sign == side ? other.Value : best.Value;
                best = new Quantity(value, Same(best, other, comma.At), best.Bare && other.Bare);
                if (Take(")") is not null)
                    return best;
                comma = Need(",");
            }
        }

        private int Same(Quantity a, Quantity b, int at)
            => a.Power == b.Power || (b.Bare && a.Power == 1) ? a.Power
                : a.Bare && b.Power == 1 ? 1
                : throw Refused(WrongUnit, "A length and a value that is not a length do not go together here.", at);

        private Quantity Checked(Fraction value, int power, bool bare, int at)
            => value.Bits <= MaximumBits ? new Quantity(value, power, bare) : throw Refused(OverLimit, $"A number of the formula has more than {MaximumBits} bits.", at);

        private (string Text, int At)? Take(params ReadOnlySpan<string> texts)
            => _next < _parts.Count && texts.Contains(_parts[_next].Text) ? _parts[_next++] : null;

        private (string Text, int At) Need(string text) => Take(text) ?? throw Unexpected();

        private static string? Function(string part)
            => part.Equals("min", StringComparison.OrdinalIgnoreCase) ? "min" : part.Equals("max", StringComparison.OrdinalIgnoreCase) ? "max" : null;

        private RefusedException Unexpected()
            => _next < _parts.Count
                ? Refused(Unreadable, $"The formula cannot be read at character {_parts[_next].At + 1}.", _parts[_next].At)
                : Refused(Unreadable, "The formula is not complete.", _parts[^1].At + _parts[^1].Text.Length);

        private RefusedException Refused(string code, string message, int at, string? detail = null)
            => new(new SizeFault(code, message, at, _open.LastOrDefault()?.Name, detail));
    }
}
