using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Mechanics;

namespace Design.Core.Queries;

// ADR-0807 item 7 (row S3.2, TASK-1626): the motors of the project.
public sealed record GetMotorsQuery : Query
{
    public override string Name => "GetMotors";
    public override int SchemaVersion => 1;
}

// One motor: its record, the values in effect of its sheet, and the voltages that have the four values of the line of a motor. Between two voltages of the
// list a calculation can interpolate. Outside them, nothing is known. Word and Reasons hold words of MechanicsWords.
public sealed record MotorEntry(MotorRecord Motor, IReadOnlyList<DataValue> Values, IReadOnlyList<string> Voltages, string Word, IReadOnlyList<string> Reasons);

// Each motor in the order of the log of its AddMotor.
public sealed record MotorsInfo(IReadOnlyList<MotorEntry> Motors);
