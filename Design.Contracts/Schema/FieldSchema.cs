namespace Design.Contracts.Schema;

// Per ADR-0013 §2. V1 vocabulary for Type:
// "string", "integer", "number", "boolean", "object", "array", "guid", "datetime".
// Nested object/array shape (item type, properties) is deferred until a
// command needs it.
//
// ADR-0060: a number or an integer parameter of a command or of a query declares its unit kind, in Unit or in
// UnitBy and not in both. The unit is metadata only: no host converts a value, and
// nothing new enters the log. The wire does not write an absent member.
//
// ADR-0885: Above and AtLeast are the bound of a number. The CommandBus refuses a value that is not finite, that is not above
// Above or that is below AtLeast, with E-GEOM-INVALID-PARAM, before the handler runs.
public sealed record FieldSchema(string Type, bool Required = false, string? Unit = null, UnitByField? UnitBy = null, double? Above = null, double? AtLeast = null);

// ADR-0060 item 3: the unit of a number that depends on the value of a string
// parameter of the same command. Units gives the unit for each value of Field; a
// value that is not in the map takes no number.
public sealed record UnitByField(string Field, IReadOnlyDictionary<string, string> Units);

// ADR-0060 item 2: the unit vocabulary. A client shows Length with the length unit
// of the document, and a pair Cosine and Sine as one angle.
public static class UnitKinds
{
    // A length in the length unit of the document.
    public const string Length = "length";

    // A position or a size on an image, in pixels.
    public const string Pixel = "pixel";

    // A length for one pixel of an image.
    public const string Scale = "scale";

    // The cosine of an angle.
    public const string Cosine = "cosine";

    // The sine of an angle.
    public const string Sine = "sine";

    // -1 or 1.
    public const string Sign = "sign";

    // The unit that the kind of the constraint gives, through the map of AddSketchConstraint.
    public const string ConstraintValue = "constraint-value";

    // A component of a direction, with no unit (finding E141 of the codebase review of 2026-11-05 (b), TASK-0192).
    public const string Direction = "direction";

    // A count of items, with no unit, as the count of the entries of a part (ADR-0071 item 3, TASK-0202).
    public const string Count = "count";

    // A component of the quaternion of a turn, with no unit. A client shows the four components of one command as one
    // turn (ADR-0112 item 2, TASK-0335).
    public const string Quaternion = "quaternion";

    // ADR-0226 item 3 (phase P13a, TASK-0538): the value of a requirement, in the unit that its parameter "unit" gives: mm,
    // mm2, mm3, deg, g, N, or no unit.
    public const string RequirementValue = "requirement-value";

    // ADR-0287 item 1 (TASK-0635, R-0053): a volume, in the cube of the length unit of the document, as the volume of GetMassProperties.
    public const string Volume = "volume";

    // ADR-0604 item 7 (row B2.1, TASK-1205): the kinds that the calculations need. Each one has one fixed unit, which its comment gives.
    // g
    public const string Mass = "mass";

    // N
    public const string Force = "force";

    // A number with no unit, for example a factor.
    public const string Ratio = "ratio";

    // MPa
    public const string Pressure = "pressure";

    // kg/m3
    public const string Density = "density";

    // kg.m2
    public const string Inertia = "inertia";

    // s
    public const string Time = "time";

    // N.m
    public const string Torque = "torque";

    // mm/s
    public const string Speed = "speed";

    // Turns a minute, 1/min
    public const string TurnSpeed = "turn-speed";

    // m/s2
    public const string Acceleration = "acceleration";

    // Degrees Celsius, C
    public const string Temperature = "temperature";

    // V
    public const string Voltage = "voltage";

    // A
    public const string Current = "current";

    // ohm
    public const string Resistance = "resistance";

    // Ah
    public const string Charge = "charge";

    // W
    public const string Power = "power";

    public static IReadOnlyList<string> All { get; } =
    [
        Length, Pixel, Scale, Cosine, Sine, Sign, ConstraintValue, Direction, Count, Quaternion, RequirementValue, Volume,
        Mass, Force, Ratio, Pressure, Density, Inertia, Time, Torque, Speed, TurnSpeed, Acceleration, Temperature, Voltage, Current, Resistance,
        Charge, Power,
    ];
}
