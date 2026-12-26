using Design.Contracts;

namespace Design.Core.Queries;

// Row S5.16 (TASK-1689; the sheet « electronique », section 7): the wiring in the order of the hands: the addresses, the minus wires, the plus wires, the
// signals, the motors, and the wires of the sources last.
public sealed record GetWiringStepsQuery : Query
{
    public override string Name => "GetWiringSteps";
    public override int SchemaVersion => 1;
}

// One pin of a plug: its number, or its name when the sheet has no number.
public sealed record WiringCell(string PinId, string Label, string Role);

// One end of a wire. Cells is the plug seen from the side of the wire, from left to right, or the pin alone for a pin with no plug. IsSure is false when nobody
// confirmed the order of the pins, or when the sheet does not say its side.
public sealed record WiringEnd(Guid ComponentId, string Component, string PinId, string Role, string? Connector, IReadOnlyList<WiringCell> Cells, bool IsSure);

// Color is a word such as "red". LengthMillimetres is the length to cut, and CoreMm2 the section of the copper: null when nobody knows it, or when the sheet only supposes it.
public sealed record WiringLead(Guid ConnectionId, string Carrier, string? Color, double? LengthMillimetres, double? CoreMm2, WiringEnd A, WiringEnd B);

// Kind is "address", "minus", "plus", "signal", "motor" or "battery". An address step has a component and no lead. Another step has one lead, or all those of one
// cable or of one plug.
public sealed record WiringStep(string Kind, Guid? ComponentId, string? Component, string? Address, string? FactoryAddress, IReadOnlyList<WiringLead> Leads);

// The voltage of a battery or of a supply with no load. A null is not known, or the sheet only supposes it.
public sealed record WiringSource(Guid ComponentId, string Component, double? VoltsLow, double? VoltsHigh);

// The current that a fuse carries, from its sheet.
public sealed record WiringFuse(Guid ComponentId, string Component, double? Amps);

public sealed record WiringMotor(Guid ComponentId, string Component);

// Motors stay without their wires until the card has its power. Lost has the connections whose pin is not on the sheet any more: they have no step.
public sealed record WiringStepsInfo(IReadOnlyList<WiringStep> Steps, IReadOnlyList<WiringSource> Sources, IReadOnlyList<WiringFuse> Fuses, IReadOnlyList<WiringMotor> Motors, IReadOnlyList<Guid> Lost);
