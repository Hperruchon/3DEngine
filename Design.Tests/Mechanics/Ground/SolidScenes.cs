using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Values;

namespace Design.Tests.Mechanics.Ground;

// The parts with real faces of GND-37 to GND-40 and GND-43 (row S7.7).
internal static class SolidScenes
{
    public const double Side = 0.04;

    private static readonly Vector3D[] Square = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)];

    // A prism along the axis z. Each outline turns to the left, each hole to the right.
    public static SolidShape Prism(Vector3D[][] loops, double height, bool asksRound = false)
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
        return new(corners, [.. faces, new("upper", new(0, 0, 1), upper), new("lower", new(0, 0, -1), lower)], asksRound: asksRound);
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
            [new(new(0, 0), plate), new(new(1, 0), part)], [new(1, 0, 0.3, ValueState.Standard, 0)], []);
    }

    public static SolidStep CubeOnPlate(double turned, params (double X, double Y)[] holes) => OnPlate(20, Plate(holes), GroundScenes.Solid(0.1, new(Side, Side, Side)), Block(new(Side, Side, Side)),
        new(-0.06, 0, Side / 2), turned);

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
            [.. cubes.Select((_, i) => new TouchingPart(new(i, 0), block)), new(null, SolidShape.Plane(default, normal))],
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
            [new(new(0, 0), shape), new(null, SolidShape.Plane(default, normal))], [new(0, 1, 0.3, ValueState.Standard, 0)], []);
    }

    public static GroundState Start(SolidStep step) => step.Start([.. Enumerable.Repeat(Array.Empty<double>(), step.GroupCount)]);
}
