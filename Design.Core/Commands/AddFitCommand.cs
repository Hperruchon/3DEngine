using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0298 item 2 (row B1.1, TASK-0659): gives a function to the gap between two faces. Faces is one text with 2 or 4 names between
// commas, in the order A, B, opposite A, opposite B. Each name is "face:<featureId>:<element>" or "face:<featureId>:<element>:<itemId>".
public sealed record AddFitCommand : Command
{
    public override string Name => "AddFit";
    public override int SchemaVersion => 1;

    public required string Function { get; init; }
    public required string Faces { get; init; }
    public double? Minimum { get; init; }
    public double? Maximum { get; init; }
    public string? Source { get; init; }
}
