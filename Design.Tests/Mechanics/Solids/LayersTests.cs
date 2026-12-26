using Design.Mechanics;
using Design.Mechanics.Solid;
using Design.Values;

namespace Design.Tests.Mechanics.Solids;

// A print with its layers (row S8.7, ADR-0831), against the case SOL-35, against the formula of a pull that is oblique to the layers, and against many directions.
public sealed class LayersTests
{
    private static readonly LayerNumbers Study = new(2669, 2583, 2208, 919, 844, 844, 0.43, 0.37, 0.37);
    private static readonly Vector3D X = new(1, 0, 0), Z = new(0, 0, 1);

    // The mean movement of the end of the bar of the case along the load.
    private static double End(LayeredMaterial? layers, double stiffness = 2208, double side = 0.37, int bricks = 12)
    {
        var grid = new Grid(BrickPart.Lines(60, bricks), BrickPart.Lines(10, 2), BrickPart.Lines(4, 1));
        var end = grid.Surface((_, outward) => outward.X > 0.5);
        var answer = new SolidQuestion(grid, stiffness, side, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.X < -0.5))], [new SpreadLoad(end, Z * 10, default, new(60, 5, 2))])
            { Layers = layers }.Answer(8, out _)!;
        return end.Sum(point => CutBricksTests.MovementAt(grid, answer.MovementsMm, point).Z * point.AreaMm2) / 40;
    }

    [Fact]
    public void A_bar_bends_more_when_the_layers_lie_across_it()
    {
        var (along, across) = (End(new(Study, X, Z)), End(new(Study, Z, X)));
        HeldSolidTests.Holds("SOL-35", "calculated, along", along);
        HeldSolidTests.Holds("SOL-35", "calculated, across", across);
        HeldSolidTests.Holds("SOL-35", "across over along, calculated", across / along);
    }

    // Nothing holds the block, and it leans too: the mean of each end counts. The stretch of an oblique pull is c^4 / S1 + s^4 / S3 + c^2 s^2 (1 / G31 - 2 V13 / S1).
    [Fact]
    public void An_oblique_pull_stretches_a_block_as_the_formula_says()
    {
        var grid = new Grid([0, 7, 10], [0, 4], [0, 5]);
        SurfacePoint[] ends = [.. grid.Surface((_, outward) => outward.X > 0.5), .. grid.Surface((_, outward) => outward.X < -0.5)];
        var answer = new SolidQuestion(grid, 2208, 0.37, [], [new PressureLoad(ends, [.. ends.Select(_ => -5.0)])])
            { Layers = new(Study, new(0.8, 0, -0.6), new(0.6, 0, 0.8)), Free = new(1.24e-6, default) }.Answer(1, out var fault);
        Assert.Null(fault);
        var stretch = 0.4096 / 2669 + 0.1296 / 2208 + 0.2304 * (1.0 / 844 - 2 * 0.37 / 2669);
        Assert.Equal(5 * 10 * stretch, ends.Sum(point => point.Outward.X * CutBricksTests.MovementAt(grid, answer!.MovementsMm, point).X * point.AreaMm2) / 20, 1e-9);
    }

    [Fact]
    public void An_unknown_print_direction_gives_at_least_the_movement_of_each_direction()
    {
        var (stiffness, side) = Study.Softest();
        var softest = End(null, stiffness, side, 3);
        var random = new Random(35);
        var worst = Enumerable.Range(0, 30).Select(at => at == 0 ? (X, Z) : at == 1 ? (Z, X) : Frame(random)).Max(frame => End(new(Study, frame.Item1, frame.Item2), bricks: 3));
        Assert.InRange(worst, 0.95 * softest, softest);
    }

    private static (Vector3D, Vector3D) Frame(Random random) => (Direction(random), Direction(random)) is var (one, other) ? (one, one.Cross(other).Unit()) : default;

    private static Vector3D Direction(Random random) => new Vector3D(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5).Unit();

    private static LayerStrength Strength(double? slip = 14.3, ValueState state = ValueState.Sheet)
        => new(new(31, null, null, state), new(28, null, null, state), new(slip, null, null, state));

    // The layers lie across z. A use of 1 is the strength of the sheet times 0.66, or the typed one.
    [Theory]
    [InlineData(31, 0, 0, 14.3, ValueState.Sheet, 1 / 0.66)]
    [InlineData(0, 28, 0, 14.3, ValueState.Sheet, 1 / 0.66)]
    [InlineData(0, 0, 14.3, 14.3, ValueState.Sheet, 1 / 0.66)]
    [InlineData(0, 28, 0, 14.3, ValueState.Typed, 1.0)]
    [InlineData(1, 0, 0, 14.3, ValueState.Unconfirmed, null)]
    [InlineData(1, 0, 0, null, ValueState.Sheet, null)]
    [InlineData(double.NaN, 0, 0, 14.3, ValueState.Sheet, null)]
    public void A_stress_uses_a_part_of_the_strength_and_an_unknown_strength_gives_no_number(double inLayer, double through, double slip, double? slipStrength, ValueState state, double? use)
    {
        var its = Strength(slipStrength, state).Use(new(inLayer, 0, through, 0, slip, 0), Z);
        Assert.Equal(use is null, its is null);
        Assert.Equal(use ?? 0, its ?? 0, 1e-9);
    }

    // The judge looks in many directions. The calculation has the worst one in closed form.
    [Fact]
    public void An_unknown_print_direction_uses_the_strength_as_the_worst_direction_does()
    {
        var random = new Random(56);
        for (var stress = 0; stress < 20; stress++)
        {
            double[] six = [.. Enumerable.Range(0, 6).Select(_ => 40 * random.NextDouble() - 20)];
            var its = new SymmetricMatrix(six[0], six[1], six[2], six[3], six[4], six[5]);
            // The last ones slip as well as they pull.
            var strength = Strength(stress < 14 ? 14.3 : 40);
            var worst = Enumerable.Range(0, 1500).Max(_ => strength.Use(its, Direction(random))!.Value);
            Assert.InRange(strength.Use(its, null)!.Value, worst * (1 - 1e-12), worst * 1.03);
        }
    }
}
