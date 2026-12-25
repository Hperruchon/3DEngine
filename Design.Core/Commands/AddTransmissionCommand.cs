using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0807 item 3 (row S3.2, TASK-1626): gives a transmission between two joints. The transmission takes the id of the command.
public sealed record AddTransmissionCommand : Command
{
    public override string Name => "AddTransmission";
    public override int SchemaVersion => 1;

    public required Guid SheetId { get; init; }
    public required Guid DriverJointId { get; init; }
    public required Guid DrivenJointId { get; init; }
    public string? RatioTop { get; init; }
    public string? RatioBottom { get; init; }
    public string? Lead { get; init; }
}
