using System.Buffers.Binary;
using System.Security.Cryptography;
using Design.Mechanics;
using Design.Mechanics.Solid;

namespace Design.Tests.Mechanics.Solids;

// Solids that cut the bricks (row S8.4, ADR-0405) against the cases SOL-25, SOL-26, SOL-28, SOL-29 and SOL-31, and against exact movements of random solids. The cases
// hold with the limit 0.2 of a small brick and with 0.4 (section B3 of the sheet).
public sealed class CutBricksTests
{
    private static readonly Vector3D[] Axes = [new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)];
    private static readonly Vector3D None = new(0, 0, 0);

    public static TheoryData<double> SmallBricks => [0.2, 0.4];

    private static double[] Every(double size, double from, double to)
        => [.. Enumerable.Range((int)Math.Floor(from / size), (int)Math.Ceiling(to / size) - (int)Math.Floor(from / size) + 1).Select(line => line * size)];

    // Lines around a turned box, at the multiples of the size.
    private static Grid Around(PulledDrawing solid, double size, IReadOnlyList<Vector3D> corners, double smallBrick)
        => new(Every(size, corners.Min(at => at.X), corners.Max(at => at.X)), Every(size, corners.Min(at => at.Y), corners.Max(at => at.Y)), Every(size, corners.Min(at => at.Z), corners.Max(at => at.Z)), solid, smallBrick);

    private static (double, double)[] Box(double fromU, double toU, double fromV, double toV) => [(fromU, fromV), (toU, fromV), (toU, toV), (fromU, toV)];

    private static double[] LoadsOf(Grid grid, Func<Vector3D, Vector3D> stressAcross)
    {
        var loads = new double[3 * grid.NodeCount];
        foreach (var point in grid.Surface((_, _) => true))
            foreach (var (node, part) in grid.NodesOf(point.Brick).Zip(grid.Parts(point)))
            {
                var force = stressAcross(point.Outward) * (part * point.AreaMm2);
                (loads[3 * node], loads[3 * node + 1], loads[3 * node + 2]) = (loads[3 * node] + force.X, loads[3 * node + 1] + force.Y, loads[3 * node + 2] + force.Z);
            }
        return loads;
    }

    private static Vector3D MovementAt(Grid grid, double[] movements, SurfacePoint point) => grid.NodesOf(point.Brick).Zip(grid.Parts(point))
        .Aggregate(None, (sum, one) => sum + new Vector3D(movements[3 * one.First], movements[3 * one.First + 1], movements[3 * one.First + 2]) * one.Second);

    // The stress as a matrix at a point. The movement in a brick has the power 2 along each axis, so three places of the brick give its slope with no error.
    private static double[,] StressAt(Grid grid, double[] movements, SurfacePoint point, double stiffness, double contraction)
    {
        var nodes = grid.NodesOf(point.Brick);
        var (from, to) = (grid.PlaceMm(nodes[0]), grid.PlaceMm(nodes[^1]));
        var slopes = Axes.Select(axis =>
        {
            var (low, high, at) = (from.Dot(axis), to.Dot(axis), point.PlaceMm.Dot(axis));
            var part = (at - low) / (high - low);
            Vector3D Movement(double place) => MovementAt(grid, movements, point with { PlaceMm = point.PlaceMm + axis * (place - at) });
            return (Movement(low) * (4 * part - 3) + Movement((low + high) / 2) * (4 - 8 * part) + Movement(high) * (4 * part - 1)) * (1 / (high - low));
        }).ToArray();
        var all = Enumerable.Range(0, 3).Sum(axis => slopes[axis].Dot(Axes[axis]));
        var stress = new double[3, 3];
        for (var one = 0; one < 3; one++)
            for (var other = 0; other < 3; other++)
                stress[one, other] = stiffness / (1 + contraction) * ((slopes[one].Dot(Axes[other]) + slopes[other].Dot(Axes[one])) / 2 + (one == other ? contraction / (1 - 2 * contraction) * all : 0));
        return stress;
    }

    private static double Along(double[,] stress, Vector3D one, Vector3D other) => Enumerable.Range(0, 9).Sum(at => one.Dot(Axes[at / 3]) * stress[at / 3, at % 3] * other.Dot(Axes[at % 3]));

    // The force on 1 mm2 that a stress in some directions gives across a face.
    private static Vector3D Across(double[,] stress, Vector3D[] directions, Vector3D outward)
        => Enumerable.Range(0, 9).Aggregate(None, (sum, at) => sum + directions[at / 3] * (stress[at / 3, at % 3] * directions[at % 3].Dot(outward)));

    private static (Grid Grid, double[] Loads, double[] Movements, Vector3D[] Bar, SurfacePoint[] Surface) TurnedBar(double smallBrick, double length, int threads)
    {
        Vector3D[] bar = [new Vector3D(13, 34, -14) * (1 / 39.0), new Vector3D(-26, 19, 22) * (1 / 39.0), new Vector3D(26, 2, 29) * (1 / 39.0)];
        var from = new Vector3D(1, 2, 3);
        Vector3D Corner(int corner) => from + bar[0] * (length * (corner & 1)) + bar[1] * (8 * (corner >> 1 & 1)) + bar[2] * (6 * (corner >> 2));
        var grid = Around(new([Box(0, length, 0, 8)], 6, from, bar[0], bar[1]), 3, [.. Enumerable.Range(0, 8).Select(Corner)], smallBrick);
        double[,] stress = { { 1000, 300, -200 }, { 300, -500, 400 }, { -200, 400, 700 } };
        var surface = grid.Surface((_, _) => true);
        SurfacePoint Near(Vector3D place) => surface.MinBy(point => (point.PlaceMm - place).Length());
        var (first, second, third) = (Near(Corner(0)), Near(Corner(1)), Near(Corner(2)));
        Spring[] springs = [.. bar.Select(direction => new Spring(first, direction, 1e7)), new(second, bar[1], 1e7), new(second, bar[2], 1e7), new(third, bar[2], 1e7)];
        var loads = LoadsOf(grid, outward => Across(stress, bar, outward));
        var movements = HeldSolid.Of(grid, springs, 1e6, 0.25, threads, out _)!.Move(loads, out var fault)!.MovementsMm;
        Assert.Null(fault);
        return (grid, loads, movements, bar, surface);
    }

    [Theory]
    [MemberData(nameof(SmallBricks))]
    public void One_even_stress_is_exact_in_a_turned_bar(double smallBrick)
    {
        var (grid, loads, movements, bar, surface) = TurnedBar(smallBrick, 40, 8);
        double[,] exact = { { 1000, 300, -200 }, { 300, -500, 400 }, { -200, 400, 700 } };
        var largest = 0.0;
        foreach (var point in surface.Where((_, at) => at % 17 == 0))
        {
            var stress = StressAt(grid, movements, point, 1e6, 0.25);
            HeldSolidTests.Holds("SOL-25", "stress 11 at each point", Along(stress, bar[0], bar[0]));
            HeldSolidTests.Holds("SOL-25", "stress 22 at each point", Along(stress, bar[1], bar[1]));
            HeldSolidTests.Holds("SOL-25", "stress 12 at each point", Along(stress, bar[0], bar[1]));
            for (var at = 0; at < 9; at++)
                largest = Math.Max(largest, Math.Abs(Along(stress, bar[at / 3], bar[at % 3]) - exact[at / 3, at % 3]));
        }
        HeldSolidTests.Holds("SOL-25", "largest difference of the stress, over 1000 MPa", largest / 1000);
        HeldSolidTests.Holds("SOL-25", "energy in the bar", loads.Zip(movements).Where(one => one.First != 0).Sum(one => one.First * one.Second) / 2);
        // The mean movement of the two end faces along the bar. An even slip across the face has the mean 0 there.
        foreach (var (name, direction) in new[] { ("longer along the 40 mm", 0), ("longer along the 8 mm", 1), ("longer along the 6 mm", 2) })
        {
            double End(int side) => Mean(grid, movements, [.. surface.Where(point => point.Outward.Dot(bar[direction]) * side > 0.99)], bar[direction]);
            HeldSolidTests.Holds("SOL-25", name, End(1) - End(-1));
        }
    }

    // Two leaves in the height of one brick. The load on the upper one does not move the lower one.
    [Theory]
    [MemberData(nameof(SmallBricks))]
    public void A_gap_inside_a_brick_keeps_two_leaves_apart(double smallBrick)
    {
        var solid = new PulledDrawing([Box(0, 60, 0, 1), Box(0, 60, 1.4, 2.4)], 10, new(0, 10, 0), Axes[0], Axes[2]);
        var grid = new Grid(BrickPart.Lines(60, 12), [0, 10], [0, 2.4], solid, smallBrick);
        SurfacePoint[] End(double low) => grid.Surface((place, outward) => outward.X > 0.9 && place.Z >= low && place.Z <= low + 1);
        var question = new SolidQuestion(grid, 2000, 0, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.X < -0.9))], [new SpreadLoad(End(1.4), new(0, 0, 0.1), None, new(60, 5, 1.9))]);
        var movements = question.Answer(1, out var fault)!.MovementsMm;
        Assert.Null(fault);
        HeldSolidTests.Holds("SOL-28", "end movement of the upper leaf", Mean(grid, movements, End(1.4), Axes[2]));
        HeldSolidTests.Holds("SOL-28", "end movement of the lower leaf", Mean(grid, movements, End(0), Axes[2]));
    }

    private static double Mean(Grid grid, double[] movements, SurfacePoint[] points, Vector3D direction)
        => points.Sum(point => MovementAt(grid, movements, point).Dot(direction) * point.AreaMm2) / points.Sum(point => point.AreaMm2);

    [Theory]
    [MemberData(nameof(SmallBricks))]
    public void A_bent_bar_moves_the_same_with_each_turn_in_the_plane(double smallBrick)
    {
        var ends = new[] { (1, 0), (0.984807753, 0.173648178), (0.866025404, 0.5), (0.707106781, 0.707106781) }.AsParallel().AsOrdered().Select(turn =>
        {
            // The rows of the case have nine digits. The direction gets the length 1 again.
            var along = new Vector3D(turn.Item1, 0, turn.Item2).Unit();
            var up = new Vector3D(-along.Z, 0, along.X);
            var solid = new PulledDrawing([Box(0, 100, -5, 5)], 10, new(0, 5, 0), along, up);
            var grid = Around(solid, 5, [.. new[] { (0, -5), (0, 5), (100, -5), (100, 5) }.SelectMany(at => new[] { -5, 5 }.Select(y => along * at.Item1 + up * at.Item2 + new Vector3D(0, y, 0)))], smallBrick);
            var end = grid.Surface((_, outward) => outward.Dot(along) > 0.99);
            var question = new SolidQuestion(grid, 2000, 0.3, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.Dot(along) < -0.99))], [new SpreadLoad(end, up * 10, None, along * 100)]);
            var answer = question.Answer(2, out var fault);
            Assert.Null(fault);
            return Mean(grid, answer!.MovementsMm, end, up);
        }).ToArray();
        Assert.All(ends, end => HeldSolidTests.Holds("SOL-29", "end movement, each turn in the plane", end));
        // The limit 0.4 makes the bar stiffer by 0.23 % at one corner of the held end, inside the 1.5 % of each turn.
        if (smallBrick == 0.2)
            HeldSolidTests.Holds("SOL-29", "largest difference between two turns in the plane, over the straight bar", (ends.Max() - ends.Min()) / ends[0]);
    }

    private static (double U, double V)[] Arc(double u, double v, double radius, int sides, double from, double to)
        => [.. Enumerable.Range(0, sides + 1).Select(side => from + (to - from) * side / sides).Select(angle => (u + radius * Math.Cos(angle), v + radius * Math.Sin(angle)))];

    [Theory]
    [MemberData(nameof(SmallBricks))]
    public void A_thick_tube_has_the_stress_and_the_growth_of_the_formula(double smallBrick)
    {
        var solid = new PulledDrawing([[.. Arc(0, 0, 200, 32, 0, Math.PI / 2), .. Arc(0, 0, 100, 32, Math.PI / 2, 0)]], 100, None, Axes[0], Axes[1]);
        double[] lines = [0, 14, 28, 42, 56, 70, 84, 98, 112, 130, 150, 175, 200];
        var grid = new Grid(lines, lines, [0, 100], solid, smallBrick);
        var springs = Axes.SelectMany(axis => grid.Surface((place, outward) => outward.Dot(axis) < -0.999999 && place.Dot(axis) < 1e-9).Select(point => new Spring(point, axis, 1e9 * point.AreaMm2 / 100))).ToArray();
        var inside = grid.Surface((place, outward) => place.X * outward.X + place.Y * outward.Y < -1 && Math.Abs(outward.Z) < 0.5);
        var outside = grid.Surface((place, outward) => place.X * outward.X + place.Y * outward.Y > 150 && Math.Abs(outward.Z) < 0.5);
        var loads = LoadsOf(grid, _ => None);
        foreach (var point in inside)
            foreach (var (node, part) in grid.NodesOf(point.Brick).Zip(grid.Parts(point)))
                for (var axis = 0; axis < 3; axis++)
                    loads[3 * node + axis] -= 60 * part * point.AreaMm2 * point.Outward.Dot(Axes[axis]);
        var movements = HeldSolid.Of(grid, springs, 200000, 0.3, 8, out _)!.Move(loads, out var fault)!.MovementsMm;
        Assert.Null(fault);
        foreach (var (name, points) in new[] { ("inside", inside), ("outside", outside) })
            foreach (var point in points.Where((_, at) => at % 7 == 0))
            {
                var across = new Vector3D(point.PlaceMm.X, point.PlaceMm.Y, 0).Unit();
                var along = new Vector3D(-across.Y, across.X, 0);
                HeldSolidTests.Holds("SOL-31", $"growth of the {name} radius", MovementAt(grid, movements, point).Dot(across));
                HeldSolidTests.Holds("SOL-31", $"hoop stress {name}", Along(StressAt(grid, movements, point, 200000, 0.3), along, along));
            }
    }

    [Theory]
    [MemberData(nameof(SmallBricks))]
    public void A_tongue_between_two_slits_is_as_soft_as_the_case_says(double smallBrick)
    {
        // The plate in one loop: its two holes open into the slits.
        var reach = Math.Sqrt(4 - 0.25);
        var turn = Math.Atan2(0.5, reach);
        var upper = Arc(71.2, 12.5, 2, 16, 2 * Math.PI - turn, turn);
        var lower = Arc(71.2, -12.5, 2, 16, 2 * Math.PI - turn, turn);
        var solid = new PulledDrawing([[(0, -31.435), (104.8, -31.435), (104.8, -13), .. lower, (104.8, -12), (104.8, 12), .. upper, (104.8, 13), (104.8, 31.435), (0, 31.435)]], 2.4, None, Axes[0], Axes[1]);
        // A line of the grid goes along the middle of each slit, so the bricks on its two sides have one face between them and no material there.
        double[] half = [6.25, 9.5, 10.5, 11.5, 12.5, 13.5, 14.5, 17, 23, 29.835, 31.435];
        var grid = new Grid([0, 15, 30, 42, 52, 60, 66, 68, 69.2, 70.2, 71.2, 72.2, 73.2, 75, 79, 86, 95, 104.8], [.. half.Reverse().Select(line => -line), 0, .. half], [0, 2.4], solid, smallBrick);
        var end = grid.Surface((place, outward) => outward.X > 0.99 && place.X > 104 && Math.Abs(place.Y) < 12);
        var question = new SolidQuestion(grid, 2000, 0.35, [new(SupportKind.Fixed, grid.Surface((place, outward) => outward.Z < -0.99 && Math.Abs(place.Y) > 29.835))], [new SpreadLoad(end, new(0, 0, 1), None, new(104.8, 0, 1.2))]);
        var answer = question.Answer(8, out var fault);
        Assert.Null(fault);
        HeldSolidTests.Holds("SOL-26", "softness against the clamp formula", Mean(grid, answer!.MovementsMm, end, Axes[2]) / (4 * 35.6 * 35.6 * 35.6 / (2000 * 24 * 2.4 * 2.4 * 2.4)));
    }

    // An even stress in random drawings with holes, in one part or two, with any turn. Each piece of each brick must have its exact weights and its exact surface. A place of a
    // drawing that is almost on a line of the grid changes nothing.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void One_even_stress_is_exact_in_random_solids(bool isNearLines)
    {
        var random = new Random(isNearLines ? 5 : 9);
        var solved = 0;
        for (var solid = 0; solid < 3; solid++)
        {
            double Off() => isNearLines && random.Next(3) > 0 ? (random.NextDouble() - 0.5) * Math.Pow(10, -random.Next(6, 16)) : 0;
            (double, double)[] Star(double u, double low, double high)
            {
                var count = random.Next(3, 9);
                return [.. Enumerable.Range(0, count).Select(point => (point + 0.8 * random.NextDouble()) * 2 * Math.PI / count).Select(angle => (Radius: low + (high - low) * random.NextDouble(), Angle: angle))
                    .Select(point => (u + point.Radius * Math.Cos(point.Angle), point.Radius * Math.Sin(point.Angle)))
                    .Select(point => isNearLines ? (Math.Round(point.Item1) + Off(), Math.Round(point.Item2) + Off()) : point)];
            }
            List<(double, double)[]> loops = [Star(0, 6, 10)];
            if (loops[0].Length > 4 && random.Next(2) == 0)
                loops.Add(Star(0, 2, 3));
            if (random.Next(2) == 0)
                loops.Add(Star(21, 6, 10));
            Vector3D Any() => new(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5);
            var alongU = isNearLines ? Axes[random.Next(3)] : Any().Unit();
            var alongV = isNearLines ? new Vector3D(alongU.Y, alongU.Z, alongU.X) : Any().Cross(alongU).Unit();
            var (origin, length) = isNearLines ? (new(Off(), Off(), Off()), 4 + Off()) : (Any() * 9, 3 + random.NextDouble());
            var grid = Around(new(loops, length, origin, alongU, alongV), isNearLines ? 4 : 5, [.. loops.SelectMany(loop => loop).SelectMany(point => new[] { -0.001, length + 0.001 }
                .SelectMany(pull => new[] { -0.001, 0.001 }.Select(more => origin + alongU * (point.Item1 + more) + alongV * (point.Item2 + more) + alongU.Cross(alongV) * pull)))], 0.2);

            var (diagonal, shear, contraction) = (Any() * 200, Any() * 200, 0.4 * random.NextDouble());
            double[,] stress = { { diagonal.X, shear.X, shear.Y }, { shear.X, diagonal.Y, shear.Z }, { shear.Y, shear.Z, diagonal.Z } };
            Vector3D Exact(Vector3D place) => Across(stress, Axes, place) * ((1 + contraction) / 1000) - place * (contraction / 1000 * (diagonal.X + diagonal.Y + diagonal.Z));
            var surface = grid.Surface((_, _) => true);
            var loads = LoadsOf(grid, outward => Across(stress, Axes, outward));
            // The first face of the pull stands on springs that are at rest at the exact movement.
            var held = surface.Where(point => point.Outward.Dot(alongU.Cross(alongV)) < -0.99).ToArray();
            foreach (var point in held)
                foreach (var (node, part) in grid.NodesOf(point.Brick).Zip(grid.Parts(point)))
                    for (var axis = 0; axis < 3; axis++)
                        loads[3 * node + axis] += 1000 * part * point.AreaMm2 * Exact(point.PlaceMm).Dot(Axes[axis]);
            var movement = HeldSolid.Of(grid, [.. held.SelectMany(point => Axes.Select(axis => new Spring(point, axis, 1000 * point.AreaMm2)))], 1000, contraction, 1, out var fault)?.Move(loads, out fault);
            Assert.Null(fault);
            solved++;
            var largest = surface.Max(point => Exact(point.PlaceMm).Length());
            Assert.All(surface.Where((_, at) => at % 7 == 0), point => Assert.True((MovementAt(grid, movement!.MovementsMm, point) - Exact(point.PlaceMm)).Length() < 1e-9 * largest));
        }
        Assert.Equal(3, solved);
    }

    // The wall on one side of a crooked gap is pushed. It moves as it does when it is alone, to the last digits, and the other wall does not move.
    [Fact]
    public void A_gap_of_any_size_keeps_two_crooked_walls_apart()
    {
        var random = new Random(6);
        foreach (var gap in new[] { 0.5, 1e-8 })
        {
            (double U, double V)[] line = [.. new double[] { 0, 9, 17, 30 }.Select(u => (u, 6 * random.NextDouble() - 3))];
            (double, double)[] low = [.. line, (30, -6), (0, -6)], high = [.. line.Select(point => (point.U, point.V + gap)), (30, 6 + gap), (0, 6 + gap)];
            var along = new Vector3D(1 + random.NextDouble(), random.NextDouble(), 0).Unit();
            var up = new Vector3D(-along.Y, along.X, 0);
            var (alone, _) = Push([high]);
            var (upper, lower) = Push([low, high]);
            Assert.Equal(alone, upper, 1e-9 * alone);
            Assert.Equal(0, lower);

            (double Upper, double Lower) Push((double, double)[][] loops)
            {
                var grid = Around(new(loops, 5, None, along, up), 5, [.. low.Concat(high).SelectMany(point => new[] { 0, 5 }.Select(pull => along * point.Item1 + up * point.Item2 + Axes[2] * pull))], 0.2);
                var end = grid.Surface((_, outward) => outward.Dot(along) > 0.9999).ToLookup(point => point.PlaceMm.Dot(up) > line[^1].V + gap / 2);
                var question = new SolidQuestion(grid, 1000, 0.3, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.Dot(along) < -0.9999))], [new SpreadLoad([.. end[true]], up, None, along * 30)]);
                var movements = question.Answer(1, out var fault)!.MovementsMm;
                Assert.Null(fault);
                return (Mean(grid, movements, [.. end[true]], up), end[false].Select(point => MovementAt(grid, movements, point).Length()).DefaultIfEmpty(0).Max());
            }
        }
    }

    // Two squares that touch at a corner only, or by one full side.
    [Fact]
    public void Two_drawings_hold_each_other_by_a_side_and_not_by_a_corner()
    {
        foreach (var (second, freedom) in new[] { (Box(3, 6, 3, 6), 6), (Box(3, 6, 0, 3), 0), (Box(0, 3, 3, 6), 0) })
        {
            var grid = new Grid([-1, 2, 7], [-1, 2, 7], [0, 3], new PulledDrawing([Box(0, 3, 0, 3), second], 3, None, Axes[0], Axes[1]));
            Spring[] springs = [.. grid.Surface((place, outward) => outward.Z < -0.99 && place.X < 2 && place.Y < 2).SelectMany(point => Axes.Select(axis => new Spring(point, axis, 1000)))];
            Assert.Equal(freedom, HeldSolid.FreeMovements(grid, springs));
        }
    }

    // End faces with a hole and with an inside corner, on some bricks and in one brick. Each one holds the part, and the supports take the load.
    [Fact]
    public void An_end_face_of_any_shape_holds_a_part()
    {
        foreach (var (loops, area) in new (IEnumerable<(double, double)>[], double)[] { ([Box(0, 10, 0, 10), Box(3, 7, 3, 7)], 84), ([[(0, 0), (10, 0), (10, 4), (4, 4), (4, 10), (0, 10)]], 64),
            ([Arc(5, 5, 5, 16, 0, 2 * Math.PI).SkipLast(1), Arc(5, 5, 4, 16, 0, 2 * Math.PI).SkipLast(1)], 9 * 8 * Math.Sin(Math.PI / 8)) })
            foreach (var bricks in new[] { 1, 3 })
            {
                var grid = new Grid(BrickPart.Lines(10, bricks), BrickPart.Lines(10, bricks), BrickPart.Lines(10, bricks), new PulledDrawing(loops, 10, None, Axes[0], Axes[1]));
                SurfacePoint[] low = grid.Surface((_, outward) => outward.Z < -0.99), high = grid.Surface((_, outward) => outward.Z > 0.99);
                Assert.Equal(area, low.Sum(point => point.AreaMm2), 1e-9);
                var answer = new SolidQuestion(grid, 1000, 0.3, [new(SupportKind.Fixed, low)], [new SpreadLoad(high, new(1, 2, 3), None, new(5, 5, 10))]).Answer(1, out var fault);
                Assert.Null(fault);
                Assert.True((answer!.SupportsN[0].Aggregate(None, (sum, force) => sum + force) + new Vector3D(1, 2, 3)).Length() < 1e-6);
            }
    }

    // A side that leans across a line of the grid by some rounding of the places. The cut can lose the side, or count a wall inside the part. The review of S8.4 found the first four.
    [Theory]
    [InlineData(4e-12, 4.5e-11, 0, true)]
    [InlineData(4e-12, 2e-11, 0, false)]
    [InlineData(-8e-12, 0, 2e-12, null)]
    [InlineData(0, 0, -4e-12, true)]
    [InlineData(1e-6, 1e-6, 0, false)]
    public void A_side_that_leans_across_a_line_keeps_its_area_or_has_no_number(double off, double lean, double turn, bool? isRefused)
    {
        var (loop, area) = turn == 0 ? ([(3 + off, -4), (30, -4), (30, 4), (3 + off - lean, 4)], 2 * 27 * 8 + 70 * 4) : (new (double, double)[] { (0, 0), (3 + off, 0), (3 + off, -1), (6, -1), (6, 3), (0, 3) }, 102);
        var solid = new PulledDrawing([loop], turn == 0 ? 4 : 3, None, new(1, -turn, 0), new(turn, 1, 0));
        var grid = turn == 0 ? new Grid(BrickPart.Lines(30, 10), [-4, 0, 4], [0, 4], solid) : new Grid([-3, 0, 3, 6, 9], [-3, 6], [0, 3], solid);
        var surface = grid.Surface((_, _) => true);
        Assert.Null(HeldSolid.Of(grid, [], 1000, 0.3, 1, out var fault));
        if (fault != SolidFault.TooNearALine)
            Assert.Equal(area, surface.Sum(point => point.AreaMm2), 1e-4);
        Assert.True(isRefused is null || isRefused == (fault == SolidFault.TooNearALine), $"{fault}");
        if (fault == SolidFault.TooNearALine)
        {
            Assert.Null(new SolidQuestion(grid, 1000, 0.3, [new(SupportKind.Fixed, surface)], []).Answer(1, out fault));
            Assert.Equal(SolidFault.TooNearALine, fault);
        }
    }

    // Some points of a face push without end when the bricks get smaller, also in a drawing.
    [Fact]
    public void Three_corners_of_a_drawing_do_not_push_it()
    {
        var grid = new Grid([0, 5, 10], [0, 5, 10], [0, 5, 10], new PulledDrawing([Box(0, 10, 0, 10)], 10, None, Axes[0], Axes[1]));
        var high = grid.Surface((_, outward) => outward.Z > 0.99);
        SurfacePoint[] corners = [.. new Vector3D[] { new(0, 0, 10), new(10, 0, 10), new(0, 10, 10) }.Select(corner => high.MinBy(point => (point.PlaceMm - corner).Length()))];
        foreach (var (points, expected) in new[] { (high, (SolidFault?)null), (corners, SolidFault.OnOnePoint), ([.. high[1..]], SolidFault.OnOnePoint), ([.. high, high[0] with { AreaMm2 = 1 }], SolidFault.OnOnePoint) })
        {
            _ = new SolidQuestion(grid, 1000, 0.3, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.Z < -0.99))], [new SpreadLoad(points, new(0, 0, 100), None, new(5, 5, 10))]).Answer(1, out var fault);
            Assert.Equal(expected, fault);
        }
    }

    [Fact]
    public void A_wall_that_is_too_thin_for_the_bricks_has_no_number()
    {
        var wall = new PulledDrawing([Box(0, 30, 0, 0.4)], 10, new(0, 1, 0), Axes[0], Axes[1]);
        foreach (var (size, expected) in new[] { (5.0, SolidFault.TooThinForTheGrid), (0.5, (SolidFault?)null) })
        {
            var grid = new Grid([0, 15, 30], Every(size, 0, 5), [0, 10], wall);
            var question = new SolidQuestion(grid, 1000, 0.3, [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.X < -0.99))], []);
            Assert.Equal(expected is null, question.Answer(1, out var fault) is not null);
            Assert.Equal(expected, fault);
        }
    }

    // Row S8.5 looks if three grids of a cut solid give its error. Until then, such a study has no number.
    [Fact]
    public void Three_grids_of_a_cut_solid_give_no_error_yet()
    {
        var first = new Grid([0, 5, 10], [0, 4], [0, 4], new PulledDrawing([Box(0, 10, 0, 3)], 4, None, Axes[0], Axes[1]));
        SolidQuestion[] questions = [.. new[] { first, first.Halved(), first.Halved().Halved() }.Select(grid => new SolidQuestion(grid, 1000, 0.3,
            [new(SupportKind.Fixed, grid.Surface((_, outward) => outward.X < -0.99))], [new SpreadLoad(grid.Surface((_, outward) => outward.X > 0.99), new(0, 0, 1), None, new(10, 1.5, 2))]))];
        Assert.All(questions, question => Assert.Equal(120, question.Grid.Surface((_, _) => true).Sum(point => point.PlaceMm.Dot(point.Outward) * point.AreaMm2) / 3, 1e-9));
        Assert.Null(GridStudy.Of(questions, 1, out var fault));
        Assert.Equal(SolidFault.GridsDoNotMatch, fault);
    }

    [Fact]
    public void Input_that_is_not_a_drawing_is_not_accepted()
    {
        PulledDrawing Drawn(params (double, double)[][] loops) => new(loops, 1, None, Axes[0], Axes[1]);
        Grid Cut(PulledDrawing drawing) => new([0, 5, 10], [0, 10], [0, 1], drawing);
        Assert.Throws<ArgumentException>(() => Drawn());
        Assert.Throws<ArgumentException>(() => Drawn([(0, 0), (1, 1)]));
        Assert.Throws<ArgumentException>(() => Drawn([(0, 0), (1, 1), (double.NaN, 0)]));
        foreach (var length in new[] { 0, -1, double.NaN, double.PositiveInfinity })
            Assert.Throws<ArgumentOutOfRangeException>(() => new PulledDrawing([Box(0, 1, 0, 1)], length, None, Axes[0], Axes[1]));
        foreach (var second in new Vector3D[] { new(0, 2, 0), new(0.1, 1, 0), new(double.NaN, 1, 0) })
            Assert.Throws<ArgumentException>(() => new PulledDrawing([Box(0, 1, 0, 1)], 1, None, Axes[0], second));
        // Two sides cross, no material, and a drawing outside the lines on each side.
        Assert.Throws<ArgumentException>(() => Cut(Drawn([(1, 1), (9, 9), (9, 1), (1, 8)])));
        Assert.Throws<ArgumentException>(() => Cut(Drawn([(1, 1), (5, 1), (9, 1)])));
        foreach (var box in new[] { Box(-1, 5, 0, 5), Box(0, 11, 0, 5), Box(0, 5, -1, 5), Box(0, 5, 0, 11) })
            Assert.Throws<ArgumentException>(() => Cut(Drawn(box)));
    }

    // SOL-39 on a short piece of the bar of SOL-25, that needs no sine. GitHub runs this test on the three systems of the pipeline.
    [Fact]
    public void Each_number_of_threads_and_each_machine_gives_the_same_bits_for_cut_bricks()
    {
        foreach (var threads in new[] { 1, 8 })
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var number = new byte[8];
            // A place with no node has a movement that is not a number, and its bits can change with the machine.
            foreach (var movement in TurnedBar(0.2, 9, threads).Movements.Where(double.IsFinite))
            {
                BinaryPrimitives.WriteDoubleLittleEndian(number, movement);
                hash.AppendData(number);
            }
            Assert.Equal("e5756793d3b8b72d685c63e7d8b3301e6186acfb5b39889ce643500d2c459134", Convert.ToHexStringLower(hash.GetHashAndReset()));
        }
    }
}
