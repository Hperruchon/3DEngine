using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0298 item 2 (row B1.1, TASK-0659): removes the function of a gap.
public sealed record RemoveFitCommand : Command
{
    public override string Name => "RemoveFit";
    public override int SchemaVersion => 1;

    public required Guid FitId { get; init; }
}
