using Design.Mechanics;
using Design.Mechanics.Solid;

namespace Design.Tests.Mechanics.Solids;

// The stress at one place, its error, and the places that have no number (row S8.6, ADR-0835). The cases SOL-27, 30, 32, 37 and 38 are in eng/long-cases.
public sealed class CornerTests
{
    private static readonly Vector3D None = new(0, 0, 0);
    private static readonly Vector3D[] Axes = [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)];

    // Three grids of a part. The supports have springs of 1e7 N/mm for each mm2 of a point.
    private static (Grid Finest, StressStudy Stress) Read(Grid first, Func<Grid, IEnumerable<(SurfacePoint Point, Vector3D Direction)>> held, Func<Vector3D, Vector3D, Vector3D> pushMPa)
    {
        Grid[] grids = [first, first.Halved(), first.Halved().Halved()];
        var movements = grids.Select(grid =>
        {
            var loads = new double[3 * grid.NodeCount];
            foreach (var point in grid.Surface((_, _) => true))
                foreach (var (node, part) in grid.NodesOf(point.Brick).Zip(grid.Parts(point)))
                    for (var axis = 0; axis < 3; axis++)
                        loads[3 * node + axis] += part * point.AreaMm2 * pushMPa(point.PlaceMm, point.Outward).Dot(Axes[axis]);
            return HeldSolid.Of(grid, [.. held(grid).Select(one => new Spring(one.Point, one.Direction, 1e7 * one.Point.AreaMm2))], 2000, 0.3, 8, out _)!.Move(loads, out _)!.MovementsMm;
        }).ToArray();
        return (grids[2], new(grids, movements, 2000, 0.3, point => pushMPa(point.PlaceMm, point.Outward)));
    }

    // A turned block with the stress of a long pipe of 20 and 30 mm with a pressure of 1 MPa inside, near its axis where the stress changes fast. Each of its faces has the push of the formula of Lame. The ball SOL-30 of eng/long-cases
    // takes each place, this one takes one place of five.
    [Fact]
    public void The_error_of_the_stress_holds_the_exact_stress()
    {
        var (along, side) = (new Vector3D(0.8, 0.6, 0), new Vector3D(-0.6, 0.8, 0));
        Vector3D[] corners = [new(12, 0, 0), new Vector3D(12, 0, 0) + along * 8, new Vector3D(12, 0, 0) + side * 8, new(12, 0, 4)];
        var block = Shapes.Box(corners[0], along, side, 8, 8, 4);
        var (grid, stress) = Read(new([7, 13, 19], [-0.2, 5.6, 11.4], [0, 4], block), Six, (place, outward) => Exact(place) * outward);

        foreach (var point in grid.Surface((_, _) => true).Where((_, at) => at % 5 == 0))
        {
            var found = stress.At(point, out var fault);
            Assert.Null(fault);
            var exact = new PointStress(point.PlaceMm, Exact(point.PlaceMm), 0);
            var off = found!.Value.StressMPa + exact.StressMPa * -1;
            var size = Math.Sqrt(off.XX * off.XX + off.YY * off.YY + off.ZZ * off.ZZ + 2 * (off.XY * off.XY + off.XZ * off.XZ + off.YZ * off.YZ));
            Assert.InRange(size, 0, found.Value.ErrorMPa);
            Assert.InRange(found.Value.AtMostMPa, exact.SizeMPa, 1.5 * exact.SizeMPa);
        }
        Assert.Empty(stress.HighestOfPart().NotKnown);
        Assert.InRange((stress.HighestOfPart().Highest!.Value.PlaceMm with { Z = 0 }).Length(), 9.6, 10.6);

        // Six directions that hold the block, with no force in them.
        IEnumerable<(SurfacePoint, Vector3D)> Six(Grid grid) => new[] { (0, 0), (0, 1), (0, 2), (1, 1), (1, 2), (2, 2) }.Select(hold => (grid.Surface((_, _) => true).MinBy(point => (point.PlaceMm - corners[hold.Item1]).Length()), Axes[hold.Item2]));

        static SymmetricMatrix Exact(Vector3D place)
        {
            var (x, y, square) = (place.X, place.Y, place.X * place.X + place.Y * place.Y);
            var (radial, hoop) = (0.8 * (1 - 900 / square), 0.8 * (1 + 900 / square));
            return new((radial * x * x + hoop * y * y) / square, (radial * y * y + hoop * x * x) / square, 0.3 * 1.6, (radial - hoop) * x * y / square, 0, 0);
        }
    }

    // The plate of SOL-33, smaller. The corner is in the middle of a brick. Beside it, the reasons are the corner and grids that do not agree.
    [Fact]
    public void A_sharp_inside_corner_has_no_stress_and_says_why()
    {
        double[] lines = [0, 20, 40, 60];
        var plate = Shapes.Pulled([[(0, 0), (60, 0), (60, 30), (30, 30), (30, 60), (0, 60)]], 10, None, Axes[0], Axes[1]);
        var (grid, stress) = Read(new(lines, lines, [0, 10], plate), Flat, (place, outward) => outward.X > 0.99 && place.X > 59 ? outward : None);
        foreach (var (place, expected) in new[] { (new Vector3D(30, 30, 5), (SolidFault?)SolidFault.SharpCorner), (new(33, 30, 5), SolidFault.SharpCorner), (new(56, 30, 5), null) })
        {
            var found = stress.At(grid.Surface((_, _) => true).MinBy(point => (point.PlaceMm - place).Length()), out var fault);
            Assert.Equal(expected, fault);
            Assert.Equal(expected is null, found is not null);
        }
        var notKnown = stress.HighestOfPart().NotKnown;
        Assert.Contains(notKnown, one => one.Why == SolidFault.SharpCorner);
        Assert.All(notKnown, one => Assert.InRange((one.PlaceMm with { Z = 0 } - new Vector3D(30, 30, 0)).Length(), 0, 15));

        static IEnumerable<(SurfacePoint, Vector3D)> Flat(Grid grid) => Axes.SelectMany(axis => grid.Surface((place, outward) => outward.Dot(axis) < -0.99 && place.Dot(axis) == 0).Select(point => (point, axis)));
    }

    [Fact]
    public void The_peak_at_a_sharp_corner_grows_with_each_grid()
    {
        var peaks = new[] { ("25", 4), ("12.5", 8), ("6.25", 16) }.Select(size =>
        {
            var (name, bricks) = size;
            var plate = new BrickPart(BrickPart.Lines(100, bricks), BrickPart.Lines(100, bricks), [0, 10], 2000, 0.3, (i, j, _) => 2 * i < bricks || 2 * j < bricks)
                .Hold(place => place.X == 0, 0).Hold(place => place.Y == 0, 1).Hold(place => place.Z == 0, 2).Press(0, true, Axes[0]);
            var (grid, movements) = (plate.Grid, plate.Move(8).MovementsMm);
            double[] gauss = [(1 - Math.Sqrt(0.6)) / 2, 0.5, (1 + Math.Sqrt(0.6)) / 2];
            // Each brick has a face at z 0.
            var near = grid.Surface((place, outward) => outward.Z < -0.99 && (place - new Vector3D(50, 50, 0)).Length() < 30).Select(point => point.Brick).Distinct();
            var peak = near.Max(copy => Enumerable.Range(0, 27).Max(at =>
            {
                var (from, to) = (grid.PlaceMm(grid.NodesOf(copy)[0]), grid.PlaceMm(grid.NodesOf(copy)[^1]));
                var place = from + new Vector3D((to - from).X * gauss[at % 3], (to - from).Y * gauss[at / 3 % 3], (to - from).Z * gauss[at / 9]);
                var s = CutBricksTests.StressAt(grid, movements, new(copy, place, default, 0), 2000, 0.3);
                return new PointStress(place, new(s[0, 0], s[1, 1], s[2, 2], s[0, 1], s[0, 2], s[1, 2]), 0).MisesMPa;
            }));
            return (name, peak);
        }).ToList();

        foreach (var (name, peak) in peaks)
            HeldSolidTests.Holds("SOL-33", $"peak, {name} mm", peak);
        Assert.True(peaks[2].peak / peaks[1].peak >= HeldSolidTests.Answer("SOL-33", "growth of the peak at the last step").GetProperty("atLeast").GetDouble());
    }

    // None of the three grids sees the hole or the groove: they agree on a stress without it. Neither is a sharp corner, so nobody is told to round it. The groove has sides of 20 degrees
    // and a round bottom, or no round bottom, or it is a part of a circle: its true stress is 1.4 times that of the bar or more, and at least 1.3 times for the groove with a turn of 8 degrees.
    [Theory]
    [InlineData("hole")]
    [InlineData("groove")]
    [InlineData("groove, not round")]
    [InlineData("arc")]
    [InlineData("groove of 8 degrees")]
    public void A_form_smaller_than_a_brick_takes_the_number_away(string form)
    {
        (double, double)[] Arc(double radius, double bottom, int from, int to, int sides) => [.. Enumerable.Range(0, sides + 1).Select(side => (from + (to - from) * side / (double)sides) * Math.PI / 180)
            .Select(angle => (7.7 + radius * Math.Sin(angle), bottom + radius - radius * Math.Cos(angle)))];
        var groove = form switch { "groove" => [(7.9, 3), .. Arc(0.117, 2.935, 20, -20, 8), (7.5, 3)], "groove, not round" => [(7.92, 3), (7.7, 2.92), (7.48, 3)], "groove of 8 degrees" => [(7.95, 3), (7.71, 2.983218), (7.7, 2.982868), (7.69, 2.983218), (7.45, 3)], "arc" => Arc(0.3, 3 - 0.3 * (1 - Math.Cos(Math.PI / 9)), 20, -20, 8), _ => Array.Empty<(double, double)>() };
        (double, double)[][] loops = [[(0, 0), (10, 0), (10, 3), .. groove, (0, 3)], .. form == "hole" ? new[] { Arc(0.05, 1.65, 360, 0, 16)[1..] } : []];
        var bar = Shapes.Pulled(loops, 4, None, Axes[0], Axes[1]);
        Grid[] grids = [new([0, 3, 6, 10], [0, 3], [0, 4], bar), null!, null!];
        (grids[1], grids[2]) = (grids[0].Halved(), grids[0].Halved().Halved());
        var study = GridStudy.Of([.. grids.Select(grid => new SolidQuestion(grid, 1000, 0.3, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.X < -0.99))],
            [new SpreadLoad(grid.Surface((_, outward) => outward.X > 0.99), new(0, 12, 0), None, new(10, 1.5, 2))]))], 8, out var fault);
        Assert.Null(fault);
        Assert.Equal([SolidFault.BesideASupport, SolidFault.StressNotAccurate], study!.Stress.HighestOfPart().NotKnown.Select(one => one.Why));
    }

    // A print that is pulled at 37 degrees to its layers has 5 MPa in each place, and no even material has this movement.
    [Fact]
    public void A_print_has_the_stress_of_its_layers()
    {
        Grid[] grids = [new([0, 7, 10], [0, 4], [0, 5]), null!, null!];
        (grids[1], grids[2]) = (grids[0].Halved(), grids[0].Halved().Halved());
        var study = GridStudy.Of([.. grids.Select(grid => grid.Surface((_, outward) => Math.Abs(outward.X) > 0.5).ToList() is var ends ? new SolidQuestion(grid, 2208, 0.37, [], [new PressureLoad(ends, [.. ends.Select(_ => -5.0)])])
            { Layers = new(new(2669, 2583, 2208, 919, 844, 844, 0.43, 0.37, 0.37), new(0.8, 0, -0.6), new(0.6, 0, 0.8)), Free = new(1.24e-6, default) } : null!)], 8, out _);
        var highest = study!.Stress.HighestOfPart();
        Assert.Empty(highest.NotKnown);
        Assert.Equal(5, highest.Highest!.Value.StressMPa.XX, 1e-6);
        Assert.Equal(5, highest.Highest!.Value.AtMostMPa, 1e-4);
    }

    // 3, 1 and -2 MPa along three directions that are turned.
    [Fact]
    public void The_pulls_without_shear_are_the_ones_of_the_turned_stress()
    {
        Vector3D[] turned = [new(2 / 3.0, 2 / 3.0, 1 / 3.0), new(-2 / 3.0, 1 / 3.0, 2 / 3.0), new(1 / 3.0, -2 / 3.0, 2 / 3.0)];
        double[] pulls = [3, 1, -2];
        double Of(Vector3D one, Vector3D other) => pulls.Zip(turned).Sum(pull => pull.First * pull.Second.Dot(one) * pull.Second.Dot(other));
        var stress = new PointStress(None, new(Of(Axes[0], Axes[0]), Of(Axes[1], Axes[1]), Of(Axes[2], Axes[2]), Of(Axes[0], Axes[1]), Of(Axes[0], Axes[2]), Of(Axes[1], Axes[2])), 1);
        Assert.Equal([-2, 1, 3], stress.PrincipalMPa.Order().Select(pull => Math.Round(pull, 9)));
        Assert.Equal(Math.Sqrt(19), stress.SizeMPa, 1e-9);
        Assert.Equal(Math.Sqrt(19) + Math.Sqrt(1.5), stress.AtMostMPa, 1e-9);
    }
}
