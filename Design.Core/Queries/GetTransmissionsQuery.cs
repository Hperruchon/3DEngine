using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Mechanics;

namespace Design.Core.Queries;

// ADR-0807 item 7 (row S3.2, TASK-1626): the transmissions of the project.
public sealed record GetTransmissionsQuery : Query
{
    public override string Name => "GetTransmissions";
    public override int SchemaVersion => 1;
}

// One transmission: its record, and the values in effect of its sheet. Word and Reasons hold words of MechanicsWords.
public sealed record TransmissionEntry(TransmissionRecord Transmission, IReadOnlyList<DataValue> Values, string Word, IReadOnlyList<string> Reasons);

// Each transmission in the order of the log of its AddTransmission.
public sealed record TransmissionsInfo(IReadOnlyList<TransmissionEntry> Transmissions);
