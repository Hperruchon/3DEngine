using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0254 item 2 (row P13b, TASK-0570): adds an intended contact of two live bodies that no joint declares. Note says why, and
// can be empty.
public sealed record AddIntendedContactCommand : Command
{
    public override string Name => "AddIntendedContact";
    public override int SchemaVersion => 1;

    public required Guid BodyIdA { get; init; }
    public required Guid BodyIdB { get; init; }
    public string Note { get; init; } = "";
}
