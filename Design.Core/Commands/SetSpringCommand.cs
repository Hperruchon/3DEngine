using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0807 item 2 (row S3.2, TASK-1626): replaces each field of a spring on a joint, in the form of AddSpring. A field that is absent goes away.
public sealed record SetSpringCommand : Command
{
    public override string Name => "SetSpring";
    public override int SchemaVersion => 1;

    public required Guid SpringId { get; init; }
    public required Guid SheetId { get; init; }
    public required Guid JointId { get; init; }
    public required string FreePlace { get; init; }
}
