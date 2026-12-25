using Design.Mechanics;

namespace Design.Tests.Mechanics.Ground;

// The row of random shocks of the case GND-19: one to three blocks that hit each other or the floor at one to four places. eng/long-cases compiles
// this file too.
internal sealed class RandomShocks
{
    private const long Modulus = 2147483647;

    // The last number of the row. The case gives it after some shocks.
    public long State { get; private set; } = 1088497718;

    public TouchingBodies Next()
    {
        var shock = new TouchingBodies();
        var bodies = 1 + Whole(3);
        var places = 1 + Whole(4);
        var shapes = new List<(Vector3D Size, UnitQuaternion Turn)>();
        for (var i = 0; i < bodies; i++)
        {
            var mass = 0.1 / (0.01 + 0.99 * Unit());
            Vector3D size = new(0.02 + 0.18 * Unit(), 0.02 + 0.18 * Unit(), 0.02 + 0.18 * Unit());
            var turn = Turn(Signed(), Signed(), Signed(), Signed());
            shock.Bodies.Add(TouchingBodies.Block(mass, size, turn, Three() * 4.43, Three() * 20));
            shapes.Add((size, turn));
        }
        for (var i = 0; i < places; i++)
        {
            var (body, other) = (Whole(bodies), Whole(bodies));
            if (other == body)
                other = -1;
            var normal = Three();
            normal = normal.Dot(normal) < 0.01 ? new(0, 0, 1) : normal.Unit();
            var (arm, otherArm) = (Three(), Three());
            shock.Places.Add(new(body, other, normal, Arm(shapes[body], arm), other < 0 ? default : Arm(shapes[other], otherArm), 1.5 * Unit()));
            // The bounce of the place. The row S7.9 uses it.
            Unit();
        }
        return shock;
    }

    private static Vector3D Arm((Vector3D Size, UnitQuaternion Turn) shape, Vector3D part)
        => shape.Turn * new Vector3D(part.X * shape.Size.X / 2, part.Y * shape.Size.Y / 2, part.Z * shape.Size.Z / 2);

    private static UnitQuaternion Turn(double w, double x, double y, double z)
    {
        var length = Math.Sqrt(w * w + x * x + y * y + z * z);
        return length < 0.1 ? new(1, 0, 0, 0) : new(w / length, x / length, y / length, z / length);
    }

    private double Unit()
    {
        State = 48271 * State % Modulus;
        return (double)State / Modulus;
    }

    private double Signed() => 2 * Unit() - 1;

    private Vector3D Three() => new(Signed(), Signed(), Signed());

    private int Whole(int count) => (int)(count * Unit());
}
