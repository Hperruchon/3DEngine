using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0809 item 4: the motors, the springs and the transmissions of the machine, from the records and the words of row S3.2. Each value that is absent is null and named.
internal static class MachineDrives
{
    public const string NoRotorInertia = "the sheet has no inertia of the rotor";
    public const string NoFriction = "the sheet has no friction";
    public const string NoGearRatio = "the sheet has no gear ratio";
    public const string NoStep = "the sheet does not say how far a stepper turns in one step";
    public const string NoGearLimit = "the sheet does not say which torque breaks the gears";
    public const string NoLargest = "the sheet does not say the largest effort of the spring";
    public const string UnknownValue = "a value of the sheet is written as unknown";
    public const string OtherCondition = "a value of the sheet is for another condition";
    public const string NoDamping = "the sheet has no damping for this kind of joint";

    // What can stop a motor or break it, with the unit of the numbers. An angle becomes rad.
    private static readonly (string Key, string Unit)[] Limits =
    [
        ("gearLimit", "N.m"), ("shortTorque", "N.m"), ("shortTime", "s"), ("protectionPart", "1"), ("protectionTime", "s"), ("protectionKept", "1"),
        ("protectionAmps", "A"), ("protectionAmpsTime", "s"), ("ratedAmps", "A"), ("play", "deg"), ("voltsLow", "V"), ("voltsHigh", "V"),
    ];

    // These do not change the motion: what the motor takes at rest, two other forms of its line, its step, which does not say if it follows,
    // its mass, which its body has, and the length of a spring, which its free place replaces.
    private static readonly string[] NotForHere =
        ["idleAmps", "windingOhms", "torquePerAmp", "step", "mass", "freeLength"];

    // The curve of a stepper takes the place of these. Its driver gives the rated current all the time, so this current is no limit of an effort.
    private static readonly string[] NotForStepper = ["stallTorque", "stallAmps", "freeSpeed", "freeAmps", "ratedAmps"];

    public static (List<MachineMotor> Motors, List<MachineSpring> Springs, List<MachineTransmission> Transmissions) Of(Document document, Func<Guid, int?> placeOf, Find find)
    {
        var (motors, springs, transmissions) = (new List<MachineMotor>(), new List<MachineSpring>(), new List<MachineTransmission>());
        IDocumentView view = document;
        foreach (var motor in GetSheetsQueryHandler.InLogOrder(document, view.Records<MotorRecord>().ToDictionary(motor => motor.Id)))
        {
            var entry = GetMotorsQueryHandler.Entry(document, motor);
            var read = new Values(entry.Values);
            if (placeOf(motor.JointId) is { } joint)
            {
                var sheet = DataSheetText.Read(DataSheetResults.Find(document, motor.SheetId)!.Text).Sheet!;
                var isStepper = sheet.Kind == DataKeys.Stepper;
                motors.Add(new(motor.Id, joint, motor.Reverse, isStepper, isStepper ? [.. MechanicsValues.Curves(sheet).Select(read.StepperPoint)] : [.. entry.Voltages.Select(read.Point)]));
                // With no voltage there is no point to read, and the word of the sheet says it.
                if (entry.Voltages.Count > 0)
                    read.NameTheRest(isStepper ? NotForStepper : []);
                Named(motor.Id, entry.Word, entry.Reasons, read);
            }
            else
            {
                find(MachineWords.NotInTheMachine, Verdict.NotVerified, [motor.Id, motor.JointId]);
            }
        }

        foreach (var spring in GetSheetsQueryHandler.InLogOrder(document, view.Records<SpringRecord>().ToDictionary(spring => spring.Id)))
        {
            var entry = GetSpringsQueryHandler.Entry(document, spring);
            var read = new Values(entry.Values);
            if (placeOf(spring.JointId) is { } joint)
            {
                var turns = JointKinds.Of(JointResults.Find(document, spring.JointId)!.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false);
                springs.Add(new(spring.Id, joint, turns ? Number(spring.FreePlace, "deg", "deg") * SineCosine.Degree : Number(spring.FreePlace, "mm", "m"),
                    turns ? read.Of("turnStiffness", "N.m/rad") : read.Of("stiffness", "N/m"),
                    turns ? read.Of("turnDamping", "N.m.s/rad", NoDamping) : read.Of("damping", "N.s/m", NoDamping),
                    turns ? read.Of("largestTorque", "N.m", NoLargest) : read.Of("largestForce", "N", NoLargest)));
                read.NameTheRest(turns ? ["stiffness", "damping", "largestForce"] : ["turnStiffness", "turnDamping", "largestTorque"]);
                Named(spring.Id, entry.Word, entry.Reasons, read);
            }
            else
            {
                find(MachineWords.NotInTheMachine, Verdict.NotVerified, [spring.Id, spring.JointId]);
            }
        }

        foreach (var transmission in GetSheetsQueryHandler.InLogOrder(document, view.Records<TransmissionRecord>().ToDictionary(transmission => transmission.Id)))
        {
            var entry = GetTransmissionsQueryHandler.Entry(document, transmission);
            var read = new Values(entry.Values);
            if (placeOf(transmission.DriverJointId) is { } driver && placeOf(transmission.DrivenJointId) is { } driven)
            {
                // The lead is in mm for each turn of the driver. The ratio has no unit.
                var ratio = transmission.Lead is { } lead ? Number(lead, "mm", "m") / (360 * SineCosine.Degree)
                    : Number(transmission.RatioTop!, "1", "1") / Number(transmission.RatioBottom!, "1", "1");
                transmissions.Add(new(transmission.Id, driver, driven, ratio, read.Of("eta", "1"), read.Of("etaBack", "1"),
                    transmission.Lead is null ? read.Of("turnPlay", "deg")?.Times(Degree) : read.Of("play", "m")));
                read.NameTheRest(transmission.Lead is null ? "play" : "turnPlay");
                Named(transmission.Id, entry.Word, entry.Reasons, read);
            }
            else
            {
                find(MachineWords.NotInTheMachine, Verdict.NotVerified, [transmission.Id, transmission.DriverJointId, transmission.DrivenJointId]);
            }
        }

        return (motors, springs, transmissions);

        void Named(Guid id, string word, IReadOnlyList<string> reasons, Values read)
        {
            List<string> all = [.. reasons.Concat(read.Absent).Distinct()];
            if (read.IsUnconfirmed && !all.Contains(MechanicsWords.Unconfirmed))
                all.Add(MechanicsWords.Unconfirmed);
            if (read.IsSupposed && !all.Contains(MechanicsWords.Supposed))
                all.Add(MechanicsWords.Supposed);
            if (read.HasNoSides && !all.Contains(MechanicsWords.NoSides))
                all.Add(MechanicsWords.NoSides);
            if (read.IsUnread)
                all.Add(OtherCondition);
            if (all.Count > 0)
                find(MachineWords.ValuesMissing, read.IsUnconfirmed || read.IsUnread ? Verdict.NotVerified : Verdicts.Of(word), [id], all);
        }
    }

    private static LowHigh Degree => LowHigh.Exact(SineCosine.Degree);

    internal static double Number(string text, string from, string to) => Units.Read(null, DecimalText.Read(text), null, ValueState.Chosen, from, to).Value!.Value;

    // The values of one sheet, and what the reader found while it read: a value that is absent, not confirmed, only supposed or with no side, and a value that it could not use.
    private sealed class Values(IReadOnlyList<DataValue> values)
    {
        private readonly HashSet<DataValue> used = [];

        public List<string> Absent { get; } = [];

        public bool IsUnconfirmed { get; private set; }

        public bool IsSupposed { get; private set; }

        public bool HasNoSides { get; private set; }

        public bool IsUnread { get; private set; }

        // The value at this voltage, or the value with no condition. A value for another condition is not this value. Reason is null when the word of the query of the record names the absent value.
        public LowHigh? Of(string key, string unit, string? reason = null, string? voltage = null)
        {
            // The sheet says that it does not know the value at this voltage. The value with no condition is then only the best one there is.
            if (voltage is not null && MechanicsValues.At(values, key, voltage) is null && values.Any(value => value.Key == key && value.Condition == voltage))
                Absent.Add(UnknownValue);
            if ((MechanicsValues.At(values, key, voltage) ?? MechanicsValues.At(values, key, null)) is { } value)
                return Read(value, unit);
            if (reason is not null)
                Absent.Add(reason);
            var isElsewhere = MechanicsValues.Known(values, key) is not null;
            IsUnread |= isElsewhere;
            if (reason is null && !isElsewhere && !Absent.Contains(UnknownValue) && values.Any(value => value.Key == key))
                Absent.Add(UnknownValue);
            return null;
        }

        public MotorPoint Point(string voltage)
        {
            return new(Number(voltage[..^2], "V", "V"), At("stallTorque", "N.m", voltage)!, At("stallAmps", "A", voltage)!, At("freeSpeed", "deg/s", voltage)!.Times(Degree), At("freeAmps", "A", voltage)!, At("ratedTorque", "N.m", voltage),
                Of("rotorInertia", "kg.m2", NoRotorInertia, voltage), Of("gearRatio", "1", NoGearRatio, voltage), Of("holdFriction", "N.m", NoFriction, voltage), Of("slideFriction", "N.m", NoFriction, voltage), LimitsAt(voltage, Limits));
        }

        // ADR-0412: a stepper can be one step from its place with no loss of its place, so its step is a limit as its play.
        public MotorPoint StepperPoint(SheetTable curve)
        {
            var (voltage, line, state) = (curve.Condition!, ComponentParts.LineOf(curve), ValueStates.Read(curve.State)!.Value);
            IsUnconfirmed |= state <= ValueState.Unconfirmed;
            IsSupposed |= state == ValueState.Supposed;
            LowHigh Exact(double value) => new(value, value, value, state);
            var ratio = Of("gearRatio", "1", NoGearRatio, voltage);
            return new(Number(voltage[..^2], "V", "V"), Exact(line.Stall), null, Exact(line.LastSpeed), null, At("ratedTorque", "N.m", voltage),
                Of("rotorInertia", "kg.m2", NoRotorInertia, voltage), ratio, Of("holdFriction", "N.m", NoFriction, voltage), Of("slideFriction", "N.m", NoFriction, voltage),
                LimitsAt(voltage, [.. Limits.Where(limit => !NotForStepper.Contains(limit.Key)), ("step", "deg")], hasGears: ratio is not { Low: 1, High: 1 }), line);
        }

        private LowHigh? At(string key, string unit, string voltage) => MechanicsValues.At(values, key, voltage) is { } value ? Read(value, unit) : null;

        private Dictionary<string, LowHigh> LimitsAt(string voltage, IEnumerable<(string Key, string Unit)> keys, bool hasGears = true)
        {
            var limits = new Dictionary<string, LowHigh>();
            foreach (var (key, unit) in keys)
            {
                if (Of(key, unit, key switch { "gearLimit" when hasGears => NoGearLimit, "step" => NoStep, _ => null }, voltage) is { } limit)
                    limits.Add(key, unit == "deg" ? limit.Times(Degree) : limit);
            }

            return limits;
        }

        // A value that the reader did not use, and that is not for another kind of joint, has a condition that the calculation does not have.
        public void NameTheRest(params string[] others)
            => IsUnread |= values.Any(value => !used.Contains(value) && ValueStates.Read(value.State) != ValueState.Unknown && !NotForHere.Contains(value.Key) && !others.Contains(value.Key));

        private LowHigh Read(DataValue value, string unit)
        {
            used.Add(value);
            var read = DataValues.Numbers(value, unit);
            HasNoSides |= read.Low is null || read.High is null;
            IsUnconfirmed |= read.State <= ValueState.Unconfirmed;
            IsSupposed |= read.State == ValueState.Supposed;
            return read;
        }
    }
}
