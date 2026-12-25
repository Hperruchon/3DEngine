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
        var answer = question.Answer(4, out var fault);
        Assert.Null(fault);
        return answer!;
    }

    private static SolidFault? FaultOf(params SolidQuestion[] questions)
    {
        var study = GridStudy.Of(questions, 4, out var fault);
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
    public void The_second_grid_of_the_box_moves_as_the_case_says()
        => HeldSolidTests.Holds("SOL-36", "movement, second grid of the error bar", Reading(BoxGrids.Grid(40).Halved()));

    // The movement of a finer grid of the same bar, that the study does not see, is the judge of its error.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void The_error_holds_the_movement_of_a_finer_grid(int load)
    {
        var questions = Three(Bar(1), grid => Pushed(grid, Pull[load]));
        var study = GridStudy.Of(questions, 4, out var fault);
        Assert.Null(fault);
        var finer = Answered(Pushed(questions[2].Grid.Halved(), Pull[load])).MovementsMm;
        var (fine, finest) = (questions[2].Grid, questions[2].Grid.Halved());
        var (step, largest) = (0.0, 0.0);
        for (var node = 0; node < fine.NodeCount; node++)
        {
            var place = fine.PlaceMm(node);
            var same = finest.Node((int)Math.Round(place.X / 40 * (finest.Nodes(0) - 1)), (int)Math.Round(place.Y / 5 * (finest.Nodes(1) - 1)), (int)Math.Round(place.Z / 5 * (finest.Nodes(2) - 1)));
            for (var direction = 0; direction < 3; direction++)
                step = Math.Max(step, Math.Abs(finer[3 * same + direction] - study!.Finest.MovementsMm[3 * node + direction]));
            largest = Math.Max(largest, Math.Abs(finer[3 * same + 2]) + Math.Abs(finer[3 * same]));
        }
        Assert.InRange(study!.ErrorMm, 2 * step, 0.2 * largest);
    }

    // A pull with no side contraction is the same line on each grid: only the bed of the support changes, and it halves. The movement of the bar with
    // a stiff support is force x length / (E x area).
    [Fact]
    public void A_bar_that_is_pulled_has_a_very_small_error_that_holds_its_exact_movement()
    {
        var questions = Three(Bar(2), grid => Pushed(grid, new(100, 0, 0), 0));
        var study = GridStudy.Of(questions, 4, out var fault);
        Assert.Null(fault);
        const double Exact = 100.0 * 40 / (2000 * 25);
        var end = study!.Finest.MovementsMm[3 * (questions[2].Grid.Nodes(0) - 1)];
        Assert.InRange(Math.Abs(end - Exact), 0, study.ErrorMm);
        Assert.InRange(study.ErrorMm, 0, 1e-3 * Exact);
    }

    [Fact]
    public void A_part_with_no_load_does_not_move_and_has_no_error()
    {
        var study = GridStudy.Of(Three(Bar(2), grid => Pushed(grid, None)), 4, out var fault);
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

        Assert.Throws<ArgumentException>(() => GridStudy.Of([first, second], 4, out _));
    }

    // The upper 3 mm of the end are held. The first grid has no line there, thus each grid holds another place.
    [Fact]
    public void A_support_that_ends_between_two_lines_of_the_first_grid_is_refused()
    {
        Assert.Equal(SolidFault.GridsDoNotMatch, FaultOf(Three(Bar(2), grid => Pushed(grid, Pull[0], held: 2))));
        Grid cut(double[] x) => new(x, [0, 5], [0, 2, 5]);
        Assert.Null(FaultOf(Three(cut(BrickPart.Lines(40, 4)), grid => Pushed(grid, Pull[0], held: 2))));
    }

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
