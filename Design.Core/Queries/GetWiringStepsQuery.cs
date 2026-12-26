using Design.Contracts;
using Design.Contracts.Wiring;

namespace Design.Core.Queries;

// ADR-0413 (row S5.16, TASK-0832): what a person makes with the hands, one step for each new address, for each wire and for each ready-made cable.
public sealed record GetWiringStepsQuery : Query
{
    public override string Name => "GetWiringSteps";
    public override int SchemaVersion => 1;
}

// Verdict is the word of CheckElectric, and Key is its key: another key says that the wiring changed. FirstPower is the list before the first power, in its order.
public sealed record WiringStepsInfo(string Verdict, string Key, IReadOnlyList<WiringStep> Steps, IReadOnlyList<string> FirstPower, IReadOnlyList<WiringSource> Sources)
{
    public const string NoShort = "no-short";
    public const string EachWire = "each-wire";
    public const string SourceAlone = "source-alone";
    public const string CardAlone = "card-alone";
    public const string OneMotor = "one-motor";
}

// Kind is "address", "minus", "plus", "signal", "motor" or "battery", and the steps come in this order. Id is the connection, the cable, or the part of an address.
// B is null for an address. Joins are the wires of the step. LengthMillimetres is the length to cut, or null when nobody knows it. Sources are the sources that the step joins.
public sealed record WiringStep(
    Guid Id, string Kind, string? Carrier, WiringEnd A, WiringEnd? B, IReadOnlyList<WiringJoin> Joins, string? Address, double? LengthMillimetres, bool IsCableOrderKnown, IReadOnlyList<Guid> Sources)
{
    // The cable of the step, or null for one wire.
    public Guid? CableId => Carrier == ConnectionRecord.Cable ? Id : null;

    public const string NewAddress = "address";
    public const string Minus = "minus";
    public const string Plus = "plus";
    public const string Signal = "signal";
    public const string Motor = "motor";
    public const string Battery = "battery";
}

public sealed record WiringJoin(Guid ConnectionId, string PinA, string PinB, string? Color, string? Name);

// One plug, or the pins of the step on a part with no plug. Pins go from left to right, seen from the side of the wire. IsWireSide is false when the sheet of the part does
// not say from which side it shows the plug: the pins then have the order of the sheet. IsOrderKnown is false when nobody confirmed the order of the pins.
public sealed record WiringEnd(Guid ComponentId, string ComponentName, string? ConnectorId, string? ConnectorName, IReadOnlyList<WiringPin> Pins, bool IsWireSide, bool IsOrderKnown);

public sealed record WiringPin(string PinId, string? Number, string? Name, string Role);

// The voltage between plus and minus of a source with nothing on it. Null: nobody knows this side.
public sealed record WiringSource(Guid ComponentId, string ComponentName, double? VoltsLow, double? VoltsHigh);
