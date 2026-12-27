using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0878 item 5 (row B17.15, TASK-1746): the commands that give a named size a new formula and make each field with a formula follow. With no size, only the
// fields that do not follow now. The query applies nothing and says nothing of the shapes: a host runs the steps on a copy to find the faults.
public sealed record ProposeNamedSizeChangeQuery : Query
{
    public override string Name => "ProposeNamedSizeChange";
    public override int SchemaVersion => 1;

    public Guid? NamedSizeId { get; init; }
    public string? Formula { get; init; }
}

// One number that changes. TargetId is the step or the constraint, as in SetSizeFormula.
public sealed record NamedSizeChange(Guid TargetId, string Field, double Old, double New);

// The commands in their order, for one undo group. A field that has no number is in GetNamedSizes with its code, and no step touches its target.
public sealed record NamedSizeChangeInfo(IReadOnlyList<CommandStep> Steps, IReadOnlyList<NamedSizeChange> Changes);
