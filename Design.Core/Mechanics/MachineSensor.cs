using Design.Contracts;
using Design.Contracts.Components;
using Design.Core.Data;
using Design.Core.Wiring;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0855 (row S6.2, TASK-1701): a part that the orders of the motion wait for.
//
// IsConnected     the project has the part, it is a sensor, its supply arrives and its signal goes to another part.
// Joint, From, To the range where it touches, in rad or m. The joint is null when it watches none.
// WatchesBody     it touches a body, and no calculation looks for that contact.
// Touches, Leaves the seconds of the motion that the person gave. Null when no one gave them.
internal sealed record MachineSensor(Guid Id, bool IsConnected, Guid? Joint, double From, double To, bool WatchesBody, double? Touches, double? Leaves)
{
    public static IReadOnlyList<MachineSensor> Of(Document document, string orders)
    {
        // A part that the list only switches is no sensor. An id that is there two times is read one time.
        var waited = OrderText.WaitedComponents(orders);
        if (waited.Count == 0)
            return [];
        var nets = ElectricNets.Of(document);
        return [.. waited.Select(id => Of(document, nets, id))];
    }

    private static MachineSensor Of(Document document, ElectricNets nets, Guid id)
    {
        var settings = (document.FindRecord(typeof(ComponentRecord), id) as ComponentRecord)?.Settings ?? [];
        string? Setting(string key) => settings.FirstOrDefault(setting => setting.Key == key)?.Value;
        var range = Setting(SensorSettings.WatchJoint) is { } watched ? SensorSettings.Range(watched) : null;
        var place = range is null ? 0 : SensorSettings.Value(range.Number) * (range.Unit == "deg" ? SineCosine.Degree : 0.001);
        var touch = Setting(SensorSettings.TouchAt) is { } given ? SensorSettings.Touch(given) : null;
        return new(id, IsWired(nets, id), range?.Joint, range is { IsAbove: true } ? place : double.NegativeInfinity, range is { IsAbove: false } ? place : double.PositiveInfinity,
            // A joint that nobody can read is watched too: the instant alone does not decide then.
            Setting(SensorSettings.WatchBody) is not null || (range is null && Setting(SensorSettings.WatchJoint) is not null), touch?.From, touch?.Until);
    }

    // A sensor with no supply sends nothing, and a signal that goes nowhere tells nothing.
    private static bool IsWired(ElectricNets nets, Guid id)
    {
        if (nets.Parts.FirstOrDefault(part => part.Id == id) is not { Kind: "sensor" } sensor)
            return false;
        var supply = nets.PinsOf(sensor, "plus", "minus").ToList();
        var signals = nets.PinsOf(sensor).Except(supply).ToList();
        bool IsConnected(PartPin pin) => nets.ConnectedPins.Contains(pin.Index);
        return supply.Count + signals.Count > 0 && supply.All(IsConnected) && (signals.Count == 0 || signals.Any(IsConnected));
    }
}
