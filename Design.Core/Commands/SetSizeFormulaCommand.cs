using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0878 (row B17.4, TASK-1739): the formula of one field of a step, or of a distance or a radius of a sketch. An empty formula removes the link. The step keeps its number.
public sealed record SetSizeFormulaCommand : Command
{
    public override string Name => "SetSizeFormula";
    public override int SchemaVersion => 1;

    public required Guid TargetId { get; init; }
    public required string Field { get; init; }
    public required string Formula { get; init; }
}
