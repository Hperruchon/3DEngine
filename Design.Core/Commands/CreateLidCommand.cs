using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0616 item 4 (row B5.2, TASK-1225): the lid of a CutForLid, as a new body in its closed place. The lid reads its sizes from the cut and from the
// box, now and at each rebuild, so the record holds the identifier of the cut and no number. BodyName is the name of the new body; an absent or
// blank name gives no name.
public sealed record CreateLidCommand : Command
{
    public override string Name => "CreateLid";
    public override int SchemaVersion => 1;

    public required Guid CutId { get; init; }
    public string? BodyName { get; init; }
}
