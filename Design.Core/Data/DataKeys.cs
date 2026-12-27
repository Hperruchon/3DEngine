using Design.Contracts.Data;

namespace Design.Core.Data;

// ADR-0604 item 4 (row B2.1, TASK-1205): the closed list of the keys of each family of data sheets. A family with no line here is refused: the
// row that brings the first sheet of a family adds its lines, and the reader of the members that only this family has.
internal static class DataKeys
{
    // The numbers that a key takes.
    internal enum Range
    {
        AboveZero,
        ZeroOrMore,
        Each,

        // A tolerance grade of ISO 286 from 6 to 14. The app has the widths of these grades only.
        Grade,

        // Above 0 and at most 1: the part of a work that goes through.
        Part,

        // At most 1, and also 0 or less: the part that comes back. At 0 or less, a load cannot move the driver.
        PartBack,
    }

    // Unit is one unit of the dimension of the key. The range is for the number in this unit. Unit is null for a key whose value is a text.
    // Words is the closed list of the texts of the key, or null when each text is permitted.
    internal sealed record Rule(string? Unit, Range Range = Range.AboveZero, string[]? Words = null);

    private static readonly Dictionary<string, Dictionary<string, Rule>> Families = new(StringComparer.Ordinal)
    {
        [DataSheetRecord.Material] = new(StringComparer.Ordinal)
        {
            ["density"] = new("kg/m3"),
            ["stiffnessInPlane"] = new("MPa"),
            ["stiffnessAcross"] = new("MPa"),
            ["stiffnessBending"] = new("MPa"),
            ["strengthInPlane"] = new("MPa"),
            ["strengthAcross"] = new("MPa"),
            ["strengthSlip"] = new("MPa"),
            ["sideContraction"] = new("1"),
            ["loadFactor"] = new("1"),
            ["partFactor"] = new("1"),
            ["strainMany"] = new("1"),
            ["strainBreak"] = new("1"),
            ["moistureLow"] = new("1", Range.ZeroOrMore),
            ["moistureHigh"] = new("1", Range.ZeroOrMore),
            ["shrinkTangential"] = new("1", Range.ZeroOrMore),
            ["shrinkRadial"] = new("1", Range.ZeroOrMore),
            ["shrinkAlong"] = new("1", Range.ZeroOrMore),
            // In kelvins, so a temperature below the freezing point of water is permitted.
            ["softening"] = new("K"),
            ["useUpTo"] = new("K"),
            // Some materials become shorter when they are warm.
            ["expansion"] = new("1/K", Range.Each),
            ["colour"] = new(null),
        },
        // Row B5.4 (TASK-1207): the catch reads the friction. Row S7.5 (TASK-1632): the floor reads the two.
        [DataSheetRecord.SurfacePair] = new(StringComparer.Ordinal)
        {
            ["friction"] = new("1", Range.ZeroOrMore),
            ["bounce"] = new("1", Range.ZeroOrMore),
        },
        // ADR-0610 item 3 (row B7.1, TASK-1216): the keys of a print. The four measured numbers are the errors of the sizes that a person measured, so
        // they can be below 0. B15.1 brings the keys of the other processes.
        [DataSheetRecord.Process] = new(StringComparer.Ordinal)
        {
            ["gradeBestInside"] = new("1", Range.Grade),
            ["gradeBestOutside"] = new("1", Range.Grade),
            ["gradeWorstInside"] = new("1", Range.Grade),
            ["gradeWorstOutside"] = new("1", Range.Grade),
            ["insideLow"] = new("mm", Range.Each),
            ["insideHigh"] = new("mm", Range.Each),
            ["outsideLow"] = new("mm", Range.Each),
            ["outsideHigh"] = new("mm", Range.Each),
            ["firstLayer"] = new("mm"),
            ["layer"] = new("mm"),
            ["line"] = new("mm"),
            ["minWall"] = new("mm"),
            ["lipDrop"] = new("mm", Range.ZeroOrMore),
            ["plateX"] = new("mm"),
            ["plateY"] = new("mm"),
            ["plateZ"] = new("mm"),
            ["cornerX"] = new("mm", Range.ZeroOrMore),
            ["cornerY"] = new("mm", Range.ZeroOrMore),
        },
        // ADR-0807 item 1 (row S3.2, TASK-1626): the keys of a motor, a servo and a stepper, for mechanics and for electricity. The torques and the speed are
        // those of the output shaft, after the gears and their friction. A value that is good for one voltage has the condition "7.4 V".
        [DataSheetRecord.Component] = new(StringComparer.Ordinal)
        {
            ["voltsLow"] = new("V"),
            ["voltsHigh"] = new("V"),
            // The row of one voltage: nothing moves, then nothing resists.
            ["stallTorque"] = new("N.m"),
            ["stallAmps"] = new("A"),
            ["freeSpeed"] = new("deg/s"),
            ["freeAmps"] = new("A"),
            // What the maker permits with no end.
            ["ratedTorque"] = new("N.m"),
            ["ratedAmps"] = new("A"),
            // The current with power and no order.
            ["idleAmps"] = new("A", Range.ZeroOrMore),
            ["windingOhms"] = new("ohm"),
            ["torquePerAmp"] = new("N.m/A"),
            // What the motor can give for a short time.
            ["shortTorque"] = new("N.m"),
            ["shortTime"] = new("s"),
            // The motor cuts itself above this part of its stall torque for this time, and it then keeps a part. A person can change the three numbers in a servo.
            ["protectionPart"] = new("1"),
            ["protectionTime"] = new("s"),
            ["protectionKept"] = new("1", Range.ZeroOrMore),
            ["protectionAmps"] = new("A"),
            ["protectionAmpsTime"] = new("s"),
            // The turns of the motor for one turn of the output, and the torque that breaks the gears.
            ["gearRatio"] = new("1"),
            ["gearLimit"] = new("N.m"),
            // At the shaft of the motor, before the gears.
            ["rotorInertia"] = new("kg.m2"),
            // At the output with no power: the torque that starts it, and the one that keeps it in motion.
            ["holdFriction"] = new("N.m", Range.ZeroOrMore),
            ["slideFriction"] = new("N.m", Range.ZeroOrMore),
            ["step"] = new("deg"),
            ["play"] = new("deg", Range.ZeroOrMore),
            ["mass"] = new("g"),
        },
        // ADR-0807 item 2. The keys with "turn" are for a pivot, and the others are for a slider.
        [DataSheetRecord.Spring] = new(StringComparer.Ordinal)
        {
            ["stiffness"] = new("N/m"),
            ["damping"] = new("N.s/m", Range.ZeroOrMore),
            ["largestForce"] = new("N"),
            ["freeLength"] = new("mm"),
            ["turnStiffness"] = new("N.m/rad"),
            ["turnDamping"] = new("N.m.s/rad", Range.ZeroOrMore),
            ["largestTorque"] = new("N.m"),
        },
        // ADR-0807 item 3. The play is the one of the driven joint.
        [DataSheetRecord.Transmission] = new(StringComparer.Ordinal)
        {
            ["eta"] = new("1", Range.Part),
            ["etaBack"] = new("1", Range.PartBack),
            ["play"] = new("mm", Range.ZeroOrMore),
            ["turnPlay"] = new("deg", Range.ZeroOrMore),
        },
        // ADR-0873 (row B11.2, TASK-1731): the condition starts with the size ("M4", "M4, fine"). For "length" of a screw it is the length that a person orders.
        [DataSheetRecord.Fastener] = new(StringComparer.Ordinal)
        {
            ["diameter"] = new("mm"),
            ["head"] = new("mm"),
            ["bearingFace"] = new("mm"),
            ["height"] = new("mm"),
            ["key"] = new("mm"),
            ["keyDepth"] = new("mm"),
            ["drive"] = new(null),
            ["pitch"] = new("mm"),
            ["core"] = new("mm"),
            ["length"] = new("mm"),
            ["flats"] = new("mm"),
            ["corners"] = new("mm"),
            ["hole"] = new("mm"),
            ["outside"] = new("mm"),
            ["thickness"] = new("mm"),
            ["wall"] = new("mm"),
        },
        // The condition is the size of the key.
        [DataSheetRecord.Tool] = new(StringComparer.Ordinal)
        {
            ["armShort"] = new("mm"),
            ["armLong"] = new("mm"),
        },
    };

    // ADR-0807 item 1 (row S3.2, TASK-1626): the kinds of a component that have the keys of the family "component".
    public static readonly string[] MotorKinds = ["motor", "servo", Stepper];

    public const string Stepper = "stepper";

    public const string PinMap = "pinMap";

    // ADR-0812 item 5 (row S5.5, TASK-1634): the keys of the other kinds of a component. A kind that is not here is refused: row S9.5 brings the parts of a board.
    private static readonly Dictionary<string, Dictionary<string, Rule>> Kinds = new(StringComparer.Ordinal)
    {
        ["battery"] = new(StringComparer.Ordinal)
        {
            ["voltsFull"] = new("V"),
            ["voltsNominal"] = new("V"),
            ["voltsEmpty"] = new("V"),
            ["ohmLow"] = new("ohm"),
            ["ohmHigh"] = new("ohm"),
            // The condition is the current that gives this charge.
            ["capacityAh"] = new("Ah"),
            ["ampsLong"] = new("A"),
            // The protection of the battery opens above this current for this time.
            ["tripAmps"] = new("A"),
            ["tripSeconds"] = new("s"),
            ["cutOffVolts"] = new("V"),
        },
        ["supply"] = new(StringComparer.Ordinal)
        {
            ["voltsLow"] = new("V"),
            ["voltsHigh"] = new("V"),
            ["ampsRated"] = new("A"),
            ["ampsLimitMax"] = new("A"),
            ["takesCurrentBack"] = new(null, Words: ["yes", "no"]),
        },
        ["regulator"] = new(StringComparer.Ordinal)
        {
            ["type"] = new(null, Words: ["linear", "switching"]),
            ["voltsOutLow"] = new("V"),
            ["voltsOutHigh"] = new("V"),
            ["ampsOutMax"] = new("A"),
            ["dropVolts"] = new("V"),
            ["efficiencyLow"] = new("1", Range.Part),
            ["ownAmps"] = new("A", Range.ZeroOrMore),
        },
        ["driver"] = new(StringComparer.Ordinal)
        {
            ["ohmPath"] = new("ohm"),
            ["ampsLong"] = new("A"),
            ["ampsPeak"] = new("A"),
            ["logicAmps"] = new("A", Range.ZeroOrMore),
            ["holdOffVolts"] = new("V"),
        },
        ["card"] = Load(),
        ["sensor"] = Load(),
        ["switch"] = new(StringComparer.Ordinal)
        {
            ["ohmMax"] = new("ohm"),
            ["ampMax"] = new("A"),
            ["ampMin"] = new("A"),
            ["voltsMax"] = new("V"),
        },
        ["fuse"] = new(StringComparer.Ordinal)
        {
            ["amps"] = new("A"),
            ["voltsMax"] = new("V"),
            ["breakingAmps"] = new("A"),
            ["ohmCold"] = new("ohm"),
            ["voltsAtRating"] = new("V"),
        },
        ["wire"] = Wire(),
        ["cable"] = Wire(),
        // The numbers of a plug are in its list "connectors".
        ["connector"] = new(StringComparer.Ordinal),
    };

    // The gate of the diagnostic codes refuses the text of the watt alone: it is also the first letter of the code of a warning.
    private static string Watt => "K/W"[2..];

    private static Dictionary<string, Rule> Load() => new(StringComparer.Ordinal)
    {
        ["amps"] = new("A", Range.ZeroOrMore),
        ["watts"] = new(Watt, Range.ZeroOrMore),
    };

    private static Dictionary<string, Rule> Wire() => new(StringComparer.Ordinal)
    {
        ["ohmPerMetre20"] = new("ohm/m"),
        ["coreMm2"] = new("mm2"),
        ["coreDiameter"] = new("mm"),
        ["outerDiameter"] = new("mm"),
        ["insulationCelsius"] = new("C"),
        ["bendRadius"] = new("mm"),
        ["twistMax"] = new("deg/m"),
        [PinMap] = new(null),
    };

    // ADR-0610 item 4 (row B7.1, TASK-1216): the features of the list "errors" of a process. A length has a half width in mm, and a bend has one in
    // degrees.
    private static readonly Dictionary<string, Rule> Features = new(StringComparer.Ordinal)
    {
        ["outside"] = new("mm"),
        ["inside"] = new("mm"),
        ["hole"] = new("mm"),
        ["thickness"] = new("mm"),
        ["depth"] = new("mm"),
        ["bendToEdge"] = new("mm"),
        ["angle"] = new("deg"),
    };

    public static IEnumerable<string> FeatureNames => Features.Keys;

    // The rule of a feature, or null for one that is not in the list.
    public static Rule? Feature(string? name) => name is null ? null : Features.GetValueOrDefault(name);

    public static IEnumerable<string> FamilyNames => Families.Keys;

    public static IEnumerable<string> KindNames => MotorKinds.Concat(Kinds.Keys);

    // ADR-0812 item 5: the name of the list of the keys of a sheet. It is the family, or the kind of a component that is no motor.
    public static string ListOf(string family, string? kind) => family == DataSheetRecord.Component && kind is not null && Kinds.ContainsKey(kind) ? kind : family;

    public static IEnumerable<string> Of(string list) => Rules(list).Keys;

    // The rule of a key, or null for a key that the list does not have.
    public static Rule? Of(string list, string key) => Rules(list).GetValueOrDefault(key);

    private static Dictionary<string, Rule> Rules(string list) => Families.GetValueOrDefault(list) ?? Kinds[list];
}
