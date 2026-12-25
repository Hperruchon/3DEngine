using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0604 item 6 (row B2.1, TASK-1205): gives the two fields of the material of a body again. A field that is absent is not known.
public sealed record SetBodyMaterialCommand : Command
{
    public override string Name => "SetBodyMaterial";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public Guid? MaterialId { get; init; }
    public string? Filling { get; init; }
}
