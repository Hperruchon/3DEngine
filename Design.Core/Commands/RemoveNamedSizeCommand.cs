using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0878 (row B17.4, TASK-1739): the removal of a named size. Users is "refuse" (the default) or "keep": each formula then has the formula of the size in its place.
public sealed record RemoveNamedSizeCommand : Command
{
    public override string Name => "RemoveNamedSize";
    public override int SchemaVersion => 1;

    public required Guid NamedSizeId { get; init; }
    public string? Users { get; init; }
}
