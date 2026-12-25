using System.Security.Cryptography;
using Design.Values;

namespace Design.Tests.Values;

// Our own sine and cosine (docs/design/sheets/pieces-reliees.md, section 3.3). The functions of the system are the judge here, in the test only.
public class SineCosineTests
{
    private const double Largest = ((1 << 20) - 1) * (Math.PI / 2);

    // Angles of each size, each quarter turn and the doubles around it, and the places where the count of quarter turns changes.
    private static IEnumerable<double> Angles()
    {
        var random = new Random(13);
        for (var i = 0; i < 30_000; i++)
        {
            yield return (random.NextDouble() - 0.5) * 40;
            yield return (random.NextDouble() - 0.5) * 2 * Largest;
        }
        for (var i = -40; i <= 40; i++)
        {
            var angle = i * Math.PI / 4;
            yield return angle;
            yield return Math.BitIncrement(angle);
            yield return Math.BitDecrement(angle);
        }
        yield return Largest;
        yield return -Largest;
        yield return double.Epsilon;
    }

    // The row asks for 1e-12. The limit here is 1e-15, so a wrong term of a series fails.
    [Fact]
    public void Each_Angle_Has_Its_Sine_And_Its_Cosine()
    {
        foreach (var angle in Angles())
        {
            var (sine, cosine) = SineCosine.Of(angle);
            Assert.True(Math.Abs(sine - Math.Sin(angle)) < 1e-15 && Math.Abs(cosine - Math.Cos(angle)) < 1e-15, $"{angle:R}: {sine:R}, {cosine:R}");
        }
        Assert.Equal(Math.PI / 180, SineCosine.Degree);
        Assert.Equal((0, 1), SineCosine.Of(0));
    }

    [Theory]
    [InlineData((1 << 20) * (Math.PI / 2))]
    [InlineData((1 << 20) * (Math.PI / -2))]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void An_Angle_That_Is_Too_Large_Is_Refused(double angle) => Assert.Throws<ArgumentOutOfRangeException>(() => SineCosine.Of(angle));

    // The same bits on each system: the pipeline runs this test on three of them, and its macOS is arm64 (ADR-0801 item 1).
    [Fact]
    public void The_Results_Have_The_Same_Bits_On_Each_System()
    {
        var bits = Enumerable.Range(-2000, 4001).Select(i => SineCosine.Of(i * 0.37)).Concat(Enumerable.Range(1, 1000).Select(i => SineCosine.Of(i * 1647.0)))
            .SelectMany(result => new[] { result.Sine, result.Cosine }).SelectMany(BitConverter.GetBytes).ToArray();
        var hash = Convert.ToHexString(SHA256.HashData(bits));
        Assert.True(hash == "D1B7759AD522017456F497289EA68F751EBA6D5CEEAAEC1DFC31BC69C53B199B", $"The results changed: {hash}");
    }
}
