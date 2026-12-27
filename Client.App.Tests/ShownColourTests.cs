using System.Globalization;
using Client.App.Look;

namespace Client.App.Tests;

// Case COL-6 (row B18.2, TASK-1735): the shown colour is not near a sign.
public sealed class ShownColourTests
{
    [Theory]
    [InlineData("ffa040", "dd800e", 10)]
    [InlineData("ff8d84", "d96b63", 11)]
    [InlineData("7fe3a1", "5ec282", 10)]
    [InlineData("30eaff", "00c6da", 11)]
    [InlineData("00f8b0", "00c985", 14)]
    [InlineData("ff0000", "ff0000", 0)]
    [InlineData("4f7fe8", "4f7fe8", 0)]
    [InlineData("f0d53c", "f0d53c", 0)]
    [InlineData("5f6f3a", "5f6f3a", 0)]
    [InlineData("f0a8d0", "f0a8d0", 0)]
    [InlineData("eceff2", "eceff2", 0)]
    [InlineData("b98a5e", "b98a5e", 0)]
    [InlineData("c65a9e", "c65a9e", 0)]
    public void A_Colour_Near_A_Sign_Draws_Darker(string chosen, string shown, int steps)
        => Assert.Equal((Number(shown), steps), ShownColour.Of(Number(chosen)));

    [Fact]
    public void Each_Colour_Of_The_Grid_Ends_Far_From_The_Signs()
    {
        var results = Enumerable.Range(0, 52 * 52 * 52).AsParallel()
            .Select(i => ShownColour.Of(((i / 2704 * 5) << 16) | ((i / 52 % 52 * 5) << 8) | (i % 52 * 5)))
            .Select(result => (Distance: ShownColour.Distance(result.Colour), result.Steps)).ToList();

        Assert.True(results.Min(result => result.Distance) >= ShownColour.Smallest);
        Assert.Equal(20, results.Max(result => result.Steps));
    }

    private static int Number(string colour) => int.Parse(colour, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
}
