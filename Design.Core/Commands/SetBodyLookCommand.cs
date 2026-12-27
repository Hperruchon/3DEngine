using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0874 item 2 (row B18.1, TASK-1734): gives the two fields of the look of a body again. With no field the body has no look of its own.
public sealed record SetBodyLookCommand : Command
{
    public override string Name => "SetBodyLook";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public string? Colour { get; init; }
    public string? Texture { get; init; }
}
