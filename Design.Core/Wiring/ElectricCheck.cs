using Design.Contracts;
using Design.Contracts.Wiring;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Queries;
using Design.Values;

namespace Design.Core.Wiring;

// The words of the wiring of the project (ADR-0813 item 9). It reads the sheets and the connections, and no body.
internal static class ElectricCheck
{
    private const int Method = 2;

    // The plugs of small batteries that makers sell with the two orders of the pins.
    private const string TwoOrders = "JST PH";

    private static readonly string[] PowerRoles = ["plus", "minus", "plusOut"];
    private static readonly string[] InputRoles = ["digitalIn", "uartRx", "analogIn"];

    public static ElectricReport Of(Document document)
    {
        var nets = ElectricNets.Of(document);
        var conditions = WiringResults.Conditions(document);
        var orders = Orders(document);
        var wireSheets = WireSheets(document, nets);
        var ambient = conditions?.AmbientCelsius ?? ElectricNets.UsualAir;
        ElectricLines lines = new();
        Sheets(nets, wireSheets, lines);
        Pins(document, nets, orders, lines);
        var power = PowerOf(document, nets, wireSheets, lines);
        power.Check();
        new SignalCheck(nets, power, lines).Check();
        return new(Verdicts.Token(lines.Word), lines.Lines, ambient, conditions is null, Key(document, nets, orders, ambient, conditions?.WantedMinutes));
    }

    // The circuits of the project for the check of a motion, and the key of what they read. Nothing of it reads the document later.
    public static (PowerCheck Power, string Key) Circuits(Document document)
    {
        var nets = ElectricNets.Of(document);
        var conditions = WiringResults.Conditions(document);
        return (PowerOf(document, nets, WireSheets(document, nets), new()), Key(document, nets, [], conditions?.AmbientCelsius ?? ElectricNets.UsualAir, conditions?.WantedMinutes));
    }

    private static PowerCheck PowerOf(Document document, ElectricNets nets, Dictionary<Guid, ElectricSheet> wireSheets, ElectricLines lines)
    {
        var conditions = WiringResults.Conditions(document);
        var runs = nets.Records.ToDictionary(record => record.Id, record => PowerIsland.RunOf(document, record, wireSheets));
        return new(nets, lines, record => runs[record.Id], wireSheets, ElectricSheet.Real(conditions?.AmbientCelsius ?? ElectricNets.UsualAir)!.Value, ElectricSheet.Real(conditions?.WantedMinutes));
    }

    private static Dictionary<Guid, ElectricSheet> WireSheets(Document document, ElectricNets nets)
    {
        Dictionary<Guid, ElectricSheet> wireSheets = [];
        foreach (var record in nets.Records.Where(record => record.WireSheetId is not null))
        {
            var id = record.WireSheetId!.Value;
            if (!wireSheets.ContainsKey(id) && DataSheetResults.Find(document, id) is { } sheet)
                wireSheets[id] = new(record.CableId ?? record.Id, DataSheetText.Read(sheet.Text).Sheet!, DataValues.InEffect(sheet));
        }

        return wireSheets;
    }

    // A connection with no sheet, or with a pin that its sheet does not name now, and the numbers that contradict each other.
    private static void Sheets(ElectricNets nets, Dictionary<Guid, ElectricSheet> wireSheets, ElectricLines lines)
    {
        var connected = nets.Records.SelectMany(record => new[] { record.ComponentA, record.ComponentB }).ToHashSet();
        foreach (var part in nets.Parts)
        {
            if (!connected.Contains(part.Id))
                lines.OfPart("not-connected", Verdict.NotVerified, part);
            else if (part.Sheet.Disagree is { Count: > 0 } names)
                lines.OfPart("values-disagree", Verdict.NotVerified, part, null, default, names);
        }

        foreach (var sheet in wireSheets.Values.Where(sheet => sheet.Disagree.Count > 0))
            lines.OfWire("values-disagree", Verdict.NotVerified, sheet.Disagree[0].Subject!.Value, default, sheet.Disagree);
        var wired = nets.Wired.Select(wire => wire.Record.Id).ToHashSet();
        foreach (var record in nets.Records)
        {
            foreach (var (component, pin) in new[] { (record.ComponentA, record.PinA), (record.ComponentB, record.PinB) }.Where(end => !wired.Contains(record.Id) && nets.Find(end.Item1, end.Item2) is null))
                lines.OfWire("pin-missing", Verdict.NotVerified, record.Id, default, [new("pin " + pin, component)], pin);
            if (record.Carrier == ConnectionRecord.Wire && record.WireSheetId is null)
                lines.OfWire("sheet-missing", Verdict.NotVerified, record.Id, default, [new("wireSheet", record.Id)]);
        }
    }

    public static Dictionary<(Guid, string), PinOrderRecord> Orders(Document document)
        => ((IDocumentView)document).Records<PinOrderRecord>().ToDictionary(order => (order.OwnerId, order.ConnectorId ?? string.Empty));

    // True when a person looked at the plug, or when two readers read the order in the sheet of the maker.
    public static bool IsOrderKnown(Document document, Dictionary<(Guid, string), PinOrderRecord> orders, ElectricPart part, SheetConnector connector)
    {
        var component = part.Component;
        // The drawing of the maker says nothing about a battery that another maker sells with the other order.
        var drawingCounts = part.Kind != "battery" || connector.Family?.Contains(TwoOrders, StringComparison.OrdinalIgnoreCase) != true;
        if (orders.TryGetValue((component.Id, connector.Id), out var look) && look.SheetId == component.SheetId && (look.Method != PinOrderRecord.Sheet || drawingCounts))
            return true;
        // The two readers do not help when nobody is sure of the order, such as a maker who prints two orders, or when a motor has no exact model.
        return drawingCounts && connector.State is not ("unknown" or "unconfirmed" or "supposed") && (!part.IsMotor || part.Sheet.HasExactModel) && DataSheetText.HasTwoReaders(DataSheetResults.Find(document, component.SheetId)!.Text);
    }

    // Seen: a person looked at the ready-made cable. Same: its wires go as its sheet says.
    public static (bool IsSeen, bool IsSame) CableOrder(Document document, ElectricNets nets, Dictionary<(Guid, string), PinOrderRecord> orders, Guid cable, IEnumerable<ConnectionRecord> wires)
    {
        var sheet = wires.First().WireSheetId;
        return (orders.TryGetValue((cable, string.Empty), out var look) && look.SheetId == sheet,
            sheet is { } id && DataSheetResults.Find(document, id) is { } record
                && CableWires.Agrees(record, wires.Select(wire => (nets.Find(wire.ComponentA, wire.PinA)?.Pin.Number, nets.Find(wire.ComponentB, wire.PinB)?.Pin.Number))));
    }

    // Each pin of a connected part that nobody connected, and the order of the pins of each plug with a power pin.
    private static void Pins(Document document, ElectricNets nets, Dictionary<(Guid, string), PinOrderRecord> orders, ElectricLines lines)
    {
        foreach (var part in nets.Parts)
        {
            var pins = nets.PinsOf(part);
            if (pins.All(pin => !nets.ConnectedPins.Contains(pin.Index)))
                continue;
            foreach (var pin in pins.Where(pin => pin.Pin.Role != "none" && pins.All(one => !nets.ConnectedPins.Contains(one.Index) || !IsInside(nets, pin, one))))
            {
                var isNeeded = pin.Pin.Role is "plus" or "minus" || InputRoles.Contains(pin.Pin.Role) && part.Kind != "card";
                lines.OfPart(isNeeded ? "pin-not-connected" : "pin-free", isNeeded ? Verdict.NotVerified : Verdict.Depends, part, pin);
            }

            foreach (var connector in part.Sheet.Parts.Connectors)
            {
                var own = pins.Where(pin => pin.Pin.ConnectorId == connector.Id).ToList();
                if (own.Any(pin => nets.ConnectedPins.Contains(pin.Index)) && own.Any(pin => PowerRoles.Contains(pin.Pin.Role)))
                    Order(own.First(pin => nets.ConnectedPins.Contains(pin.Index)), connector);
            }
        }

        foreach (var wires in nets.Records.Where(record => record.CableId is not null).GroupBy(record => record.CableId!.Value))
        {
            var (isSeen, isSame) = CableOrder(document, nets, orders, wires.Key, wires);
            lines.OfCable("pin-order", isSeen && isSame ? Verdict.Good : Verdict.NotVerified, wires.Key, isSame ? [] : [new(DataKeys.PinMap, wires.Key)]);
        }

        void Order(PartPin first, SheetConnector connector)
        {
            var isKnown = IsOrderKnown(document, orders, first.Part, connector);
            lines.OfPart("pin-order", isKnown ? Verdict.Good : Verdict.NotVerified, first.Part, first, default, isKnown ? [] : [new("connector " + connector.Id, first.Part.Id)]);
        }
    }

    // The two pins are one pin inside the part, or a link of its sheet goes from one to the other.
    private static bool IsInside(ElectricNets nets, PartPin a, PartPin b)
        => a == b || nets.OnePin.Root(a.Index) == nets.OnePin.Root(b.Index) || nets.Links.Any(link => ReferenceEquals(link.Part, a.Part) && (link.A == a && link.B == b || link.A == b && link.B == a));

    // A name, a colour, a body and a note change no word, so they change no key.
    private static string Key(Document document, ElectricNets nets, Dictionary<(Guid, string), PinOrderRecord> orders, string ambient, string? minutes)
    {
        CalculationInputs key = new("CheckElectric", Method);
        key.Add(ambient);
        key.Add(minutes ?? string.Empty);
        key.Add(nets.Parts.Count);
        foreach (var part in nets.Parts)
        {
            key.Add(part.Id.ToString());
            Sheet(part.Component.SheetId);
            var settings = part.Component.Settings.OrderBy(setting => setting.Key, StringComparer.Ordinal).ToList();
            key.Add(settings.Count);
            settings.ForEach(setting => key.Add($"{setting.Key}={setting.Value}"));
        }

        key.Add(nets.Records.Count);
        foreach (var record in nets.Records)
        {
            foreach (var text in new[] { record.Id.ToString(), record.CableId?.ToString(), record.ComponentA.ToString(), record.PinA, record.ComponentB.ToString(), record.PinB, record.Carrier, record.LengthMillimetres })
                key.Add(text ?? string.Empty);
            if (WirePathResults.Of(document, record) is not null)
                key.Add($"path {WirePlan.LengthOf(document, record):R}");
            Sheet(record.WireSheetId);
        }

        key.Add(orders.Count);
        foreach (var order in orders.Values.OrderBy(order => order.OwnerId).ThenBy(order => order.ConnectorId, StringComparer.Ordinal))
        {
            foreach (var text in new[] { order.OwnerId.ToString(), order.ConnectorId ?? string.Empty, order.SheetId.ToString(), order.Method })
                key.Add(text);
        }

        return key.Key();

        void Sheet(Guid? id) => key.Add(id is { } one && DataSheetResults.Find(document, one) is { } sheet ? string.Join(' ', sheet.Text, string.Join(' ', DataValues.InEffect(sheet).Select(value => value.ToString()))) : string.Empty);
    }
}
