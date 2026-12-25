namespace Design.Mechanics;

// The air or the water around the machine (ADR-0801 item 7). A source of the air reads it. Nothing calculates the air today
// (docs/limits.md).
public interface IMedium
{
    // The point is in the world, in m. The time is in s.
    MediumAtPoint At(Vector3D point, double time);
}

// Density in kg/m3, viscosity in Pa.s, and the velocity of the medium in the world in m/s: the wind.
public readonly record struct MediumAtPoint(double Density, double Viscosity, Vector3D Velocity);
