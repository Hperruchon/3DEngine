using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics.Ground;

// The machines of the cases of the ground (row S7.2). The program eng/long-cases compiles this file too.
internal static class GroundScenes
{
    public static readonly UnitQuaternion NoTurn = new(1, 0, 0, 0);
    public static readonly Vector3D Weight = new(0, 0, -9.81);
    public static readonly GroundPlane Floor = new(null, default, new(0, 0, 1));

    // A solid block or bar, in kg and m.
    public static BodyMass Solid(double mass, Vector3D size, Vector3D centre = default) => new(mass, centre, new(
        mass / 12 * (size.Y * size.Y + size.Z * size.Z), mass / 12 * (size.X * size.X + size.Z * size.Z), mass / 12 * (size.X * size.X + size.Y * size.Y), 0, 0, 0));

    public static LinkedParts Alone(BodyMass mass, Vector3D position, UnitQuaternion turn, Vector3D? gravity = null) =>
        new([new(mass, ValueState.Standard)], [], 0, new(position, turn), gravity ?? Weight);

    public static IEnumerable<GroundPoint> Corners(int body, Vector3D size, GroundPlane plane, double friction, double side = -1) =>
        from x in new[] { -1, 1 }
        from y in new[] { -1, 1 }
        select new GroundPoint($"corner {body} {x} {y}", new(body, 0), new(x * size.X / 2, y * size.Y / 2, side * size.Z / 2), 0, plane, friction, ValueState.Standard);

    public static readonly Vector3D BlockSize = new(0.04, 0.04, 0.02);

    // The turn that puts the up axis on a normal, by the half way between the two.
    public static UnitQuaternion Slope(double degrees, double direction, out Vector3D normal)
    {
        var (angle, way) = (degrees * Math.PI / 180, direction * Math.PI / 180);
        normal = new(Math.Sin(angle) * Math.Cos(way), Math.Sin(angle) * Math.Sin(way), Math.Cos(angle));
        return new(Math.Cos(angle / 2), -Math.Sin(angle / 2) * Math.Sin(way), Math.Sin(angle / 2) * Math.Cos(way), 0);
    }

    // The block of the cases, on a slope that goes down along a direction in degrees.
    public static GroundStep BlockOnSlope(double degrees, double direction, double friction)
    {
        var turn = Slope(degrees, direction, out var normal);
        return new([new(Alone(Solid(0.1, BlockSize), normal * 0.01, turn), true)], [.. Corners(0, BlockSize, new(null, default, normal), friction)], []);
    }

    // Blocks of 40 x 40 x 20 mm, one on the other (GND-09).
    public static GroundStep Stack(double degrees, params double[] masses)
    {
        var turn = Slope(degrees, 0, out var normal);
        var points = Corners(0, BlockSize, new(null, default, normal), 0.3);
        for (var i = 1; i < masses.Length; i++)
            points = points.Concat(Corners(i, BlockSize, new(new GroundPart(i - 1, 0), new(0, 0, 0.01), new(0, 0, 1)), 0.3));
        return new([.. masses.Select((mass, i) => new GroundGroup(Alone(Solid(mass, BlockSize), normal * (0.01 + 0.02 * i), turn), true))], [.. points], []);
    }

    // The walking robot of GND-27 in its pose at 0.25 s of the orders: three feet on the floor, three in the air, its motors off. The first six points are the
    // feet, the other eight are the corners of the trunk. The feet of the first group come first.
    public static (GroundStep Step, double[] Pose) Robot(double friction, double floor = 0.5)
    {
        const double bar = 0.01;
        var trunk = new Vector3D(0.2, 0.12, 0.06);
        var (parts, joints, pose) = (new List<LinkedPart> { new(Solid(0.9, trunk), ValueState.Standard) }, new List<LinkedJoint>(), new List<double>());
        var feet = new List<GroundPoint>();
        foreach (var (x, side, down) in new[] { (-0.1, 1, 0.074), (0, -1, 0.074), (0.1, 1, 0.074), (-0.1, -1, 0.054), (0, 1, 0.054), (0.1, -1, 0.054) })
        {
            // Along each bar, up, and the axis of its joint.
            var leg = side > 0 ? new UnitQuaternion(0.5, 0.5, 0.5, 0.5) : new UnitQuaternion(0.5, 0.5, -0.5, -0.5);
            var first = parts.Count;
            Bar(0.02, 0.4 / 30, 0, new(new(x, side * 0.06, 0), NoTurn), new(default, new(leg.W, -leg.X, -leg.Y, -leg.Z)), 0);
            var far = Math.Sqrt(0.04 * 0.04 + down * down);
            Bar(0.05, 1.0 / 30, first, new(new(0.02, 0, 0), NoTurn), new(default, NoTurn), Math.Acos((0.0025 + far * far - 0.0064) / (0.1 * far)) - Math.Atan2(down, 0.04));
            Bar(0.08, 1.6 / 30, first + 1, new(new(0.05, 0, 0), NoTurn), new(default, NoTurn), Math.Acos((0.0025 + 0.0064 - far * far) / 0.008) - Math.PI);
            feet.Add(new($"foot {feet.Count}", new(0, first + 2), new(0.08, 0, 0), 0.006, Floor, floor, ValueState.Standard));
        }
        var linked = new LinkedParts(parts, joints, 0, new(new(0, 0, 0.08), NoTurn), Weight);
        return (new([new(linked, true)], [.. feet, .. Corners(0, trunk, Floor, floor), .. Corners(0, trunk, Floor, floor, 1)],
            [.. joints.Select((_, i) => new GroundJoint(0, i, friction, null, ValueState.Standard))]), [.. pose]);

        void Bar(double length, double mass, int parent, JointFrame inParent, JointFrame inChild, double value)
        {
            joints.Add(new($"joint {joints.Count}", JointKind.Pivot, parent, parts.Count, inParent, inChild));
            parts.Add(new(Solid(mass, new(length, bar, bar), new(length / 2, 0, 0)), ValueState.Standard));
            pose.Add(value);
        }
    }

    public static Vector3D Place(GroundState state, int group = 0) => state.Groups[group].Base.Position;

    // Steps of one size, with no second run. Read sees each piece. The state at the end.
    public static GroundState Run(GroundStep motion, GroundState state, double duration, int steps, Func<GroundPiece, bool>? read = null)
    {
        var start = state.Time;
        for (var i = 1; i <= steps; i++)
        {
            foreach (var piece in motion.Next(state, start + duration * i / steps, out var fault) ?? throw new InvalidOperationException($"step {i} of {steps}: {fault}"))
            {
                state = piece.End;
                if (read is not null && !read(piece))
                    return state;
            }
        }
        return state;
    }

    // The largest move of the trunk of the robot, in mm, or the time in s when it touches the floor (GND-34).
    public static (double Move, double? Touches) Release(double friction, double duration, int steps)
    {
        var (motion, pose) = Robot(friction);
        var (move, touches) = (0.0, default(double?));
        var start = motion.Start([pose]);
        Run(motion, start, duration, steps, piece =>
        {
            move = Math.Max(move, 1000 * (Place(piece.End) - Place(start)).Length());
            if (piece.End.Contacts.Skip(6).Any(contact => contact.IsClosed))
                touches = piece.End.Time;
            return touches is null;
        });
        return (move, touches);
    }

    // The largest move of the blocks of a stack in 1 s, in mm (GND-09).
    public static double StackMove(int steps, double duration, double degrees, params double[] masses)
    {
        var motion = Stack(degrees, masses);
        var start = motion.Start([.. masses.Select(_ => Array.Empty<double>())]);
        var move = 0.0;
        Run(motion, start, duration, steps, piece =>
        {
            for (var i = 0; i < masses.Length; i++)
                move = Math.Max(move, 1000 * (Place(piece.End, i) - Place(start, i)).Length());
            return true;
        });
        return move;
    }
}
