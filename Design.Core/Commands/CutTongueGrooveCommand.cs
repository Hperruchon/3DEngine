using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0315 item 1 (row B5.12, TASK-0693): the groove of a tongue in another body. The size and the place come from the tongue in effect, with the gap of the
// function ("drop-in", "slide-wide" or "slide-fine"). The command consumes the body and makes a new body.
public sealed record CutTongueGrooveCommand : Command
{
    public override string Name => "CutTongueGroove";
    public override int SchemaVersion => 1;

    public required Guid TongueId { get; init; }
    public required Guid BodyId { get; init; }
    public required string GapFunction { get; init; }
}
