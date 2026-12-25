using Design.Mechanics.Ground;
using Xunit;

namespace Design.Tests.Mechanics.Ground;

public class GapWalkTests
{
    private static (GapWalk Walk, double? In) Walk(double limit, Func<double, double> gap)
    {
        double[] At(double time) => [double.PositiveInfinity, gap(time)];
        var walk = new GapWalk([0, limit], 1e-8, At);
        return (walk, walk.In(0, At(0), 1, At(1)));
    }

    // A gap that goes in two times: the walk finds the first one, for a depth of 20 nanometres too. Just over the plane, it finds nothing.
    [Theory]
    [InlineData(1e-2)]
    [InlineData(2e-8)]
    [InlineData(-1e-9)]
    public void The_Walk_Finds_The_First_Of_Two_Dips(double depth)
    {
        var (walk, found) = Walk(16 * Math.PI * Math.PI, time => 1 - depth + Math.Cos(4 * Math.PI * time + 0.26 * Math.PI));
        Assert.False(walk.IsOver);
        if (depth < 0)
            Assert.Null(found);
        else
            Assert.Equal(0.185, found!.Value, 0.012);
    }

    // A point that stays 1 nanometre over its plane while its limit is very high needs too many tests. The walk says so.
    [Fact]
    public void The_Walk_Says_When_It_Has_Too_Many_Tests()
    {
        var (walk, found) = Walk(1e6, _ => 1e-9);
        Assert.Equal((null, true), (found, walk.IsOver));
        Assert.False(Walk(1, _ => 1e-9).Walk.IsOver);
    }
}
