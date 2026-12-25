using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Design.Kernel;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Values;

// The table of units against the expected answers of B2.0 (Design.Tests/Data/Cases/units.json, TASK-0649), and the side of each
// rounding (ADR-0295 item 4).
public class UnitsTests
{
    private static readonly JsonElement Cases = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Data", "Cases", "units.json")).RootElement;

    private static string Text(JsonElement item, string name) => item.GetProperty(name).GetString()!;

    [Fact]
    public void Each_Unit_Has_The_Expected_Dimension_And_Factor()
    {
        var units = Cases.GetProperty("units").EnumerateArray().ToList();
        Assert.Equal(50, units.Count);
        foreach (var unit in units)
        {
            Assert.Equal(Text(unit, "dimension"), Units.DimensionOf(Text(unit, "unit")));
            foreach (var other in units.Where(other => Text(other, "dimension") == Text(unit, "dimension")))
            {
                // x * factor + offset of the first unit, then back through the second one.
                var exact = (Exact("1.10") * Exact(Text(unit, "factor")) + Offset(unit) - Offset(other)) / Exact(Text(other, "factor"));
                Holds("1.10", Text(unit, "unit"), Text(other, "unit"), exact);
            }
        }
        foreach (var refused in Cases.GetProperty("refused").EnumerateArray())
            Assert.Null(Units.DimensionOf(refused.GetString()!));
    }

    [Fact]
    public void The_Expected_Conversions_Come_Back()
    {
        foreach (var item in Cases.GetProperty("conversions").EnumerateArray())
        {
            var from = Text(item, "from").Split(' ', 2);
            var (to, exact) = (Text(item, "to"), Text(item, "exact"));
            if (exact == "refused" || Units.DimensionOf(to) is null)
                Assert.Throws<ArgumentException>(() => Read(from[0], from[1], to));
            else
                Holds(from[0], from[1], to, Exact(exact));
        }
    }

    // Numbers with no exact double, a tie between two doubles, and the longest texts.
    [Theory]
    [InlineData("0.1", "mm", "mm", "0.1")]
    [InlineData("-0.1", "mm", "mm", "-0.1")]
    [InlineData("-2.7", "g", "kg", "-0.0027")]
    [InlineData("1", "deg", "turn", "1/360")]
    [InlineData("0", "C", "K", "273.15")]
    [InlineData("-273.15", "C", "K", "0")]
    [InlineData("9007199254740993", "mm", "mm", "9007199254740993")]
    [InlineData("9007199254740995", "mm", "mm", "9007199254740995")]
    [InlineData("9007199254740991", "mm", "mm", "9007199254740991")]
    [InlineData("9999999999999999999999999999999999999999", "MPa", "Pa", "9999999999999999999999999999999999999999000000")]
    [InlineData("0.00000000000000000000000000000000000001", "uF", "F", "0.00000000000000000000000000000000000000000001")]
    public void Each_Side_Is_The_Nearest_Safe_Double(string text, string from, string to, string exact) => Holds(text, from, to, Exact(exact));

    // The exact number is between the two sides, no double is between them, and the value is the nearest double.
    private static void Holds(string text, string from, string to, Rational exact)
    {
        var read = Read(text, from, to);
        var (low, value, high) = (read.Low!.Value, read.Value!.Value, read.High!.Value);
        Assert.True(Rational.FromDouble(low) <= exact && exact <= Rational.FromDouble(high), $"{text} {from} in {to}: {low} to {high} does not hold {exact}");
        Assert.Equal(Rational.FromDouble(low) == exact ? low : Math.BitIncrement(low), high);
        Assert.Equal(exact.ToDouble(), value);
    }

    private static LowHigh Read(string text, string from, string to)
    {
        var typed = DecimalText.Read(text)!;
        return Units.Read(typed, typed, typed, ValueState.Typed, from, to);
    }

    private static Rational Offset(JsonElement unit) => unit.TryGetProperty("offset", out var offset) ? Exact(offset.GetString()!) : Rational.Zero;

    private static Rational Exact(string text)
    {
        var parts = text.Split('/');
        var places = parts[0].Contains('.') ? parts[0].Length - parts[0].IndexOf('.') - 1 : 0;
        var digits = BigInteger.Parse(parts[0].Replace(".", string.Empty), CultureInfo.InvariantCulture);
        return new Rational(digits, BigInteger.Pow(10, places) * (parts.Length > 1 ? BigInteger.Parse(parts[1], CultureInfo.InvariantCulture) : 1));
    }

    [Fact]
    public void A_Missing_Text_Stays_Missing()
    {
        var read = Units.Read(DecimalText.Read("2"), null, null, ValueState.Sheet, "m", "mm");
        Assert.Equal(((double?)2000, (double?)null, (double?)null, ValueState.Sheet), (read.Low, read.Value, read.High, read.State));
    }

    [Theory]
    [InlineData("1.10", true)]
    [InlineData("-0.5", true)]
    [InlineData("007", true)]
    [InlineData("1234567890123456789012345678901234567890", true)]
    [InlineData("12345678901234567890123456789012345678901", false)]
    [InlineData("", false)]
    [InlineData("-", false)]
    [InlineData("-.5", false)]
    [InlineData(".5", false)]
    [InlineData("5.", false)]
    [InlineData("1.2.3", false)]
    [InlineData("1,5", false)]
    [InlineData("+1", false)]
    [InlineData("1e3", false)]
    [InlineData(" 1", false)]
    [InlineData("١", false)]
    public void A_Decimal_Text_Comes_Back_As_Typed_Or_Is_Refused(string text, bool accepted)
        => Assert.Equal(accepted ? text : null, DecimalText.Read(text)?.Text);
}
