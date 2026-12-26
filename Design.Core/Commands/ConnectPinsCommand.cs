using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0813 item 4 (row S5.6, TASK-1635): joins two pins of the components of the project with a wire, or with a plug.
public sealed record ConnectPinsCommand : Command
{
    public override string Name => "ConnectPins";
    public override int SchemaVersion => 1;

    public required Guid ComponentA { get; init; }
    public required string PinA { get; init; }
    public required Guid ComponentB { get; init; }
    public required string PinB { get; init; }
    public string? Carrier { get; init; }
    public Guid? WireSheetId { get; init; }
    public string? LengthMillimetres { get; init; }
    public string? ConnectionName { get; init; }
    public string? Color { get; init; }
}
