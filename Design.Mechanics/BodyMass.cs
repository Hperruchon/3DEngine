namespace Design.Mechanics;

// The mass of one body, or of some bodies that move as one, in kg, m and kg.m2 (docs/design/sheets/pieces-reliees.md, section 3.4). Inertia is
// about Centre, along the axes of the frame of Centre, and with the signs of SymmetricMatrix.
public readonly record struct BodyMass(double Mass, Vector3D Centre, SymmetricMatrix Inertia)
{
    // The same body in another frame: the turn about the origin first, then the move. BodyMotion gives the two for the world.
    public BodyMass MovedBy(UnitQuaternion turn, Vector3D move) => new(Mass, turn * Centre + move, Inertia.TurnedBy(turn));

    // The inertia about another point than the centre: I + m (d . d 1 - d dT).
    public SymmetricMatrix InertiaAbout(Vector3D point)
    {
        var d = Centre - point;
        return Inertia + new SymmetricMatrix(d.Y * d.Y + d.Z * d.Z, d.X * d.X + d.Z * d.Z, d.X * d.X + d.Y * d.Y, -(d.X * d.Y), -(d.X * d.Z), -(d.Y * d.Z)) * Mass;
    }

    // Two bodies that move as one, in one frame. The low side of a mass can be 0: two such bodies keep the centre of the left one, and any point is right.
    public static BodyMass operator +(BodyMass left, BodyMass right)
    {
        var mass = left.Mass + right.Mass;
        var centre = mass > 0 ? left.Centre + (right.Centre - left.Centre) * (right.Mass / mass) : left.Centre;
        return new(mass, centre, left.InertiaAbout(centre) + right.InertiaAbout(centre));
    }
}
