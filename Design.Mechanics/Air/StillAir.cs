namespace Design.Mechanics.Air;

// Air with no wind (docs/design/sheets/autres-fabrications-et-air.md, sections 9 and 15). The density is that of dry air, and the viscosity is that of 15 degrees C.
// The pressure is in Pa and the temperature in degrees C.
public sealed class StillAir(double pressure, double celsius) : IMedium
{
    private const double GasConstant = 287.05;
    private const double ZeroCelsius = 273.15;
    private const double Viscosity = 1.81e-5;

    // The heaviest air of the sheet: 0 degrees C, with a high pressure at the level of the sea.
    public static readonly StillAir Heaviest = new(103_000, 0);

    private readonly double density = pressure / (GasConstant * (celsius + ZeroCelsius));

    public MediumAtPoint At(Vector3D point, double time) => new(density, Viscosity, default);
}
