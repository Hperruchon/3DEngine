using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0813 item 5 (row S5.6, TASK-1635): joins two plugs with a ready-made cable. Each wire of the cable is one connection, and the wires share the id of the cable. PinMap is for a cable whose sheet does not say the pins that it joins.
public sealed record ConnectPlugsCommand : Command
{
    public override string Name => "ConnectPlugs";
    public override int SchemaVersion => 1;

    public required Guid ComponentA { get; init; }
    public required string ConnectorA { get; init; }
    public required Guid ComponentB { get; init; }
    public required string ConnectorB { get; init; }
    public required Guid CableSheetId { get; init; }
    public string? LengthMillimetres { get; init; }
    public string? ConnectionName { get; init; }
    public string? PinMap { get; init; }
}
