using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Solid;
using Design.Tests.Governance;
using Design.Tests.Mechanics.Solids;

namespace Design.Tests.Mechanics;

// Our strength of a solid part against the numbers of CalculiX (row S8.13, docs/design/sheets/faits-a-confirmer.md, section 1.5). The program eng/calculix-judge wrote
// them on the PC, with two elements on three grids, and CalculiX does not run here. A difference asks a question; it never changes our answer.
public sealed class OutsideSolidTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private static readonly JsonElement[] Judge = [.. JsonDocument.Parse(RepositoryFiles.Read("eng", "judges", "cases", "solid", "results.json")).RootElement.GetProperty("results").EnumerateArray()];

    public static TheoryData<int> Cases => [.. Enumerable.Range(0, Judge.Length).Where(at => !IsOurs(Judge[at]))];

    public static TheoryData<string> Parts => [.. Judge.Where(IsOurs).Select(Name)];

    private static bool IsOurs(JsonElement one) => one.GetProperty("answer").GetString() == "highest stress";

    private static string Name(JsonElement one) => one.GetProperty("case").GetString()!;

    private static double[] Numbers(JsonElement one, string name) => [.. one.GetProperty(name).EnumerateArray().Select(number => number.GetDouble())];

    // The two elements on the finest grid. Their doubt is the last step of each one, and what is between the two.
    private static (double[] Finest, double Doubt) Read(JsonElement one)
    {
        var (reduced, full) = (Numbers(one, "reduced"), Numbers(one, "full"));
        return ([reduced[2], full[2]], new[] { reduced[2] - reduced[1], full[2] - full[1], reduced[2] - full[2] }.Max(Math.Abs));
    }

    // Our code and our laws hold these answers in their own tests, so the judge must hold them too. A law stays above the judge.
    [Theory]
    [MemberData(nameof(Cases))]
    public void The_outside_judge_holds_the_answers_of_the_cases(int at)
    {
        var (name, answer, (finest, doubt)) = (Name(Judge[at]), Judge[at].GetProperty("answer").GetString()!, Read(Judge[at]));
        output.WriteLine($"{name}, {answer}: {string.Join(" and ", finest)}, doubt {doubt:G2}");
        if (name == "STR-20")
        {
            Assert.All(finest, number => Assert.InRange(number + doubt, 0, Expected("STR-20.json").GetProperty("value").GetDouble()));
            return;
        }
        var expected = Expected(name.StartsWith("SOL", StringComparison.Ordinal) ? $"Solid/{name}.json" : $"{name}.json");
        var (value, tolerance) = (expected.GetProperty("value").GetDouble(), Math.Max(expected.GetProperty("tolerance").GetDouble(), name == "STR-17" ? 0.01 * expected.GetProperty("value").GetDouble() : 0));
        Assert.True(doubt <= tolerance, $"the judge is not sure: {doubt}");
        Assert.All(finest, number => Assert.Equal(value, number, tolerance));

        JsonElement Expected(string file) => JsonDocument.Parse(RepositoryFiles.Read(["Design.Tests", "Mechanics", "Cases", .. file.Split('/')])).RootElement
            .GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == answer);
    }

    // The highest stress of a part that is free and has a push in balance on its ends. The grooves are smaller than a brick, so no grid of ours sees them: the error must hold what CalculiX sees.
    [Theory]
    [MemberData(nameof(Parts))]
    public void The_highest_stress_of_a_part_holds_the_one_of_the_outside_judge(string name)
    {
        var one = Judge.Single(item => Name(item) == name);
        var size = Numbers(one, "size");
        var isCorner = one.TryGetProperty("radius", out var radius);
        (double, double)[] loop;
        double[][] lines;
        if (isCorner)
        {
            var (length, arm, round) = (size[0], size[1], radius.GetDouble());
            loop = [(0, 0), (length, 0), (length, arm), .. Enumerable.Range(0, 13).Select(at => at * Math.PI / 24).Select(turn => (arm + round - round * Math.Sin(turn), arm + round - round * Math.Cos(turn))), (arm, length), (0, length)];
            // The push turns its side at 50 mm, so a brick ends there.
            lines = [[0, 50, length], [0, 50, length], [0, size[2]]];
        }
        else
        {
            var groove = one.GetProperty("groove").EnumerateArray().Select(point => (Away: point[0].GetDouble(), Deep: point[1].GetDouble())).ToArray();
            loop = [(0, 0), (size[0], 0), (size[0], size[1]), .. groove.Reverse().Select(point => (size[0] / 2 + point.Away, size[1] - point.Deep)), .. groove.Skip(1).Select(point => (size[0] / 2 - point.Away, size[1] - point.Deep)), (0, size[1])];
            lines = [[0, size[0] / 3, 2 * size[0] / 3, size[0]], [0, size[1]], [0, size[2]]];
        }
        var part = Shapes.Pulled([loop], size[2], new(0, 0, 0), new(1, 0, 0), new(0, 1, 0));
        Grid[] grids = [new(lines[0], lines[1], lines[2], part), null!, null!];
        (grids[1], grids[2]) = (grids[0].Halved(), grids[0].Halved().Halved());

        var study = GridStudy.Of([.. grids.Select(grid => new SolidQuestion(grid, 2000, 0.3, [], [Push(grid)]) { Free = new(1.24e-6, default) })], 8, out var fault);
        Assert.Null(fault);
        var highest = study!.Stress.HighestOfPart();
        var (finest, doubt) = Read(one);
        output.WriteLine($"{name}: {string.Join(" and ", finest)}, doubt {doubt:G2}; ours {highest.Highest?.SizeMPa} up to {highest.Highest?.AtMostMPa}, not known {string.Join(" ", highest.NotKnown.Select(item => item.Why))}");
        Assert.True(doubt <= 0.03 * finest[0], $"the judge is not sure: {doubt}");
        // A number that is too small must say that it is not accurate.
        Assert.True(finest.Max() <= highest.Highest!.Value.AtMostMPa || highest.NotKnown.Any(item => item.Why == SolidFault.StressNotAccurate));

        PressureLoad Push(Grid grid)
        {
            var ends = grid.Surface((place, outward) => Math.Abs(outward.X) > 0.99 && (place.X < 1e-9 || place.X > size[0] - 1e-9)).ToList();
            return new(ends, [.. ends.Select(end => -Pull(end.PlaceMm))]);
        }

        double Pull(Vector3D place) => isCorner ? place.X > 1 ? 1 : 0.5 - 0.025 * (place.Y - 30)
            : 10 + one.GetProperty("bend").GetDouble() * ((2 * place.Y / size[1] - 1) * (2 * place.Y / size[1] - 1) - 1.0 / 3);
    }
}
