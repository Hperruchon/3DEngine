using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0807 item 3 (row S3.2, TASK-1626): replaces each field of a transmission between two joints, in the form of AddTransmission. A field that is absent goes away.
public sealed record SetTransmissionCommand : Command
{
    public override string Name => "SetTransmission";
    public override int SchemaVersion => 1;

    public required Guid TransmissionId { get; init; }
    public required Guid SheetId { get; init; }
    public required Guid DriverJointId { get; init; }
    public required Guid DrivenJointId { get; init; }
    public string? RatioTop { get; init; }
    public string? RatioBottom { get; init; }
    public string? Lead { get; init; }
}
