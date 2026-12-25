using System.Buffers.Binary;
using System.Security.Cryptography;
using Design.Mechanics;
using Design.Mechanics.Solid;

namespace Design.Tests.Mechanics.Solids;

// The supports, the loads and the reasons of row S8.2, against the cases SOL-33 and SOL-34, exact movements and the balance of a stiff plate.
public sealed class SolidQuestionTests
{
    private static readonly Vector3D None = new(0, 0, 0);

    private static SurfacePoint[] Face(Grid grid, Vector3D direction) => grid.Surface((_, outward) => outward == direction);

    private static SolidFault? FaultOf(SolidQuestion question)
    {
        var answer = question.Answer(1, out var fault);
        Assert.Equal(answer is null, fault is not null);
        return fault;
    }

    private static Grid Cube() => new(BrickPart.Lines(20, 2), BrickPart.Lines(20, 2), BrickPart.Lines(20, 2));

    private static SolidQuestion CubeQuestion(params SolidSupport[] supports)
    {
        var grid = Cube();
        return new(grid, 2000, 0.3, supports, [new SpreadLoad(Face(grid, new(0, 0, 1)), new(10, 0, 0), None, new(10, 10, 20))]);
    }

    [Fact]
    public void A_cube_that_is_held_nowhere_or_too_little_is_refused()
    {
        var ends = new[] { new Vector3D(0, 0, 0), new Vector3D(20, 0, 0) };
        foreach (var (answer, count) in new[] { ("cube with no support", 0), ("cube held at one corner point", 1), ("cube held at the two ends of one edge", 2) })
        {
            Assert.Equal("refused", HeldSolidTests.Answer("SOL-34", answer).GetProperty("verdict").GetString());
            var points = Cube().Surface((_, _) => true).Where(point => ends.Take(count).Contains(point.PlaceMm)).ToArray();
            Assert.Equal(count == 0 ? SolidFault.NotHeld : SolidFault.CanStillMove, FaultOf(count == 0 ? CubeQuestion() : CubeQuestion(new SolidSupport(SupportKind.Fixed, points))));
        }
        Assert.Null(FaultOf(CubeQuestion(new SolidSupport(SupportKind.Fixed, Face(Cube(), new(0, 0, -1))))));

        // A part that is only laid on a face can slide.
        Assert.Equal(SolidFault.CanStillMove, FaultOf(CubeQuestion(new SolidSupport(SupportKind.Laid, Face(Cube(), new(0, 0, -1))))));
    }

    // The plate of SOL-33, held in the three directions on its face x = 0.
    [Fact]
    public void The_edge_of_a_held_face_and_a_force_on_one_point_have_no_stress()
    {
        foreach (var answer in new[] { "largest stress at the edge of a face that is held in the three directions", "largest stress under a force on one point" })
            Assert.Equal("not-verified", HeldSolidTests.Answer("SOL-33", answer).GetProperty("verdict").GetString());

        var grid = new Grid(BrickPart.Lines(100, 8), BrickPart.Lines(100, 8), [0, 10], (i, j, _) => i < 4 || j < 4);
        var held = Face(grid, new(-1, 0, 0));
        var end = grid.Surface((place, outward) => outward.X == 1 && place.X == 100);
        SolidQuestion Question(IReadOnlyList<SurfacePoint> pushed, SupportKind kind = SupportKind.Fixed)
            => new(grid, 2000, 0.3, [new(kind, held)], [new SpreadLoad(pushed, new(500, 0, 0), None, new(100, 25, 5))]);

        Assert.Null(FaultOf(Question(end)));
        foreach (var point in grid.Surface((_, _) => true))
            Assert.Equal(point.Brick % 8 < 2, Question(end).StressFault(point.Brick) == SolidFault.BesideASupport);
        Assert.Equal(SolidFault.BesideASupport, Question(end, SupportKind.Laid).StressFault(held[0].Brick));
        Assert.Null(Question(end).StressFault(end[0].Brick));

        // One point, the same point of two bricks, and a line.
        Assert.Equal(SolidFault.OnOnePoint, FaultOf(Question([end[4]])));
        Assert.Equal(SolidFault.OnOnePoint, FaultOf(Question([.. end.Where(point => point.PlaceMm == new Vector3D(100, 12.5, 0))])));
        Assert.Equal(SolidFault.OnOnePoint, FaultOf(Question([.. end.Where(point => point.PlaceMm.Z == 0)])));
        Assert.Equal(SolidFault.OnOnePoint, FaultOf(Question([])));

        // Three separate points and two edges, on the grid and on one brick. Two whole faces are a place.
        var cube = CubeQuestion(new SolidSupport(SupportKind.Fixed, Face(Cube(), new(0, 0, -1))));
        var single = new Grid([0, 20], [0, 20], [0, 20]);
        foreach (var question in new[] { cube, cube with { Grid = single, Supports = [new(SupportKind.Fixed, Face(single, new(0, 0, -1)))] } })
        {
            SolidFault? Pushed(Func<Vector3D, bool> isThere) => FaultOf(question with { Loads = [new SpreadLoad([.. Face(question.Grid, new(0, 0, 1)).Where(point => isThere(point.PlaceMm))], new(0, 0, -300), None, new(10, 10, 20))] });
            Assert.Equal(SolidFault.OnOnePoint, Pushed(place => place.X % 20 == 0 && place.Y % 20 == 0 && place.X + place.Y < 40));
            Assert.Equal(SolidFault.OnOnePoint, Pushed(place => place.X == 0 || place.Y == 0));
            Assert.Equal(SolidFault.OnOnePoint, Pushed(place => place.X % 20 == 0));
            Assert.Null(Pushed(_ => true));
            Assert.Null(FaultOf(question with { Loads = [new PressureLoad([.. Face(question.Grid, new(0, 0, 1)), .. Face(question.Grid, new(1, 0, 0)), .. Face(question.Grid, new(-1, 0, 0))], [.. Enumerable.Repeat(1.0, 27 * question.Loads[0].Points.Count / 9 / (question.Grid == single ? 4 : 1))])] }));
        }
        Assert.Equal(SolidFault.OnOnePoint, FaultOf(Question(end) with { Loads = [new PressureLoad([end[4]], [1])] }));
        Assert.Equal(SolidFault.OnOnePoint, FaultOf(Question(end) with { Supports = [new(SupportKind.Fixed, held), new(SupportKind.Laid, [end[4]])] }));
    }

    [Fact]
    public void The_two_ends_of_a_brick_are_two_places_and_a_thin_strip_is_a_line()
    {
        var bar = new Grid([0, 20], [0, 2], [0, 2]);
        SurfacePoint[] ends = [.. Face(bar, new(1, 0, 0)), .. Face(bar, new(-1, 0, 0))];
        Assert.Null(FaultOf(new(bar, 2000, 0.3, [new(SupportKind.Fixed, Face(bar, new(0, 0, -1)))], [new PressureLoad(ends, [.. ends.Select(_ => 1.0)])])));

        var plate = new Grid([0, 20], [0, 0.01, 20], [0, 5]);
        var strip = plate.Surface((place, outward) => outward.Z == 1 && place.Y < 0.01);
        Assert.Equal(SolidFault.OnOnePoint, FaultOf(new(plate, 2000, 0.3, [new(SupportKind.Fixed, Face(plate, new(0, 0, -1)))], [new SpreadLoad(strip, new(0, 0, -1), None, new(10, 0, 5))])));
    }

    [Fact]
    public void A_thin_plate_can_be_held_on_its_rim()
    {
        var plate = new Grid(BrickPart.Lines(20, 2), BrickPart.Lines(20, 2), [0, 2]);
        var (rim, top) = (plate.Surface((_, outward) => outward.Z == 0), Face(plate, new(0, 0, 1)));
        Assert.Null(FaultOf(new(plate, 2000, 0.3, [new(SupportKind.Fixed, rim)], [new PressureLoad(top, [.. top.Select(_ => 0.1)])])));
    }

    // The points of this pad are inside its brick face, thus none is on the edge of the pad.
    [Fact]
    public void The_bricks_beside_a_pad_have_no_stress()
    {
        var bar = new Grid(BrickPart.Lines(40, 4), [0, 10], [0, 10]);
        double[] places = [10 / 6.0, 5, 50 / 6.0];
        SurfacePoint[] pad = [.. places.SelectMany(x => places.Select(y => new SurfacePoint(1, new(10 + x, y, 0), new(0, 0, -1), 100 / 9.0)))];
        var question = new SolidQuestion(bar, 2000, 0.3, [new(SupportKind.Laid, pad)], []);
        Assert.Equal([true, true, true, false], Enumerable.Range(0, 4).Select(brick => question.StressFault(brick) == SolidFault.BesideASupport));
    }

    // With no side contraction, the bricks hold the exact answer. The springs of the held end move by 1/10000 of the smallest side of a brick, for a strain of 1.
    [Fact]
    public void A_moment_and_a_pressure_give_the_exact_movements_of_a_bar()
    {
        var grid = new Grid(BrickPart.Lines(20, 5), [0, 1, 3], [0, 2]);
        var (held, end) = (new SolidSupport(SupportKind.Fixed, Face(grid, new(-1, 0, 0))), Face(grid, new(1, 0, 0)));
        const double stiffness = 1000, length = 20, inertia = 3 * 2 * 2 * 2 / 12.0, give = 1e-4;

        // The force at 0.5 mm above the middle gives a moment of 3 N x 0.5 mm, and the typed moment adds 2.5 N mm in the same direction.
        var bent = new SolidQuestion(grid, stiffness, 0, [held], [new SpreadLoad(end, new(3, 0, 0), new(0, 2.5, 0), new(20, 1.5, 1.5))]).Answer(1, out _)!;
        var pressed = new SolidQuestion(grid, stiffness, 0, [held], [new PressureLoad(end, [.. end.Select(point => point.PlaceMm.Z * 0.1)])]).Answer(1, out _)!;
        // The pressure z / 10 is 0.1 MPa at the middle, and its moment about the middle is inertia / 10.
        foreach (var (answer, strain, bend) in new[] { (bent, 3 / 6.0 / stiffness, 4 / (stiffness * inertia)), (pressed, -0.1 / stiffness, -0.1 / stiffness) })
            for (var node = 0; node < grid.NodeCount; node++)
            {
                var (x, _, z) = grid.PlaceMm(node);
                Assert.Equal((strain + bend * (z - 1)) * (x + give), answer.MovementsMm[3 * node], 1e-10);
                Assert.Equal(0, answer.MovementsMm[3 * node + 1], 1e-10);
                Assert.Equal(-bend * x * (x / 2 + give), answer.MovementsMm[3 * node + 2], 1e-10);
            }
        Assert.True(length == grid.PlaceMm(grid.NodeCount - 1).X);
    }

    // The sums are made again here, about the corner of the part, from what the test typed.
    [Fact]
    public void The_supports_balance_any_force_and_any_moment()
    {
        var random = new Random(82);
        Vector3D Any() => new(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5);
        var grid = new Grid([0, 2, 7, 20], [0, 4, 9], [0, 3, 5], (i, j, _) => i != 1 || j == 0);
        var limit = HeldSolidTests.Answer("SOL-34", "error of the balance between supports and loads, when the program gives an answer").GetProperty("atMost").GetDouble();
        var held = new[] { new SolidSupport(SupportKind.Fixed, Face(grid, new(-1, 0, 0))), new SolidSupport(SupportKind.Fixed, grid.Surface((place, outward) => outward.Z == -1 && place.X > 7)) };
        for (var part = 0; part < 6; part++)
        {
            var (force, moment, place, patch) = (Any() * 10, Any() * 100, Any() * 50, Face(grid, new[] { new Vector3D(1, 0, 0), new(0, 1, 0), new(0, 0, 1) }[part % 3]));
            var answer = new SolidQuestion(grid, 2000, 0.3, held, [new SpreadLoad(patch, force, moment, place)]).Answer(2, out var fault);
            Assert.Null(fault);
            Assert.InRange(answer!.BalanceError, 0, limit);
            var (forces, moments) = (force, moment + place.Cross(force));
            foreach (var (support, its) in held.Zip(answer.SupportsN))
                foreach (var (point, share) in support.Points.Zip(its))
                    (forces, moments) = (forces + share, moments + point.PlaceMm.Cross(share));
            Assert.True(forces.Length() < limit * force.Length() && moments.Length() < limit * (moment.Length() + place.Length() * force.Length()), $"{part}: {forces} {moments}");
        }
    }

    // A stiff plate on pads of 1 x 1 mm, in the corner of two walls. A force of 0.01 N pushes it to each wall, thus the pads alone take the 10 N.
    private static SolidQuestion Plate(double x, double y, double force, params (double X, double Y)[] pads)
    {
        double[] lines = [0, 1, 10, 11, 20, 21];
        var grid = new Grid(lines, lines, [0, 6]);
        return new(grid, 2000, 0.3,
            [
                .. pads.Select(pad => new SolidSupport(SupportKind.Laid, grid.Surface((place, outward) => outward.Z == -1 && place.X == pad.X && place.Y == pad.Y))),
                new(SupportKind.Laid, Face(grid, new(-1, 0, 0))), new(SupportKind.Laid, Face(grid, new(0, -1, 0))),
            ],
            [
                new SpreadLoad(Face(grid, new(0, 0, 1)), new(0, 0, force), None, new(x, y, 6)),
                new SpreadLoad(Face(grid, new(1, 0, 0)), new(-0.01, 0, 0), None, new(21, 8, 3)), new SpreadLoad(Face(grid, new(0, 1, 0)), new(0, -0.01, 0), None, new(8, 21, 3)),
            ]);
    }

    private static double[] PushesOfPads(SolidQuestion question, int pads) => [.. Pushing(question).SupportsN.Take(pads).Select(forces => forces.Sum(force => force.Z))];

    private static SolidAnswer Pushing(SolidQuestion question)
    {
        var answer = question.Answer(1, out var fault);
        Assert.Null(fault);
        foreach (var (support, forces) in question.Supports.Zip(answer!.SupportsN).Where(pair => pair.First.Kind != SupportKind.Fixed))
            foreach (var (point, force) in support.Points.Zip(forces))
            {
                // A point pushes against the direction out of the part, and a point with no force is outside its support.
                Assert.True(force.Dot(point.Outward) <= 1e-7, $"a support pulls by {force}");
                var node = Enumerable.Range(0, question.Grid.NodeCount).FirstOrDefault(node => question.Grid.PlaceMm(node) == point.PlaceMm, -1);
                if (force == None && node >= 0)
                    Assert.True(new Vector3D(answer.MovementsMm[3 * node], answer.MovementsMm[3 * node + 1], answer.MovementsMm[3 * node + 2]).Dot(point.Outward) <= 1e-9);
            }
        return answer;
    }

    [Fact]
    public void A_plate_on_three_points_pushes_on_each_one_as_the_balance_says()
    {
        (double X, double Y)[] pads = [(0.5, 0.5), (20.5, 0.5), (10.5, 20.5)];
        var pushes = PushesOfPads(Plate(9, 7, -10, pads), 3);
        // The balance about the axis x through the first two pads, and then about the axis y.
        var third = 10 * (7 - 0.5) / 20;
        var second = (10 * (9 - 0.5) - third * 10) / 20;
        foreach (var (expected, push) in new[] { 10 - second - third, second, third }.Zip(pushes))
            Assert.Equal(expected, push, 0.25);

        // Outside the three points the plate falls over, and a force up lifts it.
        Assert.Equal(SolidFault.LiftsOff, FaultOf(Plate(1, 15, -10, pads)));
        Assert.Equal(SolidFault.LiftsOff, FaultOf(Plate(9, 7, 10, pads)));
    }

    // Four springs would pull at the fourth pad by 1.5 N. With pads that only push, the other three take the force as the balance says.
    [Fact]
    public void A_pad_that_would_pull_lets_the_plate_go()
    {
        var pushes = PushesOfPads(Plate(18.5, 18.5, -10, (20.5, 20.5), (20.5, 0.5), (0.5, 20.5), (0.5, 0.5)), 4);
        foreach (var (expected, push) in new[] { 8, 1.0, 1.0, 0 }.Zip(pushes))
            Assert.Equal(expected, push, 0.25);
        Assert.Equal(0, pushes[3]);
    }

    // A bar with one held end lies on a table. A force or a moment at the other end lifts a part of the face, presses it down, or bends it.
    [Fact]
    public void A_face_that_is_laid_down_lifts_only_where_it_must()
    {
        var random = new Random(83);
        var grid = new Grid(BrickPart.Lines(40, 6), [0, 6], [0, 5]);
        SolidSupport[] supports = [new(SupportKind.Laid, Face(grid, new(0, 0, -1))), new(SupportKind.Fixed, Face(grid, new(-1, 0, 0)))];
        var lifted = new HashSet<int>();
        for (var part = 0; part < 5; part++)
        {
            Vector3D Any(double size) => new(size * (random.NextDouble() - 0.5), size * (random.NextDouble() - 0.5), size * (random.NextDouble() - 0.5));
            var question = new SolidQuestion(grid, 2000, 0.3, supports, [new SpreadLoad(Face(grid, new(1, 0, 0)), Any(20), Any(200), new(40, 3, 2.5))]);
            lifted.Add(Pushing(question).SupportsN[0].Count(force => force == None));
        }
        Assert.True(lifted.Count > 2, string.Join(" ", lifted));
    }

    // A bar with one held end and a pad under the other end. An even load down gives 3/8 of it to the pad (beam formula). An even load up lifts the bar
    // from the pad, and the bar bends as with no pad.
    [Fact]
    public void A_pad_under_the_end_of_a_bar_takes_three_eighths_or_nothing()
    {
        var grid = new Grid([0, .. Enumerable.Range(1, 20).Select(line => line * 2.0 - 0.1), 40], [0, 1], [0, 1]);
        var pad = new SolidSupport(SupportKind.Laid, grid.Surface((place, outward) => outward.Z == -1 && place.X > 39.9));
        SolidQuestion Question(double pressure, params SolidSupport[] pads)
        {
            var top = Face(grid, new(0, 0, 1));
            return new(grid, 2000, 0, [.. pads, new(SupportKind.Fixed, Face(grid, new(-1, 0, 0)))], [new PressureLoad(top, [.. top.Select(_ => pressure)])]);
        }

        Assert.Equal(40 * 0.01 * 3 / 8, PushesOfPads(Question(0.01, pad), 1)[0], 0.002);
        Assert.Equal(0, PushesOfPads(Question(-0.01, pad), 1)[0]);
        var free = Question(-0.01).Answer(1, out _)!.MovementsMm;
        Assert.All(Question(-0.01, pad).Answer(1, out _)!.MovementsMm.Zip(free), pair => Assert.Equal(pair.Second, pair.First, 1e-9));
    }

    // The bar peels from the table by one row of points at a time.
    [Fact]
    public void A_long_bar_that_peels_from_a_table_has_an_answer()
    {
        var grid = new Grid(BrickPart.Lines(80, 28), [0, 10], [0, 10]);
        var question = new SolidQuestion(grid, 2000, 0.3, [new(SupportKind.Laid, Face(grid, new(0, 0, -1))), new(SupportKind.Fixed, Face(grid, new(-1, 0, 0)))],
            [new SpreadLoad(Face(grid, new(1, 0, 0)), new(0, 0, 10), None, new(80, 5, 5))]);
        Assert.Contains(Pushing(question).SupportsN[0], force => force == None);
    }

    // The plate in the corner of two walls touches each wall at one point only, and it can turn a little there. No number comes out.
    [Fact]
    public void A_part_that_rests_where_a_small_push_moves_it_has_no_number()
    {
        var question = Plate(3, 3, -10);
        Assert.Equal(SolidFault.LiftsOff, FaultOf(question with { Supports = [new(SupportKind.Laid, Face(question.Grid, new(0, 0, -1))), .. question.Supports] }));
    }

    // Points of a round hole of radius 5 along z, in the middle of the cube. The material inside the hole changes no sum.
    private static SurfacePoint[] Hole()
    {
        var points = new List<SurfacePoint>();
        for (var at = 0; at < 128; at++)
        {
            var (x, y) = (Math.Cos((at % 16 + 0.5) * Math.PI / 8), Math.Sin((at % 16 + 0.5) * Math.PI / 8));
            points.Add(new((x > 0 ? 1 : 0) + (y > 0 ? 2 : 0) + (at < 64 ? 0 : 4), new(10 + 5 * x, 10 + 5 * y, (at / 16 + 0.5) * 2.5), new(-x, -y, 0), Math.PI * 10 / 16 * 2.5));
        }
        return [.. points];
    }

    [Fact]
    public void An_axis_lets_the_part_turn_and_slide()
    {
        var axis = new SolidSupport(SupportKind.Axis, Hole());
        Assert.Equal(2, HeldSolid.FreeMovements(Cube(), [.. Hole().Select(point => new Spring(point, point.Outward, 1))]));
        Assert.Equal(SolidFault.CanStillMove, FaultOf(CubeQuestion(axis)));

        // The face x = 20 stops the turn and the slide, and the axis helps only across.
        var both = CubeQuestion(axis, new SolidSupport(SupportKind.Fixed, Face(Cube(), new(1, 0, 0))));
        var answer = Pushing(both);
        var (force, turn) = (None, 0.0);
        foreach (var (point, share) in axis.Points.Zip(answer.SupportsN[0]))
            (force, turn) = (force + share, turn + (point.PlaceMm - new Vector3D(10, 10, 0)).Cross(share).Z);
        Assert.True(force.X < -1 && force.Z == 0 && Math.Abs(turn) < 1e-9, $"{force} {turn}");

        // A rounded edge is held on one side only. A force away from its pin takes the part off, and a force to the pin gives an answer.
        SolidQuestion Edge(double force) => CubeQuestion() with
        {
            Supports = [new(SupportKind.Axis, [.. Hole().Where(point => point.Outward.X >= 0 && point.Outward.Y >= 0)]), new(SupportKind.Laid, Face(Cube(), new(0, 0, -1))), new(SupportKind.Laid, Face(Cube(), new(0, -1, 0)))],
            Loads = [new SpreadLoad(Face(Cube(), new(0, 0, 1)), new(force, force / 10, -1), None, new(10, 10, 10))],
        };
        Assert.Equal(SolidFault.LiftsOff, FaultOf(Edge(-10)));
        Assert.Null(FaultOf(Edge(10)));

        // A flat face, and the four faces of a square hole, are no axis.
        foreach (var directions in new[] { [new(0, 0, -1)], new Vector3D[] { new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0) } })
            Assert.Equal(SolidFault.NotRound, FaultOf(CubeQuestion(both.Supports[1], new SolidSupport(SupportKind.Axis, Cube().Surface((_, outward) => directions.Contains(outward))))));
    }

    [Fact]
    public void Input_that_is_not_a_place_or_a_load_is_not_accepted()
    {
        var question = CubeQuestion(new SolidSupport(SupportKind.Fixed, Face(Cube(), new(0, 0, -1))));
        var points = question.Loads[0].Points;
        foreach (var bad in new[] { points[0] with { AreaMm2 = 0 }, points[0] with { AreaMm2 = double.NaN }, points[0] with { Outward = new(0, 0, 2) }, points[0] with { PlaceMm = new(-1, 0, 20) } })
            Assert.Throws<ArgumentException>(() => (question with { Loads = [new SpreadLoad([.. points, bad], new(1, 0, 0), None, None)] }).Answer(1, out _));
        foreach (var bad in new[] { double.NaN, double.PositiveInfinity })
            Assert.Throws<ArgumentException>(() => (question with { Loads = [new SpreadLoad(points, new(bad, 0, 0), None, None)] }).Answer(1, out _));
        Assert.Throws<ArgumentException>(() => (question with { Loads = [new PressureLoad(points, [1])] }).Answer(1, out _));
        Assert.All((question with { Loads = [] }).Answer(1, out _)!.MovementsMm, movement => Assert.Equal(0, movement));
    }

    // GitHub runs this test on the three systems of the pipeline. The bytes go low end first.
    [Fact]
    public void Each_machine_gives_the_same_bits()
    {
        var answer = Plate(18.5, 18.5, -10, (20.5, 20.5), (20.5, 0.5), (0.5, 20.5), (0.5, 0.5)).Answer(3, out _)!;
        var bytes = answer.MovementsMm.Concat(answer.SupportsN.SelectMany(forces => forces).SelectMany(force => new[] { force.X, force.Y, force.Z })).SelectMany(number =>
        {
            var own = new byte[8];
            BinaryPrimitives.WriteDoubleLittleEndian(own, number);
            return own;
        });
        Assert.Equal("aa45a3f6db29e34d8387d8f39dd6c7287970a2ef5a2b77a8b86db69f8f7eb819", Convert.ToHexStringLower(SHA256.HashData(bytes.ToArray())));
    }
}
