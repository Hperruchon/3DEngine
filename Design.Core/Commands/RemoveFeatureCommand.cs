using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0609 item 3 (row B3.5, TASK-1214): a hole, a chamfer, a round, a repeat or a hollow leaves its body. FeatureId is the identifier of the
// command of the step, which is also the handle of its body. The step stays in the history and adds nothing, and the later steps run again.
public sealed record RemoveFeatureCommand : Command
{
    public override string Name => "RemoveFeature";
    public override int SchemaVersion => 1;

    public required Guid FeatureId { get; init; }
}
