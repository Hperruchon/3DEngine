using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Joints;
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
    public const string NoDamping = "the sheet has no damping for this kind of joint";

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
                motors.Add(new(motor.Id, joint, motor.Reverse, [.. entry.Voltages.Select(read.Point)], read.Of("rotorInertia", "kg.m2", NoRotorInertia), read.Of("gearRatio", "1", NoGearRatio),
                    read.Of("holdFriction", "N.m", NoFriction), read.Of("slideFriction", "N.m", NoFriction)));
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
                var turns = JointResults.Find(document, spring.JointId)!.Kind == JointRecord.Pivot;
                springs.Add(new(spring.Id, joint, turns ? Number(spring.FreePlace, "deg", "deg") * SineCosine.Degree : Number(spring.FreePlace, "mm", "m"),
                    turns ? read.Of("turnStiffness", "N.m/rad") : read.Of("stiffness", "N/m"),
                    turns ? read.Of("turnDamping", "N.m.s/rad", NoDamping) : read.Of("damping", "N.s/m", NoDamping)));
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
            if (all.Count > 0)
                find(MachineWords.ValuesMissing, read.IsUnconfirmed ? Verdict.NotVerified : Verdicts.Of(word), [id], all);
        }
    }

    private static LowHigh Degree => LowHigh.Exact(SineCosine.Degree);

    private static double Number(string text, string from, string to) => Units.Read(null, DecimalText.Read(text), null, ValueState.Chosen, from, to).Value!.Value;

    // The values of one sheet, and what the reader found absent, not confirmed or only supposed while it read.
    private sealed class Values(IReadOnlyList<DataValue> values)
    {
        public List<string> Absent { get; } = [];

        public bool IsUnconfirmed { get; private set; }

        public bool IsSupposed { get; private set; }

        // Reason is null when the word of the query of the record names the absent value.
        public LowHigh? Of(string key, string unit, string? reason = null)
        {
            if (MechanicsValues.Known(values, key) is { } value)
                return Read(value, unit);
            if (reason is not null)
                Absent.Add(reason);
            return null;
        }

        public MotorPoint Point(string voltage)
        {
            LowHigh? At(string key, string unit) => MechanicsValues.At(values, key, voltage) is { } value ? Read(value, unit) : null;
            return new(Number(voltage[..^2], "V", "V"), At("stallTorque", "N.m")!, At("stallAmps", "A")!, At("freeSpeed", "deg/s")!.Times(Degree), At("freeAmps", "A")!, At("ratedTorque", "N.m"));
        }

        private LowHigh Read(DataValue value, string unit)
        {
            var read = DataValues.Numbers(value, unit);
            IsUnconfirmed |= read.State <= ValueState.Unconfirmed;
            IsSupposed |= read.State == ValueState.Supposed;
            return read;
        }
    }
}
