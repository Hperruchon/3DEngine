using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics.Ground;

// The parts with real faces of GND-22, GND-37 to GND-41, GND-43 and GND-51 (rows S7.7 and S7.8).
internal static class SolidScenes
{
    public const double Side = 0.04;

    private static readonly Vector3D[] Square = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)];

    // A prism along the axis z. Each outline turns to the left, each hole to the right.
    public static SolidShape Prism(Vector3D[][] loops, double height, bool asksRound = false, params ShapeRound[] rounds)
    {
        var (corners, faces, lower, upper) = (new List<Vector3D>(), new List<ShapeFace>(), new List<int[]>(), new List<int[]>());
        foreach (var loop in loops)
        {
            var first = corners.Count;
            corners.AddRange(loop.Select(at => at - new Vector3D(0, 0, height / 2)));
            corners.AddRange(loop.Select(at => at + new Vector3D(0, 0, height / 2)));
            for (var i = 0; i < loop.Length; i++)
            {
                var next = (i + 1) % loop.Length;
                faces.Add(new($"side {faces.Count}", (loop[next] - loop[i]).Cross(new(0, 0, 1)).Unit(), [[first + i, first + next, first + next + loop.Length, first + i + loop.Length]]));
            }
            upper.Add([.. Enumerable.Range(first + loop.Length, loop.Length)]);
            lower.Add([.. Enumerable.Range(first, loop.Length).Reverse()]);
        }
        return new(corners, [.. faces, new("upper", new(0, 0, 1), upper), new("lower", new(0, 0, -1), lower)], rounds, asksRound: asksRound);
    }

    public static SolidShape Block(Vector3D size) => Prism([[.. Square.Select(at => new Vector3D(at.X * size.X / 2, at.Y * size.Y / 2, 0))]], size.Z);

    public static Vector3D[] Circle(double x, double y, double radius, bool isHole) => [.. Enumerable.Range(0, 64).Select(i => (isHole ? -i : i) * Math.PI / 32)
        .Select(angle => new Vector3D(x + radius * Math.Cos(angle), y + radius * Math.Sin(angle), 0))];

    // The plate of 200 x 200 x 10 mm with its holes of 30 mm.
    public static SolidShape Plate(params (double X, double Y)[] holes) =>
        Prism([[.. Square.Select(at => at * 0.1)], .. holes.Select(at => Circle(at.X, at.Y, 0.015, true))], 0.01);

    // The plate, fixed on a slope along x, with one part on it. The place of the part is on the plate, in m, from the middle of the hole and over the upper side.
    public static SolidStep OnPlate(double degrees, SolidShape plate, BodyMass mass, SolidShape part, Vector3D place, double turned)
    {
        var turn = GroundScenes.Slope(degrees, 0, out var normal);
        var (steel, half) = (GroundScenes.Solid(1, new(0.2, 0.2, 0.01)), turned * Math.PI / 360);
        return new(
            [new(GroundScenes.Alone(steel, normal * -0.005, turn), false), new(GroundScenes.Alone(mass, turn * place, turn * new UnitQuaternion(Math.Cos(half), 0, 0, Math.Sin(half))), true)],
            [new("plate", new(0, 0), plate), new("part", new(1, 0), part)], [new(1, 0, 0.3, ValueState.Standard, 0)], []);
    }

    public static SolidStep CubeOnPlate(double turned, params (double X, double Y)[] holes) => OnPlate(20, Plate(holes), GroundScenes.Solid(0.1, new(Side, Side, Side)), Block(new(Side, Side, Side)),
        new(-0.06, 0, Side / 2), turned);

    // The move of the cube on the slope of 20 degrees from one time to another one, in mm, down the slope and across it. From 0 s it slides 113.340767 mm in 0.62 s.
    // A later start has the place and the speed of the exact motion.
    public static (double Down, double Across, int Shocks) Slide(double turned, int holes, double from = 0, double to = 0.62)
    {
        var (motion, down, shocks) = (CubeOnPlate(turned, [.. new[] { (0.0, 0.0), (0.06, 0.06), (0.06, -0.06), (-0.06, 0.06), (-0.06, -0.06) }.Take(holes)]), GroundScenes.Downhill(20, 0), 0);
        var speeds = down * (2 * SlideOf(from) / Math.Max(from, 1e-9));
        var start = motion.Start([[], []], [[], [speeds.X, speeds.Y, speeds.Z, 0, 0, 0]]);
        var base0 = start.Groups[1].Base;
        start = start with { Groups = [start.Groups[0], start.Groups[1] with { Base = base0 with { Position = base0.Position + down * SlideOf(from) } }] };
        var end = GroundScenes.Run(motion, start, to - from, (int)Math.Ceiling((to - from) / 0.02), piece => (shocks += piece.IsFast ? 1 : 0) >= 0);
        var move = GroundScenes.Place(end, 1) - GroundScenes.Place(start, 1);
        return (1000 * move.Dot(down), 1000 * move.Y, shocks);
    }

    // The exact slide after this time, in m.
    public static double SlideOf(double time) => 9.81 * (Math.Sin(Math.PI / 9) - 0.3 * Math.Cos(Math.PI / 9)) * time * time / 2;

    // The row of random numbers of the cases.
    public static Func<double> Row(long number) => () => (number = 48271 * number % 2147483647) / 2147483647.0;

    // The block of GND-22 flies to the wall: the time when it touches, in s, the largest depth in the wall, in m, and if it stops there.
    public static (double? Touches, double Depth, bool Stops) Wall(double number)
    {
        var motion = new SolidStep(
            [new(GroundScenes.Alone(GroundScenes.Solid(1, new(0.001, 0.2, 0.2)), new(0.0005, 0, 0), GroundScenes.NoTurn, default), false),
                new(GroundScenes.Alone(GroundScenes.Solid(0.01, new(0.0012, 0.02, 0.02)), new(-(10 + 4.4294 * number) / 1000 - 0.0006, 0, 0), GroundScenes.NoTurn, default), true)],
            [new("wall", new(0, 0), Block(new(0.001, 0.2, 0.2))), new("block", new(1, 0), Block(new(0.0012, 0.02, 0.02)))], [new(1, 0, 0.3, ValueState.Standard, 0)], []);
        var (touches, depth) = (default(double?), double.NegativeInfinity);
        var end = GroundScenes.Run(motion, motion.Start([[], []], [[], [4.4294, 0, 0, 0, 0, 0]]), 0.005, 5, piece =>
        {
            touches ??= piece.IsFast ? piece.End.Time : null;
            depth = Math.Max(depth, GroundScenes.Place(piece.End, 1).X + 0.0006);
            return true;
        });
        return (touches, depth, Math.Abs(end.Groups[1].Speeds[0]) < 1e-9 && Math.Abs(GroundScenes.Place(end, 1).X + 0.0006) <= 1e-7);
    }

    // The start of each throw of GND-41, on a plate with a hole, or of GND-23, on a floor.
    public static (Vector3D Place, UnitQuaternion Turn, double[] Speeds)[] Throws(int count, bool onPlate = true)
    {
        var (seed, size) = onPlate ? (161803, 1) : (314159, 2);
        var next = Row(seed);
        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var place = onPlate ? new Vector3D(120 * next() - 60, 120 * next() - 60, 60 + 40 * next()) * 0.001 : new(0, 0, 0.1 + 0.1 * next());
            double[] turn;
            do
                turn = [2 * next() - 1, 2 * next() - 1, 2 * next() - 1, 2 * next() - 1];
            while (turn.Sum(part => part * part) is > 1 or < 0.01);
            var length = Math.Sqrt(turn.Sum(part => part * part));
            return (place, new UnitQuaternion(turn[0] / length, turn[1] / length, turn[2] / length, turn[3] / length),
                new[] { size * (next() - 0.5), size * (next() - 0.5), -next(), 20 * next() - 10, 20 * next() - 10, 20 * next() - 10 });
        })];
    }

    // The cube of GND-23 on its floor: eight corners.
    public static GroundStep Cube((Vector3D Place, UnitQuaternion Turn, double[] Speeds) thrown, out GroundState start)
    {
        var size = new Vector3D(Side, Side, Side);
        var motion = new GroundStep([new(GroundScenes.Alone(GroundScenes.Solid(0.1, size), thrown.Place, thrown.Turn), true)],
            [.. GroundScenes.Corners(0, size, GroundScenes.Floor, 0.3, -1, 0.3), .. GroundScenes.Corners(0, size, GroundScenes.Floor, 0.3, 1, 0.3)], []);
        start = motion.Start([[]], [thrown.Speeds]);
        return motion;
    }

    // One throw of GND-23, with steps of 1 ms. Side: the side of the cube that is down at the end, from 0 to 5, or -1 when the cube is not at rest on one side after
    // 10 s. Gain, in J: the largest energy above the energy of the start. End: the last state.
    public static (int Side, double Gain, GroundState End) Fall((Vector3D Place, UnitQuaternion Turn, double[] Speeds) thrown)
    {
        var motion = Cube(thrown, out var state);
        double Energy(GroundState at) => motion.Kinetic(at) + 0.1 * 9.81 * GroundScenes.Place(at).Z;
        var (first, gain, since) = (Energy(state), 0.0, 0);
        for (var step = 1; step <= 10000; step++)
        {
            foreach (var piece in motion.Next(state, step * 0.001, out var fault) ?? throw new InvalidOperationException($"step {step}: {fault}"))
            {
                state = piece.End;
                gain = Math.Max(gain, Energy(state) - first);
                var speeds = state.Groups[0].Speeds;
                if (new Vector3D(speeds[0], speeds[1], speeds[2]).Length() >= 0.001 || new Vector3D(speeds[3], speeds[4], speeds[5]).Length() >= 0.01)
                    since = step;
            }
            if (step - since < 500)
                continue;
            var turn = state.Groups[0].Base.Turn;
            var down = new UnitQuaternion(turn.W, -turn.X, -turn.Y, -turn.Z) * new Vector3D(0, 0, -1);
            double[] sides = [down.X, -down.X, down.Y, -down.Y, down.Z, -down.Z];
            return (GroundScenes.Place(state).Z - Side / 2 is > -1e-6 and < 1e-6 ? Array.FindIndex(sides, side => side > 1 - 1e-9) : -1, gain, state);
        }
        return (-1, gain, state);
    }

    // The bytes of a state: each number and each word of it.
    public static byte[] Bytes(GroundState state) =>
        [.. new[] { state.Time }.Concat(state.Groups.SelectMany(group => new[]
        {
            group.Base.Position.X, group.Base.Position.Y, group.Base.Position.Z, group.Base.Turn.W, group.Base.Turn.X, group.Base.Turn.Y, group.Base.Turn.Z,
        }.Concat(group.Values).Concat(group.Speeds))).Concat(state.Contacts.SelectMany(contact => new[]
        {
            contact.Force.X, contact.Force.Y, contact.Force.Z, contact.Place.X, contact.Place.Y, contact.Place.Z,
            contact.IsClosed ? 1 : 0, contact.IsFlat ? 1 : 0, contact.IsLeaving ? 1 : 0,
        })).Concat(state.Efforts).SelectMany(BitConverter.GetBytes)];

    // Some steps of 1 ms of a throw of GND-23, in slices (GND-48). Each slice has only what the slice before gave, and a new machine. The bytes of all the states.
    public static byte[] InSlices((Vector3D Place, UnitQuaternion Turn, double[] Speeds) thrown, int steps, int slices, Func<GroundState, GroundState>? between = null)
    {
        Cube(thrown, out var state);
        var bytes = new List<byte>();
        for (var slice = 0; slice < slices; slice++)
        {
            var motion = Cube(thrown, out _);
            for (var step = slice * steps / slices + 1; step <= (slice + 1) * steps / slices; step++)
            {
                state = motion.Next(state, step * 0.001, out var fault)?[^1].End ?? throw new InvalidOperationException($"step {step}: {fault}");
                bytes.AddRange(Bytes(state));
            }
            state = between?.Invoke(state) ?? state;
        }
        return [.. bytes];
    }

    // One throw of GND-41 on the plate with a hole. Ends: the cube lies still, or it is over the side. Gain, in J: how much the energy goes up from its lowest value.
    // Correction, in m: the move of the middle that its speed does not explain.
    public static (bool Ends, double Gain, double Correction) Throw((Vector3D Place, UnitQuaternion Turn, double[] Speeds) thrown, double step)
    {
        var motion = new SolidStep(
            [new(GroundScenes.Alone(GroundScenes.Solid(1, new(0.2, 0.2, 0.01)), new(0, 0, -0.005), GroundScenes.NoTurn), false),
                new(GroundScenes.Alone(GroundScenes.Solid(0.1, new(Side, Side, Side)), thrown.Place, thrown.Turn), true)],
            [new("plate", new(0, 0), Plate((0, 0))), new("cube", new(1, 0), Block(new(Side, Side, Side)))], [new(1, 0, 0.3, ValueState.Standard, 0.3)], []);
        double Energy(GroundState state) => motion.Kinetic(state) + 0.1 * 9.81 * GroundScenes.Place(state, 1).Z;
        static Vector3D Speed(GroundState state) => new(state.Groups[1].Speeds[0], state.Groups[1].Speeds[1], state.Groups[1].Speeds[2]);
        var state = motion.Start([[], []], [[], thrown.Speeds]);
        var (lowest, gain, correction, still, since) = (Energy(state), 0.0, 0.0, GroundScenes.Place(state, 1), 0.0);
        while (state.Time < 10)
        {
            state = GroundScenes.Run(motion, state, step, 1, piece =>
            {
                var energy = Energy(piece.End);
                (gain, lowest) = (Math.Max(gain, energy - lowest), Math.Min(lowest, energy));
                var move = GroundScenes.Place(piece.End, 1) - GroundScenes.Place(piece.Start, 1);
                correction = Math.Max(correction, (move - (Speed(piece.Start) + Speed(piece.End)) * ((piece.End.Time - piece.Start.Time) / 2)).Length());
                return true;
            });
            if (GroundScenes.Place(state, 1).Z < -0.05)
                return (true, gain, correction);
            if ((GroundScenes.Place(state, 1) - still).Length() > 1e-7 || state.Groups[1].Speeds.Skip(3).Any(speed => Math.Abs(speed) > 1e-6))
                (still, since) = (GroundScenes.Place(state, 1), state.Time);
            else if (state.Time - since > 0.02)
                return (true, gain, correction);
        }
        return (false, gain, correction);
    }

    // The machine of GND-51, level 3b: a body on three small balls, on a plate that lies on the slope of 5 degrees. The pairs are the machine and the plate, then
    // the plate and the floor. over: how far the plane of the feet is over the plate at the start, in m.
    public static SolidStep OnFreePlate(double shorter = 0, double forward = 0, double friction = 0.30, double lastFoot = -0.12, double belly = 0.004, double over = 0)
    {
        const double foot = 0.002, height = 0.08;
        var turn = GroundScenes.Slope(5, 0, out var normal);

        // The places are from the mass centre, which is 80 mm over the plane of the feet.
        var shape = Prism([[.. Square.Select(at => new Vector3D(0.05 * at.X - forward, 0.05 * at.Y, belly + 0.01 - height))]], 0.02, rounds:
            [.. new Vector3D[] { new(-0.1, 0.12, 0), new(0, lastFoot, shorter), new(0.1, 0.12, 0) }.Select((at, i) => new ShapeRound($"foot {i}", at + new Vector3D(-forward, 0, foot - height), foot))]);
        return new(
            [new(GroundScenes.Alone(GroundScenes.Solid(1.5, new(0.1, 0.1, 0.05)), normal * (0.01 + height + over) + turn * new Vector3D(forward, 0, 0), turn), true),
                new(GroundScenes.Alone(GroundScenes.Solid(1, new(0.3, 0.4, 0.01)), normal * 0.005, turn), true)],
            [new("machine", new(0, 0), shape), new("plate", new(1, 0), Block(new(0.3, 0.4, 0.01))), new("floor", null, SolidShape.Plane(default, normal))],
            [new(0, 1, friction, ValueState.Typed, 0), new(1, 2, 0.30, ValueState.Typed, 0)], []);
    }

    // The ball starts 1 mm over the plate, on the axis of the hole.
    public static SolidStep BallOnPlate(double radius)
    {
        var inertia = 0.4 * 0.1 * radius * radius;
        return OnPlate(0, Plate((0, 0)), new(0.1, default, new(inertia, inertia, inertia, 0, 0, 0)), new([], [], [new("ball", default, radius)]), new(0, 0, radius + 0.001), 0);
    }

    // The three cubes of GND-40, on a floor.
    public static SolidStep Cubes(double degrees, params (double Along, double Across, double Turned)[] cubes)
    {
        var turn = GroundScenes.Slope(degrees, 0, out var normal);
        var block = Block(new(Side, Side, Side));
        return new(
            [.. cubes.Select((cube, i) => new GroundGroup(GroundScenes.Alone(GroundScenes.Solid(0.1, new(Side, Side, Side)), turn * new Vector3D(cube.Along, cube.Across, Side * (i + 0.5)),
                turn * new UnitQuaternion(Math.Cos(cube.Turned * Math.PI / 360), 0, 0, Math.Sin(cube.Turned * Math.PI / 360))), true))],
            [.. cubes.Select((_, i) => new TouchingPart($"cube {i + 1}", new(i, 0), block)), new("floor", null, SolidShape.Plane(default, normal))],
            [.. cubes.Select((_, i) => new TouchingPair(i, i == 0 ? cubes.Length : i - 1, 0.3, ValueState.Standard, 0))], []);
    }

    // The wheel of GND-43 on a slope of 1 degree: the sides of its STL file, or the true wheel. The mass centre is at the origin.
    public static SolidStep Wheel(bool isWheel, bool asksRound)
    {
        const double radius = 0.02, width = 0.01, mass = 0.1;
        var turn = GroundScenes.Slope(1, 0, out var normal);
        const double across = mass * (3 * radius * radius + width * width) / 12;

        // The axis z of the shape goes to -y.
        var lie = new UnitQuaternion(Math.Sqrt(0.5), Math.Sqrt(0.5), 0, 0);
        var shape = isWheel ? new SolidShape([], [], [new("rim 1", new(0, 0, -width / 2), radius, new(0, 0, 1)), new("rim 2", new(0, 0, width / 2), radius, new(0, 0, 1))],
            [new("side", default, 0.021)])
            : Prism([Circle(0, 0, radius, false)], width, asksRound);
        return new(
            [new(GroundScenes.Alone(new(mass, default, new(across, across, mass * radius * radius / 2, 0, 0, 0)), normal * (isWheel ? radius : -shape.Lowest(new(0, -1, 0))), turn * lie), true)],
            [new("wheel", new(0, 0), shape), new("floor", null, SolidShape.Plane(default, normal))], [new(0, 1, 0.3, ValueState.Standard, 0)], []);
    }

    // No joint has a value. The list is longer than the number of groups in each scene.
    public static GroundState Start(SolidStep step) => step.Start([.. Enumerable.Repeat(Array.Empty<double>(), 64)]);

    // The force on the first part of a pair at the end of a piece, in N, in the world.
    public static Vector3D ForceOf(GroundState state, int pair) => state.Contacts.Zip(state.Names!).Where(contact => contact.Second.Pair == pair)
        .Aggregate(default(Vector3D), (sum, contact) => sum + (contact.Second.IsOnFirst ? contact.First.Force : -contact.First.Force));
}
