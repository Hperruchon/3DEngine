using System.Globalization;
using Design.Contracts.Data;
using Design.Contracts.Joints;
using Design.Core.Mechanics;
using Design.Core.Queries;
using Design.Values;

namespace Client.App.Ui;

// Row S3.7 (TASK-1682): the values and the words of a motor, a spring and a transmission, in the language of the window. A number keeps the unit of its sheet.
internal sealed class DriveWords(WindowTexts texts)
{
    // The three origins that a person can give to a number, from the weakest one, and the text of each.
    public static readonly string[] Origins = ["supposed", "sheet", "measured"];

    // The key of the spread that the person types, in percent. It gives the low and the high side of each value, and it is no value of the sheet.
    public const string Spread = "spread";

    // The values of a motor that a person reads and types, with the unit of the pad: first those that the check of a motion needs, then the rare ones.
    // Each other value stays in the sheet.
    public static readonly (string Key, string Unit)[] MotorValues =
        [("stallTorque", "N.m"), ("stallAmps", "A"), ("freeSpeed", "1/min"), ("freeAmps", "A"), ("ratedTorque", "N.m"),
            ("gearRatio", "1"), ("gearLimit", "N.m"), ("rotorInertia", "kg.mm2"), ("holdFriction", "N.m"), ("slideFriction", "N.m"), ("play", "deg")];

    public static readonly (string Key, string Unit)[] RareMotorValues = [("ratedAmps", "A"), ("shortTorque", "N.m"), ("shortTime", "s")];

    public static (string Key, string Unit)[] SpringValues(bool turns) => turns ? [("turnStiffness", "N.m/rad"), ("largestTorque", "N.m")] : [("stiffness", "N/mm"), ("largestForce", "N")];

    public static (string Key, string Unit)[] TransmissionValues(bool turns) => [("eta", "%"), ("etaBack", "%"), turns ? ("turnPlay", "deg") : ("play", "mm")];

    public static Verdict Of(string word) => word == MechanicsWords.Depends ? Verdict.Depends : Verdict.NotVerified;

    public static string Number(double value) => WindowTexts.Number(value.ToString("0.####", CultureInfo.InvariantCulture));

    // The unit of a value that a person types. Each one is in this list.
    public static string Unit(string unit) => Known(unit) ?? string.Empty;

    private static string? Known(string unit) => unit switch
    {
        "N.m" => "N·m",
        "N" => "N",
        "A" => "A",
        "MPa" => WindowTexts.Say("drive.unit.pressure"),
        // The font of the window has no raised 3.
        "kg/m3" or "kg/m³" => WindowTexts.Say("drive.unit.density"),
        "C" or "°C" => "°C",
        "V" => "V",
        "%" => "%",
        "deg" => "°",
        "deg/s" => "°/s",
        "mm" => WindowTexts.Say("drive.unit.mm"),
        "N/mm" => WindowTexts.Say("drive.unit.stiffness"),
        "N.m/rad" => WindowTexts.Say("drive.unit.turn-stiffness"),
        "1/min" => WindowTexts.Say("drive.rpm"),
        "s" => "s",
        "kg.mm2" => WindowTexts.Say("drive.unit.inertia"),
        "1" => string.Empty,
        _ => null,
    };

    public string Name(string key) => texts.Get(key switch
    {
        "model" => "drive.model",
        "stallTorque" => "drive.stall-torque",
        "stallAmps" => "drive.stall-amps",
        "freeSpeed" => "drive.free-speed",
        "freeAmps" => "drive.free-amps",
        "ratedTorque" => "drive.rated-torque",
        "gearRatio" => "drive.gear-ratio",
        "gearLimit" => "drive.gear-limit",
        "rotorInertia" => "drive.rotor-inertia",
        "holdFriction" => "drive.hold-friction",
        "slideFriction" => "drive.slide-friction",
        "ratedAmps" => "drive.rated-amps",
        "shortTorque" => "drive.short-torque",
        "shortTime" => "drive.short-time",
        "stiffness" or "turnStiffness" => "drive.stiffness",
        "largestForce" => "drive.largest-force",
        "largestTorque" => "drive.largest-torque",
        "eta" => "drive.eta",
        "etaBack" => "drive.eta-back",
        _ => "drive.play",
    });

    public string Shown(DataValue? value)
    {
        if (value is null || (value.Value ?? value.Low ?? value.High) is null)
            return texts.Get("drive.no-value");
        var number = value.Value ?? (value.Low is null ? $"≤ {value.High}" : value.High is null ? $"≥ {value.Low}" : FitCard.With(texts.Get("drive.between"), value.Low, value.High));
        return $"{WindowTexts.Number(number)} {Known(value.Unit) ?? value.Unit}".TrimEnd();
    }

    // The condition, the state, then the source: « à 7,4 V · Fiche · Specification STS3215 ».
    public string From(DataValue value) => string.Join(" · ", new[]
    {
        value.Condition is { } condition ? FitCard.With(texts.Get("drive.at"), WindowTexts.Number(condition)) : null, State(value.State), value.Source,
    }.Where(part => part is not null));

    public string State(string state) => texts.Get(state switch
    {
        "supposed" => "drive.supposed",
        "chosen" => "drive.chosen",
        "typed" => "drive.typed",
        "measured" => "drive.measured",
        "published" => "drive.published",
        "sheet" => "drive.sheet",
        "standard" => "drive.standard",
        "checked" => "drive.checked",
        "unconfirmed" => "drive.unconfirmed",
        _ => "drive.unknown",
    });

    public string Why(string reason) => texts.Get(reason switch
    {
        MechanicsWords.NoExactModel => "drive.why.model",
        MechanicsWords.NoVoltage => "drive.why.voltage",
        MechanicsWords.NoRatedTorque => "drive.why.rated",
        MechanicsWords.NeedsLead => "drive.why.lead",
        MechanicsWords.NoStiffness => "drive.why.stiffness",
        MechanicsWords.NoEfficiency => "drive.why.eta",
        MechanicsWords.NoBackEfficiency => "drive.why.eta-back",
        MechanicsWords.NoPlay => "drive.why.play",
        MechanicsWords.Waiting => "drive.why.waiting",
        MechanicsWords.ComponentRemoved => "drive.why.component",
        MechanicsWords.Unconfirmed => "drive.why.unconfirmed",
        MechanicsWords.Supposed => "drive.why.supposed",
        MechanicsWords.NoSides => "drive.why.sides",
        _ => "drive.why.other",
    });

    public string Kind(string kind) => texts.Get(kind switch
    {
        TransmissionKinds.Screw => "drive.screw",
        TransmissionKinds.Rack => "drive.rack",
        TransmissionKinds.Worm => "drive.worm",
        TransmissionKinds.Gear => "drive.gear",
        TransmissionKinds.Belt => "drive.belt",
        _ => "drive.other-kind",
    });

    // The names of the sizes of a kind, their unit, and the numbers that the pad shows first (screens.md 2.2).
    public (string First, string? Second, string Unit, double One, double Two) Sizes(string kind) => kind switch
    {
        TransmissionKinds.Screw => (texts.Get("drive.size.lead"), null, WindowTexts.Say("drive.unit.mm"), 8, 0),
        TransmissionKinds.Rack => (texts.Get("drive.size.pinion"), null, WindowTexts.Say("drive.unit.mm"), 20, 0),
        TransmissionKinds.Worm => (texts.Get("drive.size.threads"), texts.Get("drive.size.wheel"), string.Empty, 1, 30),
        TransmissionKinds.Gear => (texts.Get("drive.size.first"), texts.Get("drive.size.second"), string.Empty, 20, 40),
        _ => (texts.Get("drive.size.motor-pulley"), texts.Get("drive.size.driven-pulley"), WindowTexts.Say("drive.unit.mm"), 20, 40),
    };

    public static string Place(JointValue value, bool turns) => turns ? WindowTexts.Number(TurnHandle.Text(value)) : $"{Number(value.Distance)} {WindowTexts.Say("drive.unit.mm")}";
}
