using Design.Mechanics;
using Design.Mechanics.Solid;

namespace Design.Tests.Mechanics.Solids;

// The error of a cut solid, and the grids that the calculation chooses (row S8.5, ADR-0406). The case SOL-29 is in eng/long-cases.
public sealed class SolidStudyTests
{
    private static readonly Vector3D None = new(0, 0, 0);
    private static readonly Vector3D Along = new(0.8, 0.6, 0);
    private static readonly Vector3D Up = new(-0.6, 0.8, 0);

    // A turned bar of 10 x 3 x 4 mm that is held at one end. held: the part of its depth.
    private static SolidQuestion Bar(Grid grid, double held = 4) => new(grid, 1000, 0.3,
        [new(SupportKind.Fixed, grid.Surface((place, outward) => outward.Dot(Along) < -0.99 && place.Z < held))], [new SpreadLoad(grid.Surface((_, outward) => outward.Dot(Along) > 0.99), Up, None, Along * 10)]);

    private static Grid Turned() => new([-1.8, 3.1, 8], [0, 8.4], [0, 4], Shapes.Box(None, Along, Up, 10, 3, 4));

    [Fact]
    public void The_error_of_a_cut_solid_holds_the_next_grid()
    {
        var first = Turned();
        var study = GridStudy.Of([Bar(first), Bar(first.Halved()), Bar(first.Halved().Halved())], 8, out var fault);
        Assert.Null(fault);
        var next = Bar(study!.Grid.Halved());
        var (now, after) = (End(study.Grid, study.Finest), End(next.Grid, next.Answer(8, out _)!));
        Assert.InRange((after - now).Length(), 1e-4 * now.Length(), study.ErrorMm);
        Assert.InRange(study.ErrorMm, 0, 0.25 * now.Length());
    }

    // The mean movement of the end that is pushed.
    private static Vector3D End(Grid grid, SolidAnswer answer)
        => grid.Surface((_, outward) => outward.Dot(Along) > 0.99).Aggregate(None, (sum, point) => sum + CutBricksTests.MovementAt(grid, answer.MovementsMm, point) * (point.AreaMm2 / 12));

    // The place ends inside a face and on no line of the first grid, so each grid holds another place.
    [Fact]
    public void A_support_that_ends_between_two_lines_of_a_cut_solid_has_no_error()
    {
        var first = Turned();
        Assert.Null(GridStudy.Of([Bar(first, 2.7), Bar(first.Halved(), 2.7), Bar(first.Halved().Halved(), 2.7)], 8, out var fault));
        Assert.Equal(SolidFault.GridsDoNotMatch, fault);
    }

    // The two parts of ADR-0405 in a turn, and the same shapes when they are thick. The memory permits no answer: only the reason tells if the calculation saw a thin place.
    [Theory]
    [InlineData("fin", 0.5, SolidFault.TooThinForTheGrid)]
    [InlineData("neck", 0.1, SolidFault.TooThinForTheGrid)]
    [InlineData("wedge", 2, SolidFault.TooThinForTheGrid)]
    [InlineData("fin", 8, SolidFault.TooLarge)]
    [InlineData("neck", 8, SolidFault.TooLarge)]
    [InlineData("wedge", 5, SolidFault.TooLarge)]
    [InlineData("chamfer", 0.1, SolidFault.TooLarge)]
    [InlineData("tube", 16, SolidFault.TooLarge)]
    public void A_thin_place_gives_its_reason_and_a_round_or_sharp_shape_does_not(string shape, double size, SolidFault expected)
    {
        var half = size / 2;
        (double, double)[][] loops = shape switch
        {
            "fin" => [[(0, 0), (20, 0), (20, 10 - half), (25, 10 - half), (25, 10 + half), (20, 10 + half), (20, 20), (0, 20)]],
            "neck" => [[(0, 0), (20, 0), (20, 5 - half), (21, 5 - half), (21, 0), (40, 0), (40, 10), (21, 10), (21, 5 + half), (20, 5 + half), (20, 10), (0, 10)]],
            // The sharp end of the thick one has 18 degrees.
            "wedge" => [[(0, 0), (15, 0), (0, size)]],
            "chamfer" => [[(0, 0), (20 - size, 0), (20, size), (20, 10), (0, 10)]],
            _ => [Ring(10), [.. Ring(6).Reverse()]],
        };
        Assert.Null(GridStudy.Of(Shapes.Pulled(loops, 10, None, Along, Up), grid => Bar(grid), 20_000_000, 8, out var fault));
        Assert.Equal(expected, fault);
    }

    private static (double, double)[] Ring(double radius) => [.. Enumerable.Range(0, 16).Select(corner => (radius * Math.Cos(corner * Math.PI / 8), radius * Math.Sin(corner * Math.PI / 8)))];
}
