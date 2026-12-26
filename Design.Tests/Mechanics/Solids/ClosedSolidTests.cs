using Design.Mechanics;
using Design.Mechanics.Solid;

namespace Design.Tests.Mechanics.Solids;

// Any closed solid of triangles in the bricks (row S8.5, ADR-0406), against the cases SOL-29 and SOL-30 and against the volume of the solid itself.
public sealed class ClosedSolidTests
{
    private static readonly Vector3D[] Axes = [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)];
    private static readonly Vector3D None = new(0, 0, 0);
    private static readonly Vector3D Along = new Vector3D(13, 34, -14) * (1 / 39.0);
    private static readonly Vector3D Side = new Vector3D(-26, 19, 22) * (1 / 39.0);

    // The weights of all the points of the bricks give the volume and the middle of the solid (section B3 of the sheet). Boxes, plates with a hole, thin plates, and heads with and
    // without an empty room inside.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    public void Fifty_turned_solids_keep_their_volume_and_their_middle(int tenth)
    {
        var random = new Random(tenth);
        Vector3D Any() => new(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5);
        double[] Lines() => [-20, .. Enumerable.Range(-2, 4).Select(line => 8 * line + 3 * random.NextDouble()), 21];
        (double, double)[] Star(double radius, int corners) => [.. Enumerable.Range(0, corners).Select(corner => (Angle: (corner + 0.8 * random.NextDouble()) * 2 * Math.PI / corners, Radius: radius * (0.7 + 0.3 * random.NextDouble())))
            .Select(at => (at.Radius * Math.Cos(at.Angle), at.Radius * Math.Sin(at.Angle)))];
        for (var solid = 0; solid < 5; solid++)
        {
            var (along, origin) = (Any().Unit(), Any() * 10);
            var side = Any().Cross(along).Unit();
            var part = solid switch
            {
                0 => Shapes.Box(origin, along, side, 9, 7, 5),
                1 => Shapes.Pulled([Star(9, 7), Star(3, 5)], 6, origin, along, side),
                2 => Shapes.Pulled([Star(9, 3 + random.Next(6))], 0.3 + random.NextDouble(), origin, along, side),
                _ => Shapes.Head(origin, 12, solid == 3, random),
            };
            var (volume, moment) = new Grid(Lines(), Lines(), Lines(), part).Material();
            Assert.Equal(1, volume / part.VolumeMm3, 1e-10);
            Assert.InRange((moment - part.FirstMomentMm4).Length() / (20 * part.VolumeMm3), 0, 1e-10);
        }
    }

    // Two boxes in one surface. Where they cross or touch each other by a side, nobody knows what the surface means. A good solid has no two pieces of its surface at one place.
    [Theory]
    [InlineData(4, 0, SolidFault.CrossesItself)]
    [InlineData(3, 1, SolidFault.CrossesItself)]
    [InlineData(6, 0, SolidFault.CrossesItself)]
    [InlineData(6, 2, SolidFault.CrossesItself)]
    [InlineData(7, 0, null)]
    public void A_surface_that_goes_through_itself_has_no_number(double right, double up, SolidFault? expected)
    {
        Vector3D[] Corners(Vector3D from) => [.. Enumerable.Range(0, 8).Select(corner => from + new Vector3D(6 * (corner & 1), 5 * (corner >> 1 & 1), 4 * (corner >> 2)))];
        (int, int, int)[] box = [(0, 2, 1), (1, 2, 3), (4, 5, 6), (5, 7, 6), (0, 1, 4), (1, 5, 4), (2, 6, 3), (3, 6, 7), (0, 4, 2), (2, 4, 6), (1, 3, 5), (3, 7, 5)];
        var both = new ClosedSolid([.. Corners(None), .. Corners(new(right, up, 0))], [.. box, .. box.Select(its => (its.Item1 + 8, its.Item2 + 8, its.Item3 + 8))]);
        var grid = new Grid([0, 5, 10, 13], [0, 4, 8], [0, 3, 6], both);
        Assert.True(expected is not null || Math.Abs(grid.Material().VolumeMm3 - 240) < 1e-9);
        _ = HeldSolid.Of(grid, [.. grid.Surface((_, outward) => outward.Z < -0.99).SelectMany(point => Axes.Select(axis => new Spring(point, axis, 1000)))], 1000, 0.3, 1, out var fault);
        Assert.Equal(expected, fault);
    }

    // The corners of an imported part have 7 digits. The sides of its tube are then not flat to the last digit, and each grid must cut it as it cuts the exact one.
    [Theory]
    [InlineData(9)]
    [InlineData(4.5)]
    public void A_turned_tube_with_rounded_corners_is_cut_as_the_exact_one(double size)
    {
        (double, double)[] Ring(double radius) => [.. Enumerable.Range(0, 16).Select(corner => (radius * Math.Cos(corner * Math.PI / 8), radius * Math.Sin(corner * Math.PI / 8)))];
        ClosedSolid Tube(Func<double, double>? rounded) => Shapes.Pulled([Ring(5), Ring(3)], 20, new(20, 10, 5), Along, Side, rounded);
        var (exact, given) = (Tube(null), Tube(place => (float)place));
        Assert.InRange(given.VolumeMm3 / exact.VolumeMm3, 1 - 1e-6, 1 + 1e-6);
        double[] Lines(Vector3D axis) => [.. Enumerable.Range(0, (int)(45 / size) + 1).Select(line => (new Vector3D(20, 10, 5) + Along.Cross(Side) * 10).Dot(axis) - 22 + size * line)];
        var grid = new Grid(Lines(Axes[0]), Lines(Axes[1]), Lines(Axes[2]), given);
        Assert.Equal(1, grid.Material().VolumeMm3 / given.VolumeMm3, 1e-10);
        _ = HeldSolid.Of(grid, [.. grid.Surface((_, outward) => outward.Dot(Along.Cross(Side)) < -0.99).SelectMany(point => Axes.Select(axis => new Spring(point, axis, 1000)))], 1000, 0.3, 8, out var fault);
        Assert.Null(fault);
    }

    // A fin as thin as the rounding of its corners, or a little thicker. It must not leave with the rounding: it has no number. The straight one has no thickness left.
    [Theory]
    [InlineData(1e-6, false)]
    [InlineData(1e-6, true)]
    [InlineData(1e-5, true)]
    [InlineData(1e-4, true)]
    public void A_fin_as_thin_as_the_rounding_has_a_reason(double thick, bool isTurned)
    {
        var (low, high) = (10 - thick / 2, 10 + thick / 2);
        var solid = Shapes.Pulled([[(0, 0), (20, 0), (20, low), (25, low), (25, high), (20, high), (20, 20), (0, 20)]], 10, new(20, 10, 5), isTurned ? Along : new(1, 0, 0), isTurned ? Side : new(0, 1, 0), place => (float)place);
        Assert.Null(GridStudy.Of(solid, _ => throw new NotSupportedException(), 500_000_000, 8, out var fault));
        Assert.Equal(SolidFault.TooThinForTheGrid, fault);
    }

    // A bar with one corner cut off, as a union or a round edge leaves it. The small triangle does not keep a plane of its own when the corners are rounded, or when they move to
    // the planes of the large sides. The bricks have the volume of the solid, or there is a reason.
    [Theory]
    [InlineData(1e-5, true, SolidFault.TooRough)]
    [InlineData(3e-5, false, null)]
    public void A_corner_cut_off_by_less_than_the_rounding_has_its_volume_or_a_reason(double cut, bool isTurned, SolidFault? expected)
    {
        var (along, side) = isTurned ? (Along, Side) : (new(1, 0, 0), new(0, 1, 0));
        Vector3D At(double x, double y, double z) => along * x + side * y + along.Cross(side) * z is var place && isTurned ? new((float)place.X, (float)place.Y, (float)place.Z) : place;
        Vector3D[] corners = [At(0, 0, 0), At(100, 0, 0), At(100, 20, 0), At(0, 20, 0), At(0, 0, 20), At(100, 0, 20), At(0, 20, 20), At(100 - cut, 20, 20), At(100, 20 - cut, 20), At(100, 20, 20 - cut)];
        var solid = new ClosedSolid(corners, [(0, 3, 2), (0, 2, 1), (0, 1, 5), (0, 5, 4), (0, 4, 6), (0, 6, 3), (4, 5, 8), (4, 8, 7), (4, 7, 6), (1, 2, 9), (1, 9, 8), (1, 8, 5), (3, 6, 7), (3, 7, 9), (3, 9, 2), (7, 8, 9)]);
        double[] Lines(Vector3D axis) => corners.Min(corner => corner.Dot(axis)) - 1 is var from && corners.Max(corner => corner.Dot(axis)) + 1 is var to ? [.. Enumerable.Range(0, 4).Select(line => from + (to - from) * line / 3)] : [];
        var grid = new Grid(Lines(Axes[0]), Lines(Axes[1]), Lines(Axes[2]), solid);
        Assert.True(expected is not null || Math.Abs(grid.Material().VolumeMm3 / 40000 - 1) < 1e-6);
        _ = HeldSolid.Of(grid, [.. grid.Surface((_, outward) => outward.Dot(along) < -0.99).SelectMany(point => Axes.Select(axis => new Spring(point, axis, 1000)))], 1000, 0.3, 8, out var fault);
        Assert.Equal(expected, fault);
    }

    // Each face of a brick is one more cut in the last one. Past 300 cuts the calculation stops with a reason, before the program has no stack left. Smaller bricks have fewer faces.
    [Theory]
    [InlineData(1, SolidFault.TooManyFaces)]
    [InlineData(2, null)]
    public void A_brick_with_hundreds_of_faces_has_a_reason(int bricks, SolidFault? expected)
    {
        double[] lines = [.. Enumerable.Range(0, bricks + 1).Select(line => 31.0 * line / bricks)];
        var grid = new Grid(lines, lines, lines, Shapes.EighthOfBall(20, 30, 16));
        _ = HeldSolid.Of(grid, [.. grid.Surface((_, outward) => outward.Z < -0.99).SelectMany(point => Axes.Select(axis => new Spring(point, axis, 1000)))], 1000, 0.3, 8, out var fault);
        Assert.Equal(expected, fault);
    }

    // The bar of 10 x 10 x 100 mm with a turn about the three axes. Bricks of 5 mm cut its held end and its pushed end.
    [Fact]
    public void A_bent_bar_moves_the_same_with_a_turn_in_three_directions()
    {
        Vector3D along = Along, side = Side, up = new Vector3D(26, 2, 29) * (1 / 39.0);
        var bar = Shapes.Box(side * -5 + up * -5, along, side, 100, 10, 10);
        Vector3D[] corners = [.. from length in new[] { 0, 100 } from wide in new[] { -5, 5 } from high in new[] { -5, 5 } select along * length + side * wide + up * high];
        var grid = CutBricksTests.Around(bar, 7, corners, 0.2);
        var end = grid.Surface((_, outward) => outward.Dot(along) > 0.99);
        var question = new SolidQuestion(grid, 2000, 0.3, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.Dot(along) < -0.99))], [new SpreadLoad(end, up * 10, None, along * 100)]);
        var answer = question.Answer(8, out var fault);
        Assert.Null(fault);
        HeldSolidTests.Holds("SOL-29", "end movement, turn in three directions", CutBricksTests.Mean(grid, answer!.MovementsMm, end, up));
    }

    // One eighth of a thick ball with a pressure inside. Each of its three flat sides holds its own direction only. The stress is the mean of the inside face: at one point
    // it can be 5 times the tolerance off, also in a whole brick (ADR-0406). Row S8.6 says how to read the stress at a point.
    [Fact]
    public void A_thick_ball_has_the_stress_and_the_growth_of_the_formula()
    {
        double[] lines = [0, 5, 10, 15, 20, 25, 30];
        var grid = new Grid(lines, lines, lines, Shapes.EighthOfBall(20, 30, 32));
        var springs = Axes.SelectMany(axis => grid.Surface((place, outward) => outward.Dot(axis) < -0.999999 && place.Dot(axis) < 1e-9).Select(point => new Spring(point, axis, 1e9 * point.AreaMm2 / 100))).ToArray();
        SurfacePoint[] Round(int side) => grid.Surface((place, outward) => place.Unit().Dot(outward) * side > 0.9);
        var (inside, outside) = (Round(-1), Round(1));
        var loads = new double[3 * grid.NodeCount];
        foreach (var point in inside)
            foreach (var (node, part) in grid.NodesOf(point.Brick).Zip(grid.Parts(point)))
                for (var axis = 0; axis < 3; axis++)
                    loads[3 * node + axis] -= part * point.AreaMm2 * point.Outward.Dot(Axes[axis]);
        var movements = HeldSolid.Of(grid, springs, 2000, 0.3, 8, out _)!.Move(loads, out var fault)!.MovementsMm;
        Assert.Null(fault);
        foreach (var (name, points) in new[] { ("inside", inside), ("outside", outside) })
            foreach (var point in points.Where((_, at) => at % 97 == 0))
                HeldSolidTests.Holds("SOL-30", $"growth of the {name} radius", CutBricksTests.MovementAt(grid, movements, point).Dot(point.PlaceMm.Unit()));
        var read = inside.Where((_, at) => at % 7 == 0).ToArray();
        HeldSolidTests.Holds("SOL-30", "hoop stress on the inside face", read.Sum(point =>
        {
            var along = point.PlaceMm.Cross(new(0.48, 0.6, 0.64)).Unit();
            return point.AreaMm2 * CutBricksTests.Along(CutBricksTests.StressAt(grid, movements, point, 2000, 0.3), along, along);
        }) / read.Sum(point => point.AreaMm2));
    }
}
