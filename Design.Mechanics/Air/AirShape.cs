namespace Design.Mechanics.Air;

// What the high estimate of the air needs from the shape of a part: its whole surface in m2, and the corners of its box in the frame of the part, in m.
public sealed record AirShape(double Surface, IReadOnlyList<Vector3D> Corners)
{
    // The longest way of the air along the part: the diagonal of the box.
    public double Length { get; } = Corners.Max(corner => (corner - Corners[0]).Length());

    public Vector3D Middle { get; } = Corners.Aggregate(default(Vector3D), (sum, corner) => sum + corner) * (1.0 / Corners.Count);

    // The high estimate of the force of the air on a closed shape, in N (section 15 of the sheet): the largest pressure on the half of the surface, the
    // friction of a rough skin, the friction of a slow motion, and the air that the part must carry with it and that lifts it. It is an estimate and not a proof.
    // Speed      the largest speed of a point of the part in the air, in m/s.
    // Acceleration  the largest one of a point of the part, in m/s2.
    public double HighForce(MediumAtPoint air, double speed, double acceleration)
    {
        var half = Surface / 2;
        var carried = air.Density * half * Math.Sqrt(half) * (FreeFall.Gravity + acceleration);
        if (!(speed > 0))
            return carried;
        var skin = 1.328 / Math.Sqrt(air.Density * speed * Length / air.Viscosity) + 0.01;
        return air.Density * speed * speed / 2 * (2.1 * half + skin * Surface) + 3 * Math.PI * air.Viscosity * speed * Length + carried;
    }
}
