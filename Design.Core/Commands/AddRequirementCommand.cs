using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0226 item 6 (phase P13a, TASK-0538): adds a requirement to the Document. References is one text list (item 2). Value
// is null for a requirement with no number. Date, Result and Note are for the status "verified" only (item 4).
public sealed record AddRequirementCommand : Command
{
    public override string Name => "AddRequirement";
    public override int SchemaVersion => 1;

    public required string Text { get; init; }
    public double? Value { get; init; }
    public string Unit { get; init; } = "";
    public string? References { get; init; }
    public required string Status { get; init; }
    public string? Date { get; init; }
    public string? Result { get; init; }
    public string? Note { get; init; }

    // ADR-0254 item 1 (row P13b, TASK-0570): "requirement" or "assumption"; null is a requirement.
    public string? Kind { get; init; }

    // ADR-0307 item 1 (row B2.4, TASK-0671): "wall", or null. CheckWallsAndGaps then takes the value as a limit by itself.
    public string? Measure { get; init; }

    // ADR-0307 item 1: where the value comes from, in the words of the person, or null.
    public string? Source { get; init; }
}
