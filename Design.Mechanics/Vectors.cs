using Design.Values;

namespace Design.Mechanics;

// The small maths of the motion (ADR-0801, docs/design/sheets/pieces-reliees.md, sections 3.2 to 3.7). Additions, subtractions, products,
// divisions and the square root only, so each platform gives the same bits.
public readonly record struct Vector3D(double X, double Y, double Z)
{
    public static Vector3D operator +(Vector3D left, Vector3D right) => new(left.X + right.X, left.Y + right.Y, left.Z + right.Z);

    public static Vector3D operator -(Vector3D left, Vector3D right) => new(left.X - right.X, left.Y - right.Y, left.Z - right.Z);

    public static Vector3D operator -(Vector3D vector) => new(-vector.X, -vector.Y, -vector.Z);

    public static Vector3D operator *(Vector3D vector, double factor) => new(vector.X * factor, vector.Y * factor, vector.Z * factor);

    public double Dot(Vector3D other) => X * other.X + Y * other.Y + Z * other.Z;

    public Vector3D Cross(Vector3D other) => new(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);

    public double Length() => Math.Sqrt(Dot(this));

    // The same direction with the length 1. A vector of length 0 has none. The two limits stay far from the lengths whose squares lose digits.
    public Vector3D Unit()
    {
        var length = Length();
        if (!(length > 1e-100 && length < 1e100))
            throw new InvalidOperationException("The vector has no direction: its length is 0, too small, too large or not a number.");
        return new(X / length, Y / length, Z / length);
    }
}

// A symmetric 3x3 matrix. The factor L D LT of the step needs a symmetric sum, so this type holds symmetric matrices only. Each field is the
// number of the matrix: XY of an inertia is minus the sum of mass times x times y.
public readonly record struct SymmetricMatrix(double XX, double YY, double ZZ, double XY, double XZ, double YZ)
{
    public static SymmetricMatrix operator +(SymmetricMatrix left, SymmetricMatrix right) => new(
        left.XX + right.XX, left.YY + right.YY, left.ZZ + right.ZZ, left.XY + right.XY, left.XZ + right.XZ, left.YZ + right.YZ);

    public static SymmetricMatrix operator *(SymmetricMatrix matrix, double factor) => new(
        matrix.XX * factor, matrix.YY * factor, matrix.ZZ * factor, matrix.XY * factor, matrix.XZ * factor, matrix.YZ * factor);

    public static Vector3D operator *(SymmetricMatrix matrix, Vector3D vector) => new(
        matrix.XX * vector.X + matrix.XY * vector.Y + matrix.XZ * vector.Z,
        matrix.XY * vector.X + matrix.YY * vector.Y + matrix.YZ * vector.Z,
        matrix.XZ * vector.X + matrix.YZ * vector.Y + matrix.ZZ * vector.Z);

    // The matrix in the world, when this one is in the frame of a body and the turn puts the body in the world: R S RT.
    public SymmetricMatrix TurnedBy(UnitQuaternion turn)
    {
        // The three axes of the world in the frame of the body. They are the rows of R.
        var back = turn.Inverse();
        var x = back * new Vector3D(1, 0, 0);
        var y = back * new Vector3D(0, 1, 0);
        var z = back * new Vector3D(0, 0, 1);
        var (alongX, alongY, alongZ) = (this * x, this * y, this * z);
        return new(x.Dot(alongX), y.Dot(alongY), z.Dot(alongZ), x.Dot(alongY), x.Dot(alongZ), y.Dot(alongZ));
    }
}

// A turn as four numbers with the length 1. Another length gives a false place, and the default value has the length 0, so each product
// refuses them. A turn that comes from a file with few digits, or that the step carries through many instants, needs its length corrected first.
public readonly record struct UnitQuaternion(double W, double X, double Y, double Z)
{
    // The turn about an axis of any length, in rad. It is counterclockwise for an eye that the axis points at.
    public static UnitQuaternion About(Vector3D axis, double radians)
    {
        var (sine, cosine) = SineCosine.Of(radians / 2);
        var side = axis.Unit() * sine;
        return new(cosine, side.X, side.Y, side.Z);
    }

    // This turn after a time in which the body turns with one mean speed, in rad/s in the world: the one step of a turn of the whole program (the free machine
    // of S7.2, the ball joint of S11.7). With products and a square root only, it turns by 2 atan(x) in place of 2 x, with x = speed x time / 2. The difference
    // is 2 x^3 / 3, which is as small as the other errors of a step that takes its speeds at its middle. The length of the result is 1 again.
    public UnitQuaternion Turned(Vector3D turnRate, double time)
    {
        RefuseAnotherLength();
        var (x, y, z) = turnRate * (time / 2);
        var (w, i, j, k) = (W - x * X - y * Y - z * Z, X + x * W + y * Z - z * Y, Y + y * W + z * X - x * Z, Z + z * W + x * Y - y * X);
        var length = Math.Sqrt(w * w + i * i + j * j + k * k);
        return new(w / length, i / length, j / length, k / length);
    }

    // The two turns as one. The right one is the first: (left * right) * v is left * (right * v).
    public static UnitQuaternion operator *(UnitQuaternion left, UnitQuaternion right)
    {
        left.RefuseAnotherLength();
        right.RefuseAnotherLength();
        return new(
            left.W * right.W - left.X * right.X - left.Y * right.Y - left.Z * right.Z,
            left.W * right.X + left.X * right.W + left.Y * right.Z - left.Z * right.Y,
            left.W * right.Y - left.X * right.Z + left.Y * right.W + left.Z * right.X,
            left.W * right.Z + left.X * right.Y - left.Y * right.X + left.Z * right.W);
    }

    // The vector after the turn: v + 2 w (a x v) + 2 a x (a x v), with a = (X, Y, Z).
    public static Vector3D operator *(UnitQuaternion turn, Vector3D vector)
    {
        turn.RefuseAnotherLength();
        var side = new Vector3D(turn.X, turn.Y, turn.Z);
        var twice = side.Cross(vector) * 2;
        return vector + twice * turn.W + side.Cross(twice);
    }

    public UnitQuaternion Inverse() => new(W, -X, -Y, -Z);

    private void RefuseAnotherLength()
    {
        if (!(Math.Abs(W * W + X * X + Y * Y + Z * Z - 1) < 1e-9))
            throw new InvalidOperationException("The turn does not have the length 1.");
    }
}
