using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0878 (row B17.4, TASK-1739): a new size with a name, a kind ("length" or "number") and a formula. Its id is the id of the command.
public sealed record AddNamedSizeCommand : Command
{
    public override string Name => "AddNamedSize";
    public override int SchemaVersion => 1;

    public required string SizeName { get; init; }
    public required string Kind { get; init; }
    public required string Formula { get; init; }
}
