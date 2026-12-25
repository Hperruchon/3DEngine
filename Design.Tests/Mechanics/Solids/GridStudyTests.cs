using Design.Mechanics;
using Design.Mechanics.Solid;

namespace Design.Tests.Mechanics.Solids;

// Three grids of one part and the error of their finest movement (row S8.3, case SOL-36, ADR-0404). eng/long-cases runs the grids of box 1 that take more than one second.
public sealed class GridStudyTests
{
    private static readonly Vector3D None = new(0, 0, 0);

    private static readonly Vector3D[] Pull = [new(0, 0, -7), new(-60, 0, 0)];

    private static double Reading(Grid grid) => BoxGrids.Reading(grid, Answered(BoxGrids.Question(grid)));

    private static SolidAnswer Answered(SolidQuestion question)
    {
        var answer = question.Answer(8, out var fault);
        Assert.Null(fault);
        return answer!;
    }

    private static SolidFault? FaultOf(params SolidQuestion[] questions)
    {
        var study = GridStudy.Of(questions, 8, out var fault);
        Assert.Equal(study is null, fault is not null);
        return fault;
    }

    private static SolidQuestion[] Three(Grid first, Func<Grid, SolidQuestion> question) => [question(first), question(first.Halved()), question(first.Halved().Halved())];

    private static Grid Bar(int bricks, double thickness = 5) => new(BrickPart.Lines(40, bricks), [0, 5], [0, thickness]);

    // A bar with one held end. The load is on the other end.
    private static SolidQuestion Pushed(Grid grid, Vector3D force, double contraction = 0.3, double held = 0, SupportKind kind = SupportKind.Fixed)
        => new(grid, 2000, contraction, [new(kind, grid.Surface((place, outward) => outward.X < 0 && place.X == 0 && place.Z >= held))],
            [new SpreadLoad(grid.Surface((_, outward) => outward.X > 0), force, None, new(40, 2.5, 2.5))]);

    [Fact]
    public void The_first_grid_of_the_box_moves_as_the_case_says()
        => HeldSolidTests.Holds("SOL-36", "movement, first grid of the error bar", Reading(BoxGrids.Grid(40)));

    [Fact]
    public void The_grid_10_of_the_box_moves_as_the_case_says()
        => HeldSolidTests.Holds("SOL-36", "movement, grid 10", Reading(BoxGrids.Grid(10)));

    // Each number is calculated by hand: 1.25 / 0.4142 = 3.01787 times the last step, on a part that moves 100 mm at most.
    [Theory]
    [InlineData(2, 1, 100, 102, 103, 3.01787)]          // Both ratios are 2: the last step decides.
    [InlineData(2, 1, 100, 101.5, 102.5, 4.02382)]      // The work has the ratio 1.5: 2 / 1.5.
    [InlineData(3, 1, 100, 104, 106, 5.69409)]          // The last step of the work, 2 / 106, is larger than the step of the part.
    [InlineData(1.5, 1, 100, 102, 103, 3.01787)]
    [InlineData(22, 11, 100, 102, 103, 33.19652)]       // Just below one third of the movement.
    [InlineData(23, 11.5, 100, 102, 103, null)]         // Above one third.
    [InlineData(1.4, 1, 100, 102, 103, null)]           // The steps shrink too slowly.
    [InlineData(17, 1, 100, 102, 103, null)]            // They shrink too fast: an accident.
    [InlineData(1, 2, 100, 102, 103, null)]             // They grow.
    [InlineData(2, 1, 100, 101.4, 102.4, null)]         // The same four for the work, that can also turn back.
    [InlineData(2, 1, 100, 101.7, 101.8, null)]
    [InlineData(2, 1, 100, 101, 103, null)]
    [InlineData(2, 1, 100, 102, 101, null)]
    [InlineData(double.NaN, 1, 100, 102, 103, null)]
    [InlineData(2, 1, 100, 102, double.NaN, null)]
    public void The_error_of_the_steps_is_the_hand_calculation(double firstStep, double lastStep, double work1, double work2, double work3, double? expected)
    {
        var error = GridStudy.ErrorOf(100, firstStep, lastStep, [work1, work2, work3]);
        Assert.Equal(expected is null, error is null);
        if (expected is not null)
            Assert.Equal(expected.Value, error!.Value, 4);
    }

    // The judge of the error is a fourth grid, that the study does not see: 8 bricks in each direction. It takes more than one second, so its movement of
    // the middle of the free end is a number here. The solver of the same code gave it (TASK-0816).
    [Theory]
    [InlineData(0, 2, -1.42784578)]
    [InlineData(1, 0, -0.0477279304)]
    public void The_error_holds_the_movement_of_a_finer_grid(int load, int direction, double finer)
    {
        var questions = Three(Bar(1), grid => Pushed(grid, Pull[load]));
        var study = GridStudy.Of(questions, 8, out var fault);
        Assert.Null(fault);
        var step = Math.Abs(finer - MiddleOfTheEnd(questions[2].Grid, study!.Finest, direction));
        Assert.InRange(study.ErrorMm, 2 * step, 0.2 * Math.Abs(finer));
    }

    private static double MiddleOfTheEnd(Grid grid, SolidAnswer answer, int direction)
        => answer.MovementsMm[3 * grid.Node(grid.Nodes(0) - 1, grid.Nodes(1) / 2, grid.Nodes(2) / 2) + direction];

    // A pull with no side contraction is the same line on each grid: only the bed of the support changes, and it halves. The movement of the bar with
    // a stiff support is force x length / (E x area).
    [Fact]
    public void A_bar_that_is_pulled_has_a_very_small_error_that_holds_its_exact_movement()
    {
        var questions = Three(Bar(2), grid => Pushed(grid, new(100, 0, 0), 0));
        var study = GridStudy.Of(questions, 8, out var fault);
        Assert.Null(fault);
        const double Exact = 100.0 * 40 / (2000 * 25);
        var end = study!.Finest.MovementsMm[3 * (questions[2].Grid.Nodes(0) - 1)];
        Assert.InRange(Math.Abs(end - Exact), 0, study.ErrorMm);
        Assert.InRange(study.ErrorMm, 0, 1e-3 * Exact);
    }

    [Fact]
    public void A_part_with_no_load_does_not_move_and_has_no_error()
    {
        var study = GridStudy.Of(Three(Bar(2), grid => Pushed(grid, None)), 8, out var fault);
        Assert.Null(fault);
        Assert.Equal(0, study!.ErrorMm);
    }

    [Fact]
    public void Grids_that_are_not_one_part_cut_in_two_are_refused()
    {
        var questions = Three(Bar(2), grid => Pushed(grid, Pull[0]));
        var (first, second, third) = (questions[0], questions[1], questions[2]);

        // The same grid again, a grid that skips one, and the coarsest one last.
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, second, second));
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, third, second));
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(third, second, first));

        // One brick along y that is not cut, and a brick that is missing.
        Grid thin = new(BrickPart.Lines(40, 4), [0, 5], [0, 2.5, 5]);
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, Pushed(thin, Pull[0]), third));
        Grid notched = new(BrickPart.Lines(40, 4), [0, 2.5, 5], [0, 2.5, 5], (i, j, k) => (i, j, k) != (1, 1, 1));
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, Pushed(notched, Pull[0]), third));

        // Another material, force, place of the force, kind of support, and one load more.
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, second with { StiffnessMPa = 2001 }, third));
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, second with { SideContraction = 0.31 }, third));
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, second, Pushed(third.Grid, new(0, 0, -7.001))));
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, second with { Loads = [((SpreadLoad)second.Loads[0]) with { PlaceMm = new(40, 2.6, 2.5) }] }, third));
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, second with { Supports = [second.Supports[0], second.Supports[0]] }, third));
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, second with { Supports = [second.Supports[0] with { Kind = SupportKind.Laid }] }, third));
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(first, second with { Loads = [second.Loads[0], second.Loads[0]] }, third));

        Assert.Throws<ArgumentException>(() => GridStudy.Of([first, second], 8, out _));
    }

    // The upper 3 mm of the end are held. The first grid has no line there, thus each grid holds another place.
    [Fact]
    public void A_support_that_ends_between_two_lines_of_the_first_grid_is_refused()
    {
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(Three(Bar(2), grid => Pushed(grid, Pull[0], held: 2))));
        Grid cut(double[] x) => new(x, [0, 5], [0, 2, 5]);
        Assert.Null(FaultOf(Three(cut(BrickPart.Lines(40, 3)), grid => Pushed(grid, Pull[0], held: 2))));
    }

    // The bar is held under its first 8.8 or 11.2 mm. All three grids round this place to 10 mm in the same way, so their steps look good, and a grid with a line at
    // 8.8 mm moves 2.4 times the error farther (the review of TASK-0816). Points that a person made have no such look at their ends.
    [Theory]
    [InlineData(8.8, false)]
    [InlineData(11.2, false)]
    [InlineData(10, true)]
    public void A_support_that_ends_near_a_line_is_refused_too(double end, bool isKnown)
    {
        SolidQuestion Held(Grid grid) => Pushed(grid, Pull[0]) with { Supports = [new(SupportKind.Fixed, grid.Surface((place, outward) => outward.Z < 0 && place.X < end))] };
        var questions = Three(Bar(4), Held);
        Assert.Equal(isKnown, FaultOf(questions) != SolidFault.GridsDoNotMatch);
        SolidSupport byHand = new(SupportKind.Fixed, [.. questions[0].Supports[0].Points.Select(point => new SurfacePoint(point.Brick, point.PlaceMm, point.Outward, point.AreaMm2))]);
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(questions[0] with { Supports = [byHand] }, questions[1], questions[2]));
    }

    // A block is held at one end and laid on its table. A load down pushes each point of the table, and a load that turns the free end up lifts a piece of it.
    // The place that pushes then changes with the grid, and the next step can be larger than the error (the review of TASK-0816).
    [Theory]
    [InlineData(-100, null)]
    [InlineData(100, SolidFault.LetsGoInPart)]
    public void A_part_that_lifts_from_a_piece_of_its_support_has_no_error(double force, SolidFault? expected)
        => Assert.Equal(expected, FaultOf(Three(new([0, 10], [0, 10], [0, 5]), grid => new(grid, 2000, 0.3,
            [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.X < 0)), new(SupportKind.Laid, grid.Surface((_, outward) => outward.Z < 0))],
            [new SpreadLoad(grid.Surface((_, outward) => outward.Z > 0), new(0, 0, force), None, new(5, 5, 5))]))));

    // One brick for a thin bar that bends, and a material that nearly keeps its volume: the grids still move toward the answer in large steps.
    [Fact]
    public void Grids_that_do_not_settle_have_no_error()
        => Assert.Equal(SolidFault.NotOrderly, FaultOf(Three(Bar(1, 1), grid => Pushed(grid, new(0, 0, -0.1), 0.49))));

    [Fact]
    public void A_fault_of_one_grid_goes_out_and_gives_no_error()
    {
        var questions = Three(Bar(2), grid => Pushed(grid, new(100, 0, 0)) with { Supports = [] });
        Assert.Equal(SolidFault.NotHeld, FaultOf(questions));
        Assert.Equal(SolidFault.CanStillMove, FaultOf(Three(Bar(2), grid => Pushed(grid, new(100, 0, 0), kind: SupportKind.Laid))));
    }
}
