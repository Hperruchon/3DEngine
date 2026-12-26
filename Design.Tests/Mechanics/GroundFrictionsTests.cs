using Design.Core.Mechanics;

namespace Design.Tests.Mechanics;

// Row S7.22. A box on a slope is the hand value: with the tangent 0.3 it slips by 12 mm * (0.3 - friction), and it stands with a higher friction.
public class GroundFrictionsTests
{
    private const double Unknown = -1;

    [Theory]
    [InlineData("still", 0, 1, 1.0, 0.0, 1)]
    [InlineData("slope", 0, 1, 1.2, 0.2, 19)]
    [InlineData("slope", 0.14, 0.23, 5.0, 0.14, 13)]
    [InlineData("slope", 0, 0.1, 1.2, Unknown, 13)]
    [InlineData("slope", 0, 0.1, Unknown, 0.0, 13)]
    // The highest friction is the worst one, so no friction is enough.
    [InlineData("trips", 0, 1, 5.0, Unknown, 19)]
    // The runs from 0.4 to 0.6 fall: a lower friction that holds is not enough.
    [InlineData("hole", 0, 1, 5.0, 0.6, 19)]
    public void The_Need_Is_The_Lowest_Friction_From_Which_Each_Higher_One_Holds(string motion, double low, double high, double gap, double need, int runs)
    {
        var all = GroundFrictions.Of(low, high, gap == Unknown ? null : gap, friction => new(friction, motion switch
        {
            "still" => 0,
            "slope" => Math.Max(0, 12 * (0.3 - friction)),
            "trips" => friction > 0.9 ? null : 1,
            _ => friction is > 0.4 and < 0.6 ? null : 1,
        }, motion == "still", []), 2);
        Assert.Equal(runs, all.Runs.Count);
        Assert.Equal(all.Runs.Select(run => run.Friction).Order(), all.Runs.Select(run => run.Friction));
        Assert.Equal(need == Unknown, all.Need is null);
        if (need != Unknown)
            Assert.InRange(all.Need!.Value, need - 1e-9, need + 1.0 / 12 / 64 + 1e-9);
        Assert.Equal(need == low, all.IsEach);
    }
}
