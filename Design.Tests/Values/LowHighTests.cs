using Design.Kernel;
using Design.Values;

namespace Design.Tests.Values;

// The sides of LowHigh stay on the safe side (ADR-0295 item 3). The exact answers come from the fractions of Design.Kernel.
public class LowHighTests
{
    private static LowHigh Of(double? low, double? value, double? high, ValueState state = ValueState.Sheet) => new(low, value, high, state);

    [Fact]
    public void A_Sum_That_Is_Not_Exact_Moves_Its_Wrong_Side_By_One_Step()
    {
        // The nearest double of 0.1 + 0.2 is 0.30000000000000004, which is above the exact sum of the two doubles.
        var sum = LowHigh.Exact(0.1).Plus(LowHigh.Exact(0.2));
        Assert.Equal((0.3, 0.30000000000000004, 0.30000000000000004), (sum.Low, sum.Value, sum.High));

        // An exact sum does not move, so an exact size on a limit stays on the limit.
        var exact = LowHigh.Exact(10.5).Minus(LowHigh.Exact(0.25));
        Assert.Equal((10.25, 10.25, 10.25), (exact.Low, exact.Value, exact.High));
    }

    [Fact]
    public void Each_Operation_Holds_The_Exact_Result()
    {
        var random = new Random(280);
        for (var i = 0; i < 20_000; i++)
        {
            var (a, b) = (Range(random, false), Range(random, false));
            var positive = Range(random, true);
            Holds(a.Plus(b), a, b, (x, y) => x + y);
            Holds(a.Minus(b), a, b, (x, y) => x - y);
            Holds(a.Times(b), a, b, (x, y) => x * y);
            Holds(a.DividedBy(positive), a, positive, (x, y) => x / y);
        }
    }

    [Fact]
    public void A_Square_Root_Holds_The_Exact_Root()
    {
        var random = new Random(1613);
        for (var i = 0; i < 20_000; i++)
        {
            var a = Range(random, true);
            var root = a.SquareRoot();
            // Each side, then one step and two steps nearer: the square of the last one is past the exact number.
            var (low, high) = (At(root.Low), At(root.High));
            Assert.True(low * low <= At(a.Low) && high * high >= At(a.High), $"{root.Low} to {root.High} does not hold the root of {a.Low} to {a.High}");
            var (above, below) = (At(Math.BitIncrement(Math.BitIncrement(root.Low!.Value))), At(Math.BitDecrement(Math.BitDecrement(root.High!.Value))));
            Assert.True(above * above > At(a.Low) && below * below < At(a.High), $"{root.Low} to {root.High} is too wide");
        }

        Assert.Equal((0.0, 0.0, 0.0), Sides(LowHigh.Exact(0).SquareRoot()));
        Assert.Equal(((double?)Math.BitDecrement(1), (double?)2, (double?)null), Sides(Of(1, 4, null).SquareRoot()));
        // The number can be below 0, so it can have no root.
        Assert.Equal(((double?)null, (double?)2, (double?)null), Sides(Of(-1, 4, 9).SquareRoot()));
        Assert.Equal(((double?)null, (double?)null, (double?)null), Sides(Of(-9, -4, -1).SquareRoot()));
        Assert.Equal(ValueState.Supposed, Of(1, 4, 9, ValueState.Supposed).SquareRoot().State);
    }

    // The exact results at the four corners give the exact range. The range of the type holds it, and it is at most two steps wider
    // on each side.
    private static void Holds(LowHigh result, LowHigh a, LowHigh b, Func<Rational, Rational, Rational> exact)
    {
        Rational[] corners =
        [
            exact(At(a.Low), At(b.Low)), exact(At(a.Low), At(b.High)), exact(At(a.High), At(b.Low)), exact(At(a.High), At(b.High)),
        ];
        var (least, most) = (corners.Min(), corners.Max());
        Assert.True(At(result.Low) <= least && At(result.High) >= most, $"{result.Low} to {result.High} does not hold {least} to {most}");
        Assert.True(At(Math.BitIncrement(Math.BitIncrement(result.Low!.Value))) > least, $"{result.Low} is too low for {least}");
        Assert.True(At(Math.BitDecrement(Math.BitDecrement(result.High!.Value))) < most, $"{result.High} is too high for {most}");
    }

    private static Rational At(double? number) => Rational.FromDouble(number!.Value);

    private static LowHigh Range(Random random, bool positive)
    {
        double Next() => (random.NextDouble() - (positive ? 0 : 0.5)) * Math.ScaleB(1, random.Next(-20, 20));
        var numbers = new[] { Next(), Next(), Next() }.Order().ToArray();
        return Of(numbers[0] == 0 && positive ? 1e-9 : numbers[0], numbers[1], numbers[2]);
    }

    [Fact]
    public void A_Missing_Side_Stays_Missing()
    {
        var minimum = Of(2, null, null);
        var typical = Of(null, 3, null);

        Assert.Equal(((double?)5, (double?)null, (double?)null), Sides(minimum.Plus(LowHigh.Exact(3))));
        // The low side of a difference needs the high side of the second value.
        Assert.Equal(((double?)null, (double?)null, (double?)1), Sides(LowHigh.Exact(3).Minus(minimum)));
        Assert.Equal(((double?)Math.BitDecrement(6), (double?)null, (double?)null), Sides(minimum.Times(LowHigh.Exact(3))));
        Assert.Equal(((double?)null, (double?)9, (double?)null), Sides(typical.Times(LowHigh.Exact(3))));
        Assert.Equal(((double?)null, (double?)null, (double?)Math.BitIncrement(1.5)), Sides(LowHigh.Exact(3).DividedBy(minimum)));

        // A value of two signs with a missing side gives no side.
        Assert.Equal(((double?)null, (double?)null, (double?)null), Sides(Of(-1, null, null).Times(LowHigh.Exact(3))));
    }

    [Fact]
    public void A_Divisor_That_Can_Be_Zero_And_A_Result_That_Is_Too_Large_Give_No_Side()
    {
        Assert.Equal(((double?)null, (double?)6, (double?)null), Sides(LowHigh.Exact(3).DividedBy(Of(0, 0.5, 1))));
        Assert.Equal(((double?)null, (double?)null, (double?)null), Sides(LowHigh.Exact(3).DividedBy(LowHigh.Exact(0))));
        Assert.Equal(((double?)double.MaxValue, (double?)null, (double?)null), Sides(LowHigh.Exact(1e200).Times(LowHigh.Exact(1e200))));
        Assert.Equal(((double?)double.MaxValue, (double?)null, (double?)null), Sides(LowHigh.Exact(1e308).Plus(LowHigh.Exact(1e308))));
    }

    [Theory]
    [InlineData(ValueState.Standard, ValueState.Measured, ValueState.Measured)]
    [InlineData(ValueState.Supposed, ValueState.Sheet, ValueState.Supposed)]
    [InlineData(ValueState.Supposed, ValueState.Unconfirmed, ValueState.Unconfirmed)]
    [InlineData(ValueState.Unknown, ValueState.Unconfirmed, ValueState.Unknown)]
    [InlineData(ValueState.Chosen, ValueState.Typed, ValueState.Chosen)]
    public void A_Result_Has_The_Weakest_State(ValueState a, ValueState b, ValueState expected)
    {
        Assert.Equal(expected, Of(1, 1, 1, a).Plus(Of(1, 1, 1, b)).State);
        Assert.Equal(expected, Of(1, 1, 1, b).Times(Of(1, 1, 1, a)).State);
        Assert.Equal(expected, Of(1, 1, 1, b).Minus(Of(1, 1, 1, a)).State);
        Assert.Equal(expected, Of(1, 1, 1, a).DividedBy(Of(1, 1, 1, b)).State);
    }

    [Theory]
    [InlineData(2.0, null, 1.0)]
    [InlineData(2.0, 1.0, null)]
    [InlineData(null, 2.0, 1.0)]
    [InlineData(double.NaN, null, null)]
    [InlineData(null, null, double.PositiveInfinity)]
    public void Sides_In_The_Wrong_Order_And_Numbers_That_Are_Not_Finite_Are_Refused(double? low, double? value, double? high)
        => Assert.Throws<ArgumentException>(() => Of(low, value, high));

    private static (double?, double?, double?) Sides(LowHigh result) => (result.Low, result.Value, result.High);
}
