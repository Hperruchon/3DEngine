using Design.Core.Determinism;
using Design.Tests.Mechanics.Ground;

namespace Design.Tests.Mechanics;

// Case MOT-34: the motions of five cases give the same bits on Windows, Linux and macOS (docs/design/sheets/pieces-reliees.md, section 8.2). Each system
// runs this test in the continuous integration, with the same expected numbers. The motions are in the
// probe that the program of the phone runs too.
// One run on the floor does the same (sol-chocs-marche.md, S14); the real phone and the probe wait for S7.17.
public sealed class SameBitsTests
{
    [Theory]
    [InlineData("MOT-06", "138B053A6047B91CB7B615C1FC905A3C")]
    [InlineData("MOT-12", "29DF2C2A405E310B0F12D0558F07F3C3")]
    [InlineData("MOT-19", "344004B6A1F9D4357F54C1B793ED5C12")]
    [InlineData("MOT-21", "67FC55B8932F87D29CE177C7A2F64239")]
    [InlineData("MOT-25", "A227FBA02C3EE8FA9317EA700FE10B03")]
    public void Five_motions_give_the_same_bits_on_each_system(string name, string expected)
    {
        var hash = CrossPlatformProbe.MotionHash(name);
        Assert.True(hash == expected, $"{name}: the numbers changed: {hash}");
    }

    // The walk of the robot for 1 s: two half cycles, 18 motors with orders, 14 points on the floor.
    [Fact]
    public void A_walk_on_the_floor_gives_the_same_bits_on_each_system()
    {
        var numbers = new List<double>();
        new WalkRobot().Go(1, 50, piece =>
        {
            var end = piece.End;
            numbers.Add(end.Time);
            foreach (var group in end.Groups)
            {
                var (at, turn) = group.Base;
                numbers.AddRange([at.X, at.Y, at.Z, turn.W, turn.X, turn.Y, turn.Z, .. group.Values, .. group.Speeds]);
            }
            foreach (var contact in end.Contacts)
                numbers.AddRange([contact.Force.X, contact.Force.Y, contact.Force.Z, contact.Place.X, contact.Place.Y, contact.Place.Z]);
            numbers.AddRange(end.Efforts);
            return true;
        });
        var hash = CrossPlatformProbe.HashOf(numbers);
        Assert.True(hash == "78B1B79FE3F3D235E4B21F8AE4A4FB63", $"the numbers changed: {hash}");
    }
}
