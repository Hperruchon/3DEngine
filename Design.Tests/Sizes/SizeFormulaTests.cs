using System.Globalization;
using System.Text.Json.Nodes;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Sizes;

// SIZE-3 to 6 and the bits and characters of SIZE-15, with the numbers of Cases/ (row B17.18).
public class SizeFormulaTests
{
    // name = formula : kind, in the stored form. The id is the name.
    private static readonly Dictionary<string, NamedSize> Sizes = new[]
    {
        ("c1", "0.1+0.2", SizeKind.Number), ("a", "{b}+1", SizeKind.Number), ("b", "{c}*2", SizeKind.Number), ("c", "{a}/3", SizeKind.Number),
        ("d", "{d}+1", SizeKind.Number), ("place", "100", SizeKind.Length), ("paroi", "3.2", SizeKind.Length), ("jeu", "0.33", SizeKind.Length),
        ("n", "4", SizeKind.Count), ("p", "4294967296*4294967296*4294967296*4294967296", SizeKind.Number), ("q", "{p}*{p}", SizeKind.Number),
    }.ToDictionary(size => size.Item1, size => new NamedSize(size.Item1, size.Item1, size.Item2, size.Item3));

    private static SizeResult Read(string text, SizeKind kind = SizeKind.Number, bool comma = false)
        => SizeFormula.Read(text, kind, comma, name => Sizes.GetValueOrDefault(name.Trim('{', '}')));

    private static double Answer(int number, string name)
        => (double)JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Sizes", "Cases", $"size-{number}.json"))!["answers"]!.AsArray()
            .Single(answer => (string?)answer!["name"] == name)!["value"]!;

    [Fact]
    public void The_accepted_formulas_give_the_exact_value()
    {
        (string Text, SizeKind Kind, bool Comma, double Value, string Stored)[] cases =
        [
            ("0.1 + 0.2", SizeKind.Number, false, Answer(3, "c"), "0.1+0.2"),
            ("c1 - 0.3", SizeKind.Number, false, Answer(3, "second"), "{c1}-0.3"),
            ("1/3×3", SizeKind.Number, false, Answer(3, "third"), "1/3*3"),
            ("place/jeu", SizeKind.Number, false, Answer(5, "third: value"), "{place}/{jeu}"),
            ("min(3,5;4)", SizeKind.Number, true, Answer(6, "value of each"), "min(3.5,4)"),
            ("min(3.5,4)", SizeKind.Number, false, Answer(6, "value of each"), "min(3.5,4)"),
            ("MAX(place ÷ n, 2, -(-30))", SizeKind.Length, false, 30, "max({place}/{n},2,-(-30))"),
            ("(q-1)*(q+1)", SizeKind.Number, false, Math.ScaleB(1, 512), "({q}-1)*({q}+1)"),
        ];
        foreach (var (text, kind, comma, value, stored) in cases)
        {
            var result = Read(text, kind, comma);
            Assert.True(result.Fault is null, $"{text}: {result.Fault}");
            Assert.Equal(BitConverter.DoubleToInt64Bits(value), BitConverter.DoubleToInt64Bits(result.Value!.Value));
            Assert.Equal(stored, result.Stored);
        }
    }

    [Fact]
    public void The_refused_formulas_give_their_code_and_their_position()
    {
        (string Text, SizeKind Kind, string Code, int At, string? Detail)[] cases =
        [
            ("a", SizeKind.Number, SizeFormula.Circle, 0, "a, b, c, a"),
            ("d", SizeKind.Number, SizeFormula.Circle, 0, "d, d"),
            ("5/(2-2)", SizeKind.Number, SizeFormula.Unreadable, 1, null),
            ("place*paroi", SizeKind.Length, SizeFormula.WrongUnit, 0, null),
            ("place", SizeKind.Count, SizeFormula.WrongUnit, 0, null),
            ("place + n", SizeKind.Length, SizeFormula.WrongUnit, 6, null),
            ("7/2", SizeKind.Count, SizeFormula.NotWhole, 0, "3.5"),
            ("q*q", SizeKind.Number, SizeFormula.OverLimit, 1, null),
            (new string('1', 65), SizeKind.Number, SizeFormula.OverLimit, 0, null),
            ("", SizeKind.Number, SizeFormula.Unreadable, 0, null),
            ("2 3", SizeKind.Number, SizeFormula.Unreadable, 2, null),
            ("1 + #", SizeKind.Number, SizeFormula.Unreadable, 4, null),
            ("(2", SizeKind.Number, SizeFormula.Unreadable, 2, null),
            ("min(2)", SizeKind.Number, SizeFormula.Unreadable, 5, null),
            ("2+pi", SizeKind.Number, SizeFormula.Unreadable, 2, null),
            ("\uD800", SizeKind.Number, SizeFormula.Unreadable, 0, null),
            (new string('(', 64), SizeKind.Number, SizeFormula.Unreadable, 64, null),
        ];
        foreach (var (text, kind, code, at, detail) in cases)
        {
            var result = Read(text, kind);
            Assert.True(result is { Value: null, Stored: null }, text);
            Assert.Equal((text, code, at, detail), (text, result.Fault!.Code, result.Fault.At, result.Fault.Detail));
        }
    }

    // A second way: decimal arithmetic for sums and products of short numbers, which it holds exactly.
    [Fact]
    public void Random_sums_agree_with_decimal_arithmetic()
    {
        var random = new Random(17);
        for (var i = 0; i < 2000; i++)
        {
            decimal Next() => random.Next(100_000) / 1000m;
            var (a, b, c, d) = (Next(), Next(), Next(), Next());
            var result = Read(FormattableString.Invariant($"{a}-{b}*({c}-{d})"));
            Assert.Equal(double.Parse((a - b * (c - d)).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture), result.Value);
        }
    }
}
