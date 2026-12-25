using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0807 item 3 (row S3.2, TASK-1626): removes a transmission between two joints.
public sealed record RemoveTransmissionCommand : Command
{
    public override string Name => "RemoveTransmission";
    public override int SchemaVersion => 1;

    public required Guid TransmissionId { get; init; }
}
