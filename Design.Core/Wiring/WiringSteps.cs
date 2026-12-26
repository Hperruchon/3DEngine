using System.Globalization;
using Design.Contracts;
using Design.Contracts.Wiring;
using Design.Core.Data;
using Design.Core.Queries;

namespace Design.Core.Wiring;

// ADR-0413 (row S5.16, TASK-0832): the order in which a person makes the wiring. Each connection of the project is in one step, also a wrong one.
internal static class WiringSteps
{
    private static readonly string[] Order = [WiringStep.NewAddress, WiringStep.Minus, WiringStep.Plus, WiringStep.Signal, WiringStep.Motor, WiringStep.Battery];

    public static WiringStepsInfo Of(Document document)
    {
        var nets = ElectricNets.Of(document);
        var orders = ElectricCheck.Orders(document);
        var parts = nets.Parts.ToDictionary(part => part.Id);
        var report = ElectricCheck.Of(document);
        // The order of the log stays inside one kind.
        List<WiringStep> steps = [.. Addresses().Concat(nets.Records.GroupBy(record => record.CableId ?? record.Id).Select(Step)).OrderBy(step => Array.IndexOf(Order, step.Kind))];
        List<string> first = steps.Count == 0 ? [] : [WiringStepsInfo.NoShort, WiringStepsInfo.EachWire];
        var used = nets.Records.SelectMany(record => new[] { record.ComponentA, record.ComponentB }).ToHashSet();
        var wired = nets.Parts.Where(part => used.Contains(part.Id)).ToList();
        if (wired.Any(part => part.IsSource))
            first.Add(WiringStepsInfo.SourceAlone);
        if (wired.Any(part => part.Kind == "card"))
            first.Add(WiringStepsInfo.CardAlone);
        if (wired.Any(part => part.IsMotor || part.Kind == "stepper"))
            first.Add(WiringStepsInfo.OneMotor);
        return new(report.Verdict, report.Key, steps, first, [.. wired.Where(part => part.IsSource).Select(Source)]);

        // A new part has the address of its maker. It gets its own address while it is alone, because two parts with one address answer together.
        IEnumerable<WiringStep> Addresses()
        {
            foreach (var part in nets.Parts)
            {
                var pins = nets.PinsOf(part);
                if (part.Component.Settings.FirstOrDefault(setting => setting.Key == "address")?.Value is not { } address
                    || (pins.FirstOrDefault(pin => pin.Pin.AddressDefault is not null) ?? pins.FirstOrDefault(pin => pin.Pin.Role is "servoBus" or "sda")) is not { } own
                    || own.Pin.AddressDefault is { } factory && Number(factory) == Number(address))
                    continue;
                yield return new(part.Id, WiringStep.NewAddress, null, End(part.Id, [own.Pin.Id]), null, [], address, null, true, []);
            }
        }

        WiringStep Step(IGrouping<Guid, ConnectionRecord> wires)
        {
            var record = wires.First();
            // A wire of the same cable can name its two ends in the other order.
            List<WiringJoin> joins = [.. wires.Select(wire => wire.ComponentA == record.ComponentA && wire.ComponentB == record.ComponentB
                ? new WiringJoin(wire.Id, wire.PinA, wire.PinB, wire.Color, wire.Name) : new(wire.Id, wire.PinB, wire.PinA, wire.Color, wire.Name))];
            // A cable is one thing in the hand. It comes with its last wire.
            var kind = wires.Select(Kind).MaxBy(kind => Array.IndexOf(Order, kind))!;
            var (isSeen, isSame) = record.CableId is { } cable ? ElectricCheck.CableOrder(document, nets, orders, cable, wires) : (true, true);
            return new(wires.Key, kind, record.Carrier, End(record.ComponentA, [.. joins.Select(join => join.PinA)]), End(record.ComponentB, [.. joins.Select(join => join.PinB)]), joins, null,
                record.Carrier == ConnectionRecord.Plug ? null : WirePlan.LengthOf(document, record), isSeen && isSame,
                [.. new[] { record.ComponentA, record.ComponentB }.Distinct().Where(id => parts[id].IsSource)]);
        }

        string Kind(ConnectionRecord wire)
        {
            if (parts[wire.ComponentA].IsSource || parts[wire.ComponentB].IsSource)
                return WiringStep.Battery;
            var ends = new[] { nets.Find(wire.ComponentA, wire.PinA), nets.Find(wire.ComponentB, wire.PinB) }.OfType<PartPin>().ToList();
            // A fuse, a switch and a connector do not say what goes through them. The other pins of the net say it.
            return OfRoles(ends) ?? (ends.Count > 0 && ends.All(pin => pin.Pin.Role == "none") ? OfRoles(nets.Pins.Where(pin => nets.Net(pin.Index) == nets.Net(ends[0].Index))) : null) ?? WiringStep.Signal;
        }

        WiringEnd End(Guid component, IReadOnlyList<string> used)
        {
            var part = parts[component];
            var connectors = used.Select(pin => nets.Find(component, pin)?.Pin.ConnectorId).Distinct().ToList();
            if (connectors.Count == 1 && part.Sheet.Parts.Connectors.FirstOrDefault(one => one.Id == connectors[0]) is { } connector)
            {
                // The wire side is the back of the mating side, so left and right change places.
                var pins = connector.ViewSide == "mating" ? connector.PinIds.Reverse() : connector.PinIds;
                return new(component, part.Component.Name, connector.Id, connector.Name, [.. pins.Select(Pin)], connector.ViewSide is not null, ElectricCheck.IsOrderKnown(document, orders, part, connector));
            }

            // The pins of a part with no plug have their name on the part. A pin that left the sheet keeps its place in the picture, and nobody knows where it is.
            return new(component, part.Component.Name, null, null, [.. used.Distinct().Select(Pin)], true, used.All(pin => nets.Find(component, pin) is not null));

            WiringPin Pin(string id) => nets.Find(component, id) is { } found ? new(id, found.Pin.Number, found.Pin.Name, found.Pin.Role) : new(id, null, null, "none");
        }
    }

    private static string? OfRoles(IEnumerable<PartPin> pins)
    {
        var roles = pins.Select(pin => pin.Pin.Role).ToHashSet();
        return roles.Contains("motorOut") ? WiringStep.Motor : roles.Contains("minus") ? WiringStep.Minus : roles.Contains("plus") || roles.Contains("plusOut") ? WiringStep.Plus : null;
    }

    private static WiringSource Source(ElectricPart part)
    {
        var (low, high) = part.Kind == "battery" ? ("voltsEmpty", "voltsFull") : ("voltsLow", "voltsHigh");
        return new(part.Id, part.Component.Name, part.Sheet.Number(low).Low, part.Sheet.Number(high).High);
    }

    private static int? Number(string address) => int.TryParse(address, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
}
