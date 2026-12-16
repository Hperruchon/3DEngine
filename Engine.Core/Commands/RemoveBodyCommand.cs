using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0246 item 1 (phase P25, TASK-0559): removes a live body. The step consumes the body and makes nothing, as a Union consumes
// its operands, so the history of the body stays in the log and an Undo gives the body back.
public sealed record RemoveBodyCommand : Command
{
    public override string Name => "RemoveBody";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
}
