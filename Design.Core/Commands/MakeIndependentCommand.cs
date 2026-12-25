using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0265 item 1 (phase P20b, TASK-0581): makes an instance a body with a shape of its own. The command consumes the instance
// and creates a body at its placement with the shape that the source of the instance has at this step. A later edit of the
// source does not change the new body (Q2 A of 2026-12-18).
public sealed record MakeIndependentCommand : Command
{
    public override string Name => "MakeIndependent";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
}
