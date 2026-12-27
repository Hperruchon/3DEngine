using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0878 (row B17.4, TASK-1739): another name and another formula of a named size. It changes no step: a warning names each link that does not follow.
public sealed record SetNamedSizeCommand : Command
{
    public override string Name => "SetNamedSize";
    public override int SchemaVersion => 1;

    public required Guid NamedSizeId { get; init; }
    public required string SizeName { get; init; }
    public required string Formula { get; init; }
}
