using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0298 item 2 (row B1.1, TASK-0659): replaces each field of a function, in the form of AddFit. A limit that is absent goes away.
public sealed record SetFitCommand : Command
{
    public override string Name => "SetFit";
    public override int SchemaVersion => 1;

    public required Guid FitId { get; init; }
    public required string Function { get; init; }
    public required string Faces { get; init; }
    public double? Minimum { get; init; }
    public double? Maximum { get; init; }
    public string? Source { get; init; }
}
