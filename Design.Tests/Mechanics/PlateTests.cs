using System.Text.Json;
using Design.Mechanics.Bars;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Mechanics;

// The laws of a thin zone against the cases STR-21 and STR-22, which another agent wrote before the code (row S1.0), and against a plate of small
// squares, which uses no series.
public class PlateTests
{
    private static LowHigh Of(double number) => LowHigh.Exact(number);

    private static double Column(double ends) => Plate.BucklingForce(Of(120), Of(10), Of(4), Of(2060), ends, Of(0.01)).Value!.Value;

    private static double Ratio(bool spread) => Supported(spread, false) / Supported(spread, true);

    private static double Supported(bool spread, bool held) => Plate.SupportedBend(Of(1), Of(1), Of(1), Of(1), spread, held).Value!.Value;

    [Theory]
    [InlineData("STR-21")]
    [InlineData("STR-22")]
    public void Each_Answer_Of_The_Case_Holds_And_Each_Planted_Error_Fails(string name)
    {
        var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", name + ".json")).RootElement;
        var answers = file.GetProperty("answers").EnumerateArray().ToDictionary(answer => answer.GetProperty("name").GetString()!);
        var results = name == "STR-21"
            ? new Dictionary<string, double>
            {
                ["square: a"] = Plate.RestingFactor(1).Value!.Value,
                ["2 to 1: a"] = Plate.RestingFactor(2).Value!.Value,
                ["104.8 x 62.87: a"] = Plate.RestingFactor(104.8 / 62.87).Value!.Value,
                ["bar, spread load: resting / held at both ends"] = Ratio(true),
                ["bar, load in the middle: resting / held at both ends"] = Ratio(false),
            }
            : new() { ["hinged at both ends"] = Column(1), ["held and free"] = Column(0.25) };
        Assert.Equal(answers.Keys.Order(), results.Keys.Order());
        bool Passes(string answer, double number) => Math.Abs(number - answers[answer].GetProperty("value").GetDouble()) <= answers[answer].GetProperty("tolerance").GetDouble();
        Assert.All(results, result => Assert.True(Passes(result.Key, result.Value), $"{result.Key}: {result.Value}"));
        Assert.All(file.GetProperty("plantedErrors").EnumerateArray(), planted => Assert.False(Passes(planted.GetProperty("name").GetString()!, planted.GetProperty("value").GetDouble())));
    }

    // The bend at the middle of the free edge of a held plate, for a load over 1/10 of that edge, against the bend of a bar as wide as the plate. The series
    // of a plate with the span 200 gives these ratios. The law is a safe side, so it can give more, but not much more.
    [Theory]
    [InlineData(40, 1.09)]
    [InlineData(80, 1.35)]
    [InlineData(200, 2.7)]
    [InlineData(450, 6.0)]
    public void A_Wide_Holder_Bends_More_Than_A_Bar_Of_Its_Width(double width, double ratio)
    {
        var (span, height) = (200.0, 4.0);
        var bend = Plate.HolderBend(Of(2), Of(span), Of(width), Of(height), Of(2060), Of(0.4)).High!.Value;
        var bar = Math.Pow(span, 3) / (48 * 2060 * width * Math.Pow(height, 3) / 12);
        Assert.InRange(bend / bar, ratio, 2.3 * ratio);
    }

    // The factor a of a plate b = 1 by ratio, from n by n small rectangles: each one carries its load with the differences of its twelve neighbours. A held edge
    // has the same bend on its two sides, and a resting edge the opposite one.
    private static double Factor(double ratio, bool held, int n)
    {
        var (size, band) = ((n - 1) * (n - 1), 2 * (n - 1));
        var matrix = new double[size, (2 * band) + 1];
        var load = Enumerable.Repeat(1.0, size).ToArray();
        var (dx, dy) = (Math.Pow(n / ratio, 2), Math.Pow(n, 2));
        double[] fourth = [1, -4, 6, -4, 1], second = [0, 1, -2, 1, 0];
        for (var i = 1; i < n; i++)
            for (var j = 1; j < n; j++)
                for (var a = -2; a <= 2; a++)
                    for (var b = -2; b <= 2; b++)
                    {
                        var part = (b == 0 ? fourth[a + 2] * dx * dx : 0) + (a == 0 ? fourth[b + 2] * dy * dy : 0) + (2 * second[a + 2] * second[b + 2] * dx * dy);
                        var (x, y) = (i + a, j + b);
                        if (x is < 0 || y is < 0 || x > n || y > n)
                            part = held ? part : -part;
                        (x, y) = (x < 0 ? -x : x > n ? (2 * n) - x : x, y < 0 ? -y : y > n ? (2 * n) - y : y);
                        if (part == 0 || x == 0 || y == 0 || x == n || y == n)
                            continue;
                        var (row, column) = (((i - 1) * (n - 1)) + j - 1, ((x - 1) * (n - 1)) + y - 1);
                        matrix[row, column - row + band] += part;
                    }
        for (var k = 0; k < size; k++)
            for (var row = k + 1; row <= Math.Min(size - 1, k + band); row++)
            {
                var times = matrix[row, k - row + band] / matrix[k, band];
                if (times == 0)
                    continue;
                for (var column = k; column <= Math.Min(size - 1, k + band); column++)
                    matrix[row, column - row + band] -= times * matrix[k, column - k + band];
                load[row] -= times * load[k];
            }
        for (var k = size - 1; k >= 0; k--)
        {
            for (var column = k + 1; column <= Math.Min(size - 1, k + band); column++)
                load[k] -= matrix[k, column - k + band] * load[column];
            load[k] /= matrix[k, band];
        }
        return load[size / 2];
    }

    // The error goes down with the square of the size of the rectangles, so two grids give a better answer.
    private static double Factor(double ratio, bool held) => ((4 * Factor(ratio, held, 24)) - Factor(ratio, held, 12)) / 3;

    [Theory]
    [InlineData(1)]
    [InlineData(1.3)]
    [InlineData(1.66693)]
    [InlineData(2.2)]
    [InlineData(4)]
    public void A_Plate_Of_Small_Rectangles_Gives_The_Series_And_Lies_In_The_Bend_Of_A_Panel(double ratio)
    {
        var (resting, held) = (Factor(ratio, false), Factor(ratio, true));
        Assert.InRange(Plate.RestingFactor(ratio).Value!.Value / resting, 1 - 5e-4, 1 + 5e-4);

        // 100 thicknesses, so the shear is small. 12 (1 - 0.3^2) q b^4 / (E h^3).
        var bend = Plate.PanelBend(Of(ratio / 2), Of(100 * ratio), Of(100), Of(1), Of(2000), Of(0.3), Of(0));
        var each = 5e-5 * 1e8 * 12 * 0.91 / 2000;
        Assert.True(bend.Low <= held * each * 1.0001 && bend.High >= resting * each * 0.9999, $"{bend.Low} {held * each} {resting * each} {bend.High}");
        Assert.True(bend.High < resting * each * 1.005 && bend.Low > resting * each / 5.2);
    }

    // The planted case of the endless plate: 5/384 for a resting one and 1/384 for a held one.
    [Fact]
    public void A_Very_Long_Plate_Is_A_Strip_Over_Its_Short_Side()
        => Assert.All(new[] { 10, 50, 1e6 }, ratio => Assert.InRange(Plate.RestingFactor(ratio).High!.Value, 5 / 384.0, 5 / 384.0 * 1.0003));

    // The second way for a bridge with a soft link: a bar with one held end, and random springs at its other end that also turn it and twist it. In parts of
    // F L^3 / (E I), with the place, the turn and the twist of the end. A wide arm can move more than a free one, because its link can twist it.
    [Theory]
    [InlineData(0.2)]
    [InlineData(1)]
    [InlineData(2.5)]
    public void No_Soft_Link_Bends_A_Bridge_More_Than_Its_High_Side(double wide)
    {
        var random = new Random(820);
        double[][] gives = [[1 / 3.0, 0.5, 0], [0.5, 1, 0], [0, 0, 0.65]];
        double[] free = [1 / 8.0, 1 / 6.0, 0];
        var high = Plate.BridgeBend(Of(0.01), Of(60), Of(60 * wide), Of(2), Of(2000), Of(0.3), Of(0), Of(0)).High!.Value * 2000 * (60 * wide * 8 / 12) / (0.01 * 60 * 60 * 60);
        var worst = 0.0;
        for (var trial = 0; trial < 30_000; trial++)
        {
            var springs = new double[3][];
            for (var i = 0; i < 3; i++)
                springs[i] = new double[3];
            for (var count = random.Next(4); count > 0; count--)
            {
                double[] way = [random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5];
                var stiff = Math.Pow(10, (random.NextDouble() * 8) - 2);
                for (var i = 0; i < 3; i++)
                    for (var j = 0; j < 3; j++)
                        springs[i][j] += stiff * way[i] * way[j];
            }
            // (1 + gives * springs) * end = free
            var sum = Enumerable.Range(0, 3).Select(i => Enumerable.Range(0, 3).Select(j => (i == j ? 1 : 0) + Enumerable.Range(0, 3).Sum(k => gives[i][k] * springs[k][j])).ToArray()).ToArray();
            var whole = Determinant(sum);
            var end = Enumerable.Range(0, 3).Select(c => Determinant([.. sum.Select((row, i) => row.Select((x, j) => j == c ? free[i] : x).ToArray())]) / whole).ToArray();
            var push = Enumerable.Range(0, 3).Select(i => -Enumerable.Range(0, 3).Sum(j => springs[i][j] * end[j])).ToArray();
            for (var x = 0.1; x < 1.01; x += 0.1)
                worst = Math.Max(worst, Math.Abs((((6 * x * x) - (4 * x * x * x) + (x * x * x * x)) / 24) + (push[0] * ((x * x / 2) - (x * x * x / 6))) + (push[1] * x * x / 2))
                    + Math.Abs(push[2] * 0.65 * x * wide / 2));
        }
        Assert.InRange(worst, 0.126, high);
    }

    private static double Determinant(double[][] a) => (a[0][0] * ((a[1][1] * a[2][2]) - (a[1][2] * a[2][1]))) - (a[0][1] * ((a[1][0] * a[2][2]) - (a[1][2] * a[2][0])))
        + (a[0][2] * ((a[1][0] * a[2][1]) - (a[1][1] * a[2][0])));

    [Fact]
    public void Outside_Its_Range_No_Law_Gives_A_Number()
    {
        static LowHigh Panel(double force = 1, double side = 60, double contraction = 0.3, double holder = 0) => Plate.PanelBend(Of(force), Of(100), Of(side), Of(2), Of(2000), Of(contraction), Of(holder));
        static LowHigh Bridge(double force = 0.5, double length = 60, double holder = 0, double twist = 0) => Plate.BridgeBend(Of(force), Of(length), Of(20), Of(2), Of(2000), Of(0.3), Of(holder), Of(twist));
        static LowHigh Press(double length = 120, double limit = 0.01, ValueState state = ValueState.Published) => Plate.BucklingForce(Of(length), Of(10), Of(4), Of(2060), 1, new(limit, null, null, state));
        static bool Known(LowHigh number) => (number.Low ?? number.Value ?? number.High) is not null;

        Assert.True(Known(Panel()) && Known(Bridge()) && Known(Press()));
        // Thicker than 1/10 of the short side, or 1/5 of the length of a bridge.
        Assert.False(Known(Panel(side: 19.9)) || Known(Bridge(length: 9.9)));
        // More than half of the thickness, by the force or by the holders.
        Assert.False(Known(Panel(force: 1000)) || Known(Bridge(force: 1000)) || Known(Panel(holder: 1)) || Known(Bridge(holder: 1)) || Known(Bridge(twist: 0.001)));
        Assert.False(Known(Panel(contraction: 0.6)) || Known(Plate.PanelBend(Of(1), Of(100), Of(60), Of(2), new(null, 2000, null, ValueState.Published), Of(0.3), Of(0))));
        // The shortening at the force is pi^2 h^2 / (12 L^2): 0.0091 at 38 long. Above the limit the material gives way first.
        Assert.True(Known(Press(38)));
        Assert.False(Known(Press(36)) || Known(Press(limit: 0.0009)) || Known(Press(state: ValueState.Unconfirmed)));
        // The width and the thickness can change places: a bar goes out in its thin direction.
        Assert.Equal(Press().Value, Plate.BucklingForce(Of(120), Of(4), Of(10), Of(2060), 1, Of(0.01)).Value);
    }
}
