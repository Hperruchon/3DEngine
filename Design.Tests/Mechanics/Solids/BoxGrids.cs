using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Solid;

namespace Design.Tests.Mechanics.Solids;

// The case 36: box 1, held under its floor and pushed at the edge of a long side. The tests and eng/long-cases use it.
internal static class BoxGrids
{
    private const double Stiffness = 2060;
    private const double Contraction = 0.35;
    private const double Force = 10;

    private static readonly double[] X = [0, 1.6, 3.2, 43.2, 53.2, 63.2, 103.2, 106.4];
    private static readonly double[] Y = [0, 1.6, 3.2, 63.2, 64.8, 66.4];
    private static readonly double[] Z = [0, 2.4, 20, 32.4, 34.92, 37.32];

    // A cut at each coordinate of the box, of the load and of the point. Between two cuts, equal bricks of this size or less.
    public static Grid Grid(double size)
    {
        double[][] lines = [Cut(X), Cut(Y), Cut(Z)];
        return new(lines[0], lines[1], lines[2], (i, j, k) => IsWall(Middle(lines[0], i), Middle(lines[1], j), Middle(lines[2], k)));

        double[] Cut(double[] places) => [.. places.Zip(places.Skip(1)).SelectMany(pair =>
        {
            var bricks = (int)Math.Ceiling((pair.Second - pair.First) / size - 1e-9);
            return Enumerable.Range(0, bricks).Select(brick => pair.First + (pair.Second - pair.First) * brick / bricks);
        }), places[^1]];
    }

    private static double Middle(double[] lines, int brick) => (lines[brick] + lines[brick + 1]) / 2;

    private static bool IsWall(double x, double y, double z)
        => !(x is > 3.2 and < 103.2 && y is > 3.2 and < 63.2 && z is > 2.4 and < 32.4)
            && !(x > 1.6 && y is > 1.6 and < 64.8 && z is > 32.4 and < 34.92)
            && !(x > 3.2 && y is > 3.2 and < 63.2 && z > 34.92);

    public static SolidQuestion Question(Grid grid)
        => new(grid, Stiffness, Contraction, [new(SupportKind.Fixed, grid.Surface((place, outward) => outward.Z < 0 && place.Z == 0))],
            [new SpreadLoad(grid.Surface((place, outward) => place.Y == 0 && outward.Y < 0 && place.X is > 43.2 and < 63.2 && place.Z > 20), new(0, Force, 0), new(0, 0, 0), new(53.2, 0, 28.66))]);

    public static SolidQuestion[] Three(double size)
    {
        var first = Grid(size);
        return [.. new[] { first, first.Halved(), first.Halved().Halved() }.Select(Question)];
    }

    // The movement along y of the middle of the upper edge of the long side.
    public static double Reading(Grid grid, SolidAnswer answer)
        => answer.MovementsMm[3 * Enumerable.Range(0, grid.NodeCount).First(node => grid.PlaceMm(node) is var place && Math.Abs(place.X - 53.2) < 1e-9 && place.Y == 0 && Math.Abs(place.Z - 37.32) < 1e-9) + 1];

    public static (double Value, double Tolerance) Case(string text, string answer)
    {
        using var file = JsonDocument.Parse(text);
        var its = file.RootElement.GetProperty("answers").EnumerateArray().First(one => one.GetProperty("name").GetString() == answer);
        return ((its.TryGetProperty("atLeast", out var least) ? least : its.GetProperty("value")).GetDouble(), its.TryGetProperty("tolerance", out var tolerance) ? tolerance.GetDouble() : 0);
    }
}
