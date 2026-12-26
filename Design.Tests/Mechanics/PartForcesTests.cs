using Design.Core.Mechanics;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Solid;
using Design.Tests.Mechanics.Solids;
using Design.Values;

namespace Design.Tests.Mechanics;

// The forces of a motion on one part (row S8.8, ADR-0832), and a part that nothing holds.
public sealed class PartForcesTests
{
    private const double Density = 1.24e-6;
    private static readonly Vector3D None = new(0, 0, 0), X = new(1, 0, 0), Z = new(0, 0, 1);
    private static readonly UnitQuaternion Straight = new(1, 0, 0, 0);

    // Turns z of the part to x of the world.
    private static readonly UnitQuaternion Lying = new(Math.Sqrt(0.5), 0, Math.Sqrt(0.5), 0);

    // A bar of 60 x 10 x 4 mm turns about its z, and a joint pulls its end. The inner force at x from the middle is density x area x turn^2 x (L^2 / 4 - x^2) / 2, and the pull gives its part
    // of the mass behind x. The stretch of each brick shows its mean force: with no side contraction it is exact.
    [Theory]
    [InlineData(300, 0, 0)]
    [InlineData(0, 20, 0)]
    [InlineData(300, 20, 5)]
    public void A_thrown_bar_that_turns_has_no_reaction_and_the_known_inner_force(double turnRate, double pull, double across)
    {
        ForceRecord[] forces = pull == 0 ? [] : [new(0, null, new(0.06, 0.005, 0.002), Lying * new Vector3D(pull, across, 0), None, null, null, null, "joint", ValueState.Typed)];
        var instant = PartForces.Of(0, new(0.03, 0.005, 0.002), [new(1, [new(new(3, 4, 5), Lying, new(7, 0, 0), X * turnRate)], forces, ValueState.Typed)])!.Instants.Single();

        var grid = new Grid(BrickPart.Lines(60, 6), BrickPart.Lines(10, 2), [0, 4]);
        var end = grid.Surface((_, outward) => outward.X > 0.5);
        var question = new SolidQuestion(grid, 2000, 0, [], [.. instant.Forces.Select(force => new SpreadLoad(end, force.ForceN, force.MomentNmm, force.PlaceMm))]) { Free = new(Density, instant.TurnRate) };
        var answer = question.Answer(1, out var fault);
        Assert.Null(fault);
        Assert.InRange(answer!.BalanceError, 0, 1e-6);
        double[] places = [.. BrickPart.Lines(60, 6).Select(x => Mean(grid, answer, x))];
        for (var brick = 0; brick < 6; brick++)
        {
            var (from, to) = (10 * brick - 30.0, 10 * brick - 20.0);
            var turning = Density / 1000 * 40 * turnRate * turnRate / 2 * (900 - (from * from + from * to + to * to) / 3);
            Assert.Equal(turning + pull * (brick + 0.5) / 6, 2000 * 40 * (places[brick + 1] - places[brick]) / 10, 1e-6 * (pull + 1));
        }
    }

    // The mean movement along x of a line of nodes in the middle of the bar, where a bend moves nothing.
    private static double Mean(Grid grid, SolidAnswer answer, double x)
        => answer.MovementsMm[3 * Enumerable.Range(0, grid.NodeCount).Single(node => grid.PlaceMm(node) == new Vector3D(x, 5, 2))];

    // The bar lies oblique in the bricks. Three grids of it have an error too, although they have no support.
    [Fact]
    public void A_thrown_bar_that_cuts_its_bricks_stretches_by_the_formula()
    {
        var (along, up) = (new Vector3D(0.8, 0.6, 0), new Vector3D(-0.6, 0.8, 0));
        SolidQuestion On(Grid grid) => new(grid, 1000, 0, [], []) { Free = new(Density, Z * 300) };
        var first = new Grid([-1.8, 8], [0, 8.4], [0, 4], Shapes.Box(None, along, up, 10, 3, 4));
        var study = GridStudy.Of([On(first), On(first.Halved()), On(first.Halved().Halved())], 8, out var fault);
        Assert.Null(fault);
        double End(int side) => study!.Grid.Surface((_, outward) => outward.Dot(along) * side > 0.99)
            .Sum(point => CutBricksTests.MovementAt(study.Grid, study.Finest.MovementsMm, point).Dot(along) * point.AreaMm2 / 12);
        var expected = Density / 1000 * 300 * 300 * 1000 / (12 * 1000);
        Assert.Equal(expected, End(1) - End(-1), 0.01 * expected);
        Assert.InRange(study!.ErrorMm, 0, 0.3 * expected);
    }

    // A link of 2 kg turns about the end of its arm, at 3 rad/s. The pivot holds its centre, 0.5 m away, with m r w^2 = 9 N. The parent feels the opposite force at its own place.
    [Fact]
    public void A_joint_gives_its_force_to_its_two_parts()
    {
        LinkedPart Part(double mass) => new(new(mass, X * 0.5, new(1, 1, 1, 0, 0, 0)), ValueState.Typed);
        var machine = new LinkedParts([Part(1), Part(2)], [new("hinge", JointKind.Pivot, 0, 1, new(X * 0.2, Straight), new(None, Straight))], 0, new(None, Straight), None);
        StepResult Step(params JointShock[] shocks) => new(new(0, [1.4], [3], []), new(0.1, [1.7], [3], []), machine.Forces([new(1.55, 3, 0)], []), [0], [0], shocks, default, 0, ValueState.Unconfirmed);

        var instant = MachineInstant.Of(machine, Step(), [])!;
        var child = PartForces.Of(1, X * 0.5, [instant])!.Instants.Single();
        var force = Assert.Single(child.Forces);
        Near(None, force.PlaceMm);
        Near(X * -9, force.ForceN);
        Near(Z * 3, child.TurnRate);
        var other = Assert.Single(PartForces.Of(0, None, [instant])!.Instants.Single().Forces);
        Near(X * 200, other.PlaceMm);
        Near(instant.Bodies[1].Turn * X * 9, other.ForceN);

        // The state of a spring, a motor or a friction is only in the step.
        Assert.Equal(ValueState.Unconfirmed, PartForces.Of(1, None, [instant])!.Status);
        Assert.Null(MachineInstant.Of(machine, Step(new JointShock(0, 0.1, 3, 1, 1)), []));
    }

    private static void Near(Vector3D expected, Vector3D number) => Assert.InRange((expected - number).Length(), 0, 1e-9);

    // The instants 1 to 9 of a part that a force along x pushes. The first one of two equal instants stays, and one unknown force leaves no answer.
    [Fact]
    public void The_worst_instants_stay_and_an_unknown_force_gives_none()
    {
        MachineInstant At(double time, Vector3D force, double turn = 0, ValueState status = ValueState.Typed, int against = 1)
            => new(time, [new(None, Straight, None, Z * turn), new(None, Straight, None, None)], [new(0, against, None, force, None, null, null, null, "one", status), new(0, null, None, X, None, null, null, null, "two", ValueState.Sheet)], ValueState.Sheet);
        double[]? Times(params MachineInstant[] motion) => PartForces.Of(0, None, motion)?.Instants.Select(instant => instant.Time).ToArray();

        // 1 is the first one of all that nothing changes, 3 pulls against the other force, 4 leaves the most, 6 turns.
        Assert.Equal([1, 3, 4, 6], Times(At(1, None), At(2, X), At(3, X * -5), At(4, X * 4.5), At(5, X * -5), At(6, None, 2), At(7, None, -2))!);
        Assert.Null(Times(At(1, X), At(2, None, status: ValueState.Unknown)));
        Assert.Null(Times(At(1, X), At(2, X * double.NaN)));
        Assert.Null(Times());
        Assert.Equal(ValueState.Typed, PartForces.Of(0, None, [At(1, X)])!.Status);
    }
}
