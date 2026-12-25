using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0807 item 2 (row S3.2, TASK-1626): gives a spring on a joint. The spring takes the id of the command.
public sealed record AddSpringCommand : Command
{
    public override string Name => "AddSpring";
    public override int SchemaVersion => 1;

    public required Guid SheetId { get; init; }
    public required Guid JointId { get; init; }
    public required string FreePlace { get; init; }
}
