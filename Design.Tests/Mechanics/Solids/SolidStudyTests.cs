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

    private static Grid Turned() => new([-1.8, 8], [0, 8.4], [0, 4], Shapes.Box(None, Along, Up, 10, 3, 4));

    [Fact]
    public void The_error_of_a_cut_solid_holds_the_next_grid()
    {
        var first = Turned();
        var study = GridStudy.Of([Bar(first), Bar(first.Halved()), Bar(first.Halved().Halved())], 8, out var fault);
        Assert.Null(fault);
        // The finer bricks lie in the plane of the bend. Across it nothing bends.
        var next = Bar(new Grid(BrickPart.Lines(9.8, 8).Select(x => x - 1.8).ToArray(), BrickPart.Lines(8.4, 8), BrickPart.Lines(4, 4), Shapes.Box(None, Along, Up, 10, 3, 4)));
        var (now, after) = (End(study!.Grid, study.Finest), End(next.Grid, next.Answer(8, out _)!));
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

    // The two parts of ADR-0405 in a turn, and the same shapes when they are thick. The calculation asks for the first grid only when it sees no thin place.
    [Theory]
    [InlineData("fin", 0.5, true)]
    [InlineData("neck", 0.1, true)]
    [InlineData("wedge", 2, true)]
    [InlineData("fin", 8, false)]
    [InlineData("neck", 8, false)]
    [InlineData("wedge", 5, false)]
    [InlineData("chamfer", 0.1, false)]
    [InlineData("tube", 16, false)]
    public void A_thin_place_gives_its_reason_and_a_round_or_sharp_shape_does_not(string shape, double size, bool isThin)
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
        var solid = Shapes.Pulled(loops, 10, None, Along, Up);
        SolidFault? fault = null;
        GridStudy? Study() => GridStudy.Of(solid, _ => throw new NotSupportedException(), 20_000_000, 8, out fault);
        if (!isThin)
        {
            Assert.Throws<NotSupportedException>(Study);
            return;
        }
        Assert.Null(Study());
        Assert.Equal(SolidFault.TooThinForTheGrid, fault);
    }

    // With the least memory the box of the grid is too large. With more, a coarse grid already says it, or the three grids are made. The solver does not start.
    [Theory]
    [InlineData(100_000, 0)]
    [InlineData(6_000_000, 1)]
    [InlineData(100_000_000, 2)]
    public void A_calculation_that_needs_too_much_memory_does_not_start(long mostBytes, int grids)
    {
        var asked = 0;
        Assert.Null(GridStudy.Of(Shapes.Box(None, Along, Up, 10, 3, 4), grid => { asked++; return Bar(grid); }, mostBytes, 8, out var fault));
        Assert.Equal((SolidFault.TooLarge, grids), (fault!.Value, asked));
    }

    // A pin of three sides between two blocks. The look for thin places does not see it, as no two of its sides look away from each other. The cut bricks see it.
    [Fact]
    public void A_pin_of_three_sides_between_two_blocks_has_no_number()
    {
        (double U, double V)[] block = [(-4, -4), (4, -4), (4, 4), (-4, 4)], pin = [(0.6, 0), (-0.3, 0.52), (-0.3, -0.52)];
        Vector3D[] Row(double along, (double U, double V)[] corners) => [.. corners.Select(corner => new Vector3D(along, corner.U, corner.V))];
        // The numbers of the corners: 0 to 7 the first block, 8 to 13 the pin, 14 to 21 the second block.
        (int, int, int)[] around = [(5, 6, 8), (6, 9, 8), (6, 7, 9), (7, 4, 9), (4, 10, 9), (4, 5, 10), (5, 8, 10)];
        int Other(int corner) => corner < 8 ? corner + 10 : corner + 3;
        IEnumerable<(int, int, int)> Sides(int first, int count) => Enumerable.Range(0, count).SelectMany(at => (A: first + at, B: first + (at + 1) % count) is var (a, b) ? new[] { (a, b, b + count), (a, b + count, a + count) } : []);
        var solid = new ClosedSolid([.. Row(0, block), .. Row(8, block), .. Row(8, pin), .. Row(10, pin), .. Row(10, block), .. Row(18, block)],
            [(0, 2, 1), (0, 3, 2), (18, 19, 20), (18, 20, 21), .. Sides(0, 4), .. Sides(8, 3), .. Sides(14, 4), .. around, .. around.Select(its => (Other(its.Item1), Other(its.Item3), Other(its.Item2)))]);
        var first = new Grid([0, 4, 8, 10, 14, 18], [-4, 0, 4], [-4, 0, 4], solid);
        Assert.Null(GridStudy.Of([.. new[] { first, first.Halved(), first.Halved().Halved() }.Select(grid => new SolidQuestion(grid, 1000, 0.3, [new(SupportKind.Fixed, grid.Surface((place, outward) => outward.X < -0.99 && place.X < 1))],
            [new SpreadLoad(grid.Surface((place, outward) => outward.X > 0.99 && place.X > 17), new(1, 0, 0), None, None)]))], 8, out var fault));
        Assert.Equal(SolidFault.TooThinForTheGrid, fault);
    }

    private static (double, double)[] Ring(double radius) => [.. Enumerable.Range(0, 16).Select(corner => (radius * Math.Cos(corner * Math.PI / 8), radius * Math.Sin(corner * Math.PI / 8)))];

    // Row S8.9: the caller hears each grid that has an answer. A stop there ends the study with no number, and it does not start the next grid.
    // A bar with no load has its error on the first three grids, so the study stops there.
    [Fact]
    public void A_Study_Tells_Its_Grids_And_Stops()
    {
        using var stop = new CancellationTokenSource();
        var told = new List<int>();
        var bar = Shapes.Box(None, Along, Up, 10, 3, 4);
        SolidQuestion Unloaded(Grid grid) => new(grid, 1000, 0.3, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.Dot(Along) < -0.99))],
            [new SpreadLoad(grid.Surface((_, outward) => outward.Dot(Along) > 0.99), None, None, Along * 10)]);
        Assert.NotNull(GridStudy.Of(bar, Unloaded, GridStudy.MostBytesOnPhone, 1, out _, stop.Token, told.Add));
        Assert.Equal([1, 2, 3], told);
        Assert.Throws<OperationCanceledException>(() => GridStudy.Of(bar, Unloaded, GridStudy.MostBytesOnPhone, 1, out _, stop.Token, grids =>
        {
            told.Add(grids);
            stop.Cancel();
        }));
        Assert.Equal([1, 2, 3, 1], told);
    }
}
