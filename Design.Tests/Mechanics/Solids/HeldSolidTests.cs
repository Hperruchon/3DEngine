using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Solid;
using Design.Tests.Governance;

namespace Design.Tests.Mechanics.Solids;

// The movement of a held solid (row S8.1) against the cases SOL-23, SOL-24, SOL-34 and SOL-39, against a second calculation, and against exact movements.
public sealed class HeldSolidTests
{
    internal static JsonElement Answer(string name, string answer)
    {
        using var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "Solid", name + ".json"));
        return file.RootElement.GetProperty("answers").EnumerateArray().Single(one => one.GetProperty("name").GetString() == answer).Clone();
    }

    internal static void Holds(string name, string answer, double number)
    {
        var expected = Answer(name, answer);
        if (expected.TryGetProperty("atMost", out var most))
            Assert.True(number <= most.GetDouble(), $"{name}, {answer}: {number}");
        else
            Assert.Equal(expected.GetProperty("value").GetDouble(), number, expected.GetProperty("tolerance").GetDouble());
    }

    private static BrickPart ThinBeam() => new BrickPart(BrickPart.Lines(6, 12), [0, 0.2], [0, 0.1], 1e7, 0.3).Hold(place => place.X == 0);

    [Fact]
    public void A_thin_beam_bends_as_published_in_its_plane_and_out_of_it()
    {
        foreach (var (name, direction) in new[] { ("in the plane", 1), ("out of the plane", 2) })
        {
            var beam = ThinBeam().Press(0, true, new(0, direction == 1 ? 50 : 0, direction == 2 ? 50 : 0));
            var end = beam.MeanAtTheEnd(beam.Move().MovementsMm, direction);
            Holds("SOL-23", $"end movement {name}", end);
            Holds("SOL-23", $"coarse grid, {name}", end);
        }
    }

    [Fact]
    public void One_brick_in_the_thickness_of_a_bar_gives_its_bend()
    {
        var bar = new BrickPart(BrickPart.Lines(20, 20), [0, 1], [0, 1], 1000, 0.3).Hold(place => place.X == 0).Press(0, true, new(0, 0, 1));
        var end = bar.MeanAtTheEnd(bar.Move().MovementsMm, 2);
        Holds("SOL-24", "end movement", end);
        Holds("SOL-24", "27 nodes, k = 1: movement over the formula", end / 32.0624);
    }

    // Bricks of any size, holes, supports at random movements, or a held face, and a random force on each node.
    [Fact]
    public void Random_parts_move_as_the_second_way_says_or_are_refused()
    {
        var random = new Random(81);
        var (solved, refused) = (0, 0);
        for (var part = 0; part < 24; part++)
        {
            var full = Enumerable.Range(0, 12).Select(brick => brick == 0 || random.NextDouble() < 0.8).ToArray();
            var its = new BrickPart(RandomLines(random, random.Next(1, 4)), RandomLines(random, random.Next(1, 3)), RandomLines(random, 1),
                1000 * (1 + random.NextDouble()), 0.49 * random.NextDouble(), (i, j, k) => full[i + 3 * (j + 2 * k)]);
            if (part % 3 == 0)
                its.Hold(place => place.X == 0);
            var material = Enumerable.Range(0, its.Grid.NodeCount).Where(its.Grid.HasMaterial).ToArray();
            for (var support = 0; support < 7; support++)
                its.Hold(material[random.Next(material.Length)], random.Next(3));
            foreach (var node in material)
                for (var direction = 0; direction < 3; direction++)
                    its.Loads[3 * node + direction] = random.NextDouble() - 0.5;

            var solid = its.Solid(out var fault, 1 + part % 4);
            var second = its.Dense();
            if (solid is null)
            {
                // The second way has no refusal: the movements of a loose part are larger than the ones of a held part by many powers of ten.
                Assert.Equal(SolidFault.CanStillMove, fault);
                Assert.True(!(second.Max(Math.Abs) < 1e6), $"part {part} is held");
                refused++;
                continue;
            }
            var movement = solid.Move(its.Loads, out fault);
            Assert.Null(fault);
            foreach (var node in material)
                for (var at = 3 * node; at < 3 * node + 3; at++)
                    Assert.Equal(second[at], movement!.MovementsMm[at], 1e-8 * second.Max(Math.Abs));
            solved++;
        }
        Assert.True(solved >= 8 && refused >= 4, $"{solved} solved, {refused} refused");
    }

    private static double[] RandomLines(Random random, int bricks)
    {
        var lines = new double[bricks + 1];
        for (var line = 1; line <= bricks; line++)
            lines[line] = lines[line - 1] + 0.3 + 2 * random.NextDouble();
        return lines;
    }

    // Six even stresses at one time: the exact movements go up evenly along x, y and z, thus the bricks must give them with no error of the grid.
    [Fact]
    public void An_even_stress_gives_the_exact_movements_on_uneven_bricks()
    {
        const double stiffness = 1e6, contraction = 0.25, shear = stiffness / 2.5;
        var (xx, yy, zz, xy, xz, yz) = (1000.0, -500.0, 700.0, 300.0, 400.0, -200.0);
        var bar = new BrickPart([0, 9, 15, 40], [0, 5, 8], [0, 1, 6], stiffness, contraction)
            .Hold(place => place == new Vector3D(0, 0, 0))
            .Hold(place => place == new Vector3D(40, 0, 0), 1, 2)
            .Hold(place => place == new Vector3D(0, 8, 0), 2);
        foreach (var last in new[] { true, false })
        {
            var sign = last ? 1 : -1;
            bar.Press(0, last, new Vector3D(xx, xy, xz) * sign).Press(1, last, new Vector3D(xy, yy, yz) * sign).Press(2, last, new Vector3D(xz, yz, zz) * sign);
        }

        var movements = bar.Move().MovementsMm;
        for (var node = 0; node < bar.Grid.NodeCount; node++)
        {
            var place = bar.Grid.PlaceMm(node);
            double[] exact =
            [
                (xx - contraction * (yy + zz)) / stiffness * place.X + xy / shear * place.Y + xz / shear * place.Z,
                (yy - contraction * (xx + zz)) / stiffness * place.Y + yz / shear * place.Z,
                (zz - contraction * (xx + yy)) / stiffness * place.Z,
            ];
            for (var direction = 0; direction < 3; direction++)
                Assert.Equal(exact[direction], movements[3 * node + direction], 1e-12);
        }
    }

    [Fact]
    public void A_sharp_inside_corner_has_the_published_energy()
    {
        foreach (var (name, bricks) in new[] { ("25", 4), ("12.5", 8) })
        {
            var plate = new BrickPart(BrickPart.Lines(100, bricks), BrickPart.Lines(100, bricks), [0, 10], 2000, 0.3, (i, j, _) => 2 * i < bricks || 2 * j < bricks)
                .Hold(place => place.X == 0, 0).Hold(place => place.Y == 0, 1).Hold(place => place.Z == 0, 2).Press(0, true, new(1, 0, 0));
            var movements = plate.Move().MovementsMm;
            Holds("SOL-33", $"energy, {name} mm", plate.Loads.Select((load, at) => load == 0 ? 0 : load * movements[at] / 2).Sum());
        }
    }

    [Fact]
    public void A_cube_that_is_held_nowhere_or_too_little_has_no_number()
    {
        var points = new[] { new Vector3D(0, 0, 0), new Vector3D(20, 0, 0) };
        foreach (var (answer, count) in new[] { ("free movements, no support", 0), ("free movements, one corner point", 1), ("free movements, two ends of one edge", 2) })
        {
            var cube = Cube().Hold(place => points.Take(count).Contains(place));
            Holds("SOL-34", answer, HeldSolid.FreeMovements(cube.Grid, cube.Springs));
            Assert.Null(cube.Solid(out var fault));
            Assert.Equal(count == 0 ? SolidFault.NotHeld : SolidFault.CanStillMove, fault);
        }
    }

    private static BrickPart Cube() => new BrickPart(BrickPart.Lines(20, 2), BrickPart.Lines(20, 2), BrickPart.Lines(20, 2), 2000, 0.3).Press(2, true, new(10 / 400.0, 0, 0));

    // The sums are made again here, about the corner of the cube.
    [Fact]
    public void The_supports_of_a_held_cube_balance_its_load()
    {
        var cube = Cube().Hold(place => place.Z == 0);
        var movement = cube.Move();
        Holds("SOL-34", "error of the balance between supports and loads, when the program gives an answer", movement.BalanceError);
        var (forces, moments) = (new Vector3D(0, 0, 0), new Vector3D(0, 0, 0));
        foreach (var (spring, size) in cube.Springs.Zip(movement.SpringsN))
        {
            forces += spring.Direction * size;
            moments += spring.Point.PlaceMm.Cross(spring.Direction * size);
        }
        // 10 N along x at the middle of the upper face, 20 mm above the supports.
        Assert.True((forces - new Vector3D(-10, 0, 0)).Length() < 1e-9, $"{forces}");
        Assert.True((moments - new Vector3D(0, -200, 100)).Length() < 1e-7, $"{moments}");
    }

    [Fact]
    public void Each_piece_of_a_part_must_be_held()
    {
        var pieces = new BrickPart([0, 1, 2, 3], [0, 1], [0, 1], 1000, 0.3, (i, _, _) => i != 1).Hold(place => place.X == 0);
        Assert.Equal(6, HeldSolid.FreeMovements(pieces.Grid, pieces.Springs));
        Assert.Null(pieces.Solid(out var fault));
        Assert.Equal(SolidFault.CanStillMove, fault);

        // Held at both ends, the two pieces have an answer, and the place between them has none.
        pieces.Hold(place => place.X == 3).Press(0, true, new(0, 0, 1));
        var movements = pieces.Move().MovementsMm;
        Assert.All(pieces.NodesWhere(place => place.X == 1.5), node => Assert.True(double.IsNaN(movements[3 * node]) && double.IsNaN(movements[3 * node + 1]) && double.IsNaN(movements[3 * node + 2])));
        Assert.All(pieces.NodesWhere(place => place.X != 1.5), node => Assert.True(double.IsFinite(movements[3 * node])));
    }

    [Theory]
    [InlineData(0b1001, 1)]
    [InlineData(0b0110, 1)]
    [InlineData(0b10000001, 2)]
    public void Bricks_that_touch_at_an_edge_or_a_corner_only_do_not_hold_each_other(int full, int layers)
    {
        var part = new BrickPart([0, 1, 2], [0, 1, 2], BrickPart.Lines(layers, layers), 1000, 0.3, (i, j, k) => (full >> i + 2 * j + 4 * k & 1) == 1);
        var low = full & 1 | (full & 2) >> 1;
        part.Hold(place => place.Y == 0);
        Assert.Null(part.Solid(out var fault));
        Assert.Equal((SolidFault.CanStillMove, 1), (fault!.Value, low));

        part.Hold(place => place.Y == 2).Press(1, true, new(100, 0, 0));
        var movements = part.Move().MovementsMm;
        var ofLow = part.Grid.NodesOf(full % 2 == 1 ? 0 : 1);
        Assert.All(ofLow, node => Assert.Equal(0, movements[3 * node]));
        Assert.Contains(Enumerable.Range(0, part.Grid.NodeCount).Except(ofLow), node => movements[3 * node] > 1e-6);
    }

    // Each bar is held. The first one has a pivot that is too small, the second one leaves too much of its moment, and the third one has too large a correction.
    [Fact]
    public void A_part_that_is_too_thin_for_the_numbers_has_no_number()
    {
        Assert.Null(Bar(100, 0.01).Solid(out var fault));
        Assert.Equal(SolidFault.NotAccurate, fault);

        foreach (var bar in new[] { Bar(150, 1).Press(0, true, new(0, 0, 1)), Strip().Press(0, true, new(1, 0, 0)) })
        {
            Assert.Null(bar.Solid(out fault)!.Move(bar.Loads, out fault));
            Assert.Equal(SolidFault.NotAccurate, fault);
        }
    }

    // The thin bar has no number alone. Beside it, a thick bar moves a thousand times more, and it must not hide the rounding of the thin one.
    [Fact]
    public void A_large_movement_of_one_piece_does_not_hide_the_rounding_of_another_one()
    {
        var two = new BrickPart(BrickPart.Lines(20, 200), [0, 0.05, 1, 1.3], [0, 0.05, 0.35], 1000, 0.49, (_, j, k) => j == 2 || j == 0 && k == 0)
            .Hold(place => place.X == 0).Press(0, true, new(1, 0, 0));
        foreach (var node in two.NodesWhere(place => place.X == 20 && place.Y > 0.9))
            two.Loads[3 * node + 1] = 0.01;
        Assert.Null(two.Solid(out var fault)!.Move(two.Loads, out fault));
        Assert.Equal(SolidFault.NotAccurate, fault);
    }

    private static BrickPart Strip() => new BrickPart(BrickPart.Lines(20, 200), [0, 0.05], [0, 0.05], 1000, 0.49).Hold(place => place.X == 0);

    private static BrickPart Bar(int bricks, double side) => new BrickPart(BrickPart.Lines(bricks, bricks), [0, side], [0, side], 1000, 0.3).Hold(place => place.X == 0);

    [Fact]
    public void Input_that_is_not_a_part_is_not_accepted()
    {
        Assert.Throws<ArgumentException>(() => new Grid([0, 1, 1], [0, 1], [0, 1]));
        Assert.Throws<ArgumentException>(() => new Grid([0], [0, 1], [0, 1]));
        Assert.Throws<ArgumentException>(() => new Grid([0, double.NaN], [0, 1], [0, 1]));
        Assert.Throws<ArgumentException>(() => new Grid([0, 1e-7], [0, 1], [0, 1]));
        Assert.Throws<ArgumentException>(() => new Grid([0, 2e6], [0, 1], [0, 1]));
        Assert.Throws<ArgumentException>(() => new Grid([0, 1], [0, 1], [0, 1], (_, _, _) => false));

        var grid = new Grid([0, 1, 2], [0, 1], [0, 1], (i, _, _) => i == 0);
        var held = new[] { new Vector3D(1, 0, 0), new(0, 1, 0), new(0, 0, 1) }
            .SelectMany(direction => grid.Surface((_, outward) => outward.X == -1).Select(point => new Spring(point, direction, 1e7))).ToArray();
        foreach (var spring in new[] { held[0] with { StiffnessNPerMm = -1 }, held[0] with { StiffnessNPerMm = double.NaN }, held[0] with { Direction = new(1, 1, 0) } })
            Assert.Throws<ArgumentException>(() => HeldSolid.Of(grid, [.. held, spring], 1000, 0.3, 1, out _));
        foreach (var point in new[] { held[0].Point with { Brick = 1 }, held[0].Point with { Brick = 2 }, held[0].Point with { PlaceMm = new(1.5, 0, 0) }, held[0].Point with { PlaceMm = new(double.NaN, 0, 0) } })
            Assert.Throws<ArgumentException>(() => HeldSolid.Of(grid, [.. held, held[0] with { Point = point }], 1000, 0.3, 1, out _));
        foreach (var stiffness in new[] { 0, -1, double.NaN, double.PositiveInfinity })
            Assert.Throws<ArgumentOutOfRangeException>(() => HeldSolid.Of(grid, held, stiffness, 0.3, 1, out _));
        foreach (var contraction in new[] { -0.1, 0.5, double.NaN })
            Assert.Throws<ArgumentOutOfRangeException>(() => HeldSolid.Of(grid, held, 1000, contraction, 1, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => HeldSolid.Of(grid, held, 1000, 0.3, 0, out _));

        var solid = HeldSolid.Of(grid, held, 1000, 0.3, 1, out _)!;
        Assert.Throws<ArgumentException>(() => solid.Move([1], out _));
        foreach (var (node, force) in new[] { (0, double.NaN), (0, double.PositiveInfinity), (4, 1.0) })
        {
            var loads = new double[3 * grid.NodeCount];
            loads[3 * node] = force;
            Assert.Throws<ArgumentException>(() => solid.Move(loads, out _));
        }
        Assert.All(solid.Move(new double[3 * grid.NodeCount], out _)!.MovementsMm.Where((_, at) => grid.HasMaterial(at / 3)), movement => Assert.Equal(0, movement));
    }

    [Fact]
    public void A_part_that_is_held_at_each_node_gives_its_load_to_the_supports()
    {
        var brick = new BrickPart([0, 1], [0, 1], [0, 1], 1000, 0.3).Hold(_ => true).Press(0, true, new(3, 0, 0));
        var movement = brick.Move();
        Assert.All(movement.MovementsMm, number => Assert.Equal(0, number, 1e-6));
        Assert.Equal(-3, movement.SpringsN.Sum(), 1e-9);
    }

    // SOL-39 on the beam of SOL-23. GitHub runs this test on the three systems of the pipeline, thus the hash is the same there. The bytes go low end first.
    [Fact]
    public void Each_number_of_threads_and_each_machine_gives_the_same_bits()
    {
        foreach (var threads in new[] { 1, 4, 16 })
        {
            var beam = ThinBeam();
            var solid = beam.Solid(out _, threads)!;
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (var pressure in new Vector3D[] { new(0, 50, 0), new(0, 0, 50) })
            {
                var number = new byte[8];
                foreach (var movement in solid.Move(beam.Unload().Press(0, true, pressure).Loads, out _)!.MovementsMm)
                {
                    BinaryPrimitives.WriteDoubleLittleEndian(number, movement);
                    hash.AppendData(number);
                }
            }
            Assert.Equal("bfdc9762ba727236dba2abf53c40cae24e093096d2391e8b0d2d64791f3415b1", Convert.ToHexStringLower(hash.GetHashAndReset()));
        }
    }
}
