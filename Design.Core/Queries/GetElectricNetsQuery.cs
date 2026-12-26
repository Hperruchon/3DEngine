using Design.Contracts;
using Design.Contracts.Wiring;

namespace Design.Core.Queries;

// ADR-0813 item 8 (row S5.6, TASK-1635): the pins of the electric parts, the connections and the nets that they make.
public sealed record GetElectricNetsQuery : Query
{
    public override string Name => "GetElectricNets";
    public override int SchemaVersion => 1;
}

// One pin of a net: its id and its name in the sheet, and its role, such as "plus".
public sealed record ElectricPin(Guid ComponentId, string PinId, string? PinName, string Role);

// The pins that a current can go between with no load: a wire, a plug, a closed switch, a fuse, and the pins that are one pin inside a part.
public sealed record ElectricNet(IReadOnlyList<ElectricPin> Pins);

// Each list is in the order of the log. A pin with no connection is alone in its net, and such a net is not in the list. The two conditions are the values
// that the check takes: AmbientIsDefault is true when nobody set the air.
public sealed record ElectricNetsInfo(
    IReadOnlyList<ElectricNet> Nets, IReadOnlyList<ConnectionRecord> Connections, IReadOnlyList<PinOrderRecord> PinOrders, string AmbientCelsius, bool AmbientIsDefault, string? WantedMinutes);
