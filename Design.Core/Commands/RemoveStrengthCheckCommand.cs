using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0814 item 1 (row B5.6, TASK-1639): removes a question about the strength.
public sealed record RemoveStrengthCheckCommand : Command
{
    public override string Name => "RemoveStrengthCheck";
    public override int SchemaVersion => 1;

    public required Guid StrengthCheckId { get; init; }
}
