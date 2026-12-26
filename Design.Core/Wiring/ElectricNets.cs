using Design.Contracts.Components;
using Design.Contracts.Wiring;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Queries;

namespace Design.Core.Wiring;

// One part of the project with its sheet.
internal sealed record ElectricPart(ComponentRecord Component, ElectricSheet Sheet)
{
    public Guid Id => Component.Id;
    public string Kind => Sheet.Kind;
    public bool IsMotor => Kind is "motor" or "servo";
    public bool IsSource => Kind is "battery" or "supply";

    // A part that a current only goes through: its links say how.
    public bool IsPassive => Kind is "connector" or "switch" or "fuse";
}

internal sealed record PartPin(int Index, ElectricPart Part, SheetPin Pin);

internal sealed record WiredPins(ConnectionRecord Record, PartPin A, PartPin B);

internal sealed record InnerLink(ElectricPart Part, PartPin A, PartPin B, SheetLink? Link);

// The pins, the connections and the nets of the project (ADR-0813 item 8).
internal sealed class ElectricNets
{
    // The air when nobody gives it, in degrees Celsius.
    public const string UsualAir = "25";

    private readonly Dictionary<(Guid Component, string Pin), PartPin> _byName;
    private readonly ILookup<Guid, PartPin> _byPart;
    private readonly PinSets _nets;

    private ElectricNets(IReadOnlyList<ElectricPart> parts, IReadOnlyList<ConnectionRecord> records)
    {
        (Parts, Records) = (parts, records);
        Pins = [.. parts.SelectMany(part => part.Sheet.Parts.Pins.Select(pin => (Part: part, Pin: pin))).Select((one, i) => new PartPin(i, one.Part, one.Pin))];
        _byName = Pins.ToDictionary(pin => (pin.Part.Id, pin.Pin.Id));
        _byPart = Pins.ToLookup(pin => pin.Part.Id);
        Wired = [.. records.Select(record => (Record: record, A: Find(record.ComponentA, record.PinA), B: Find(record.ComponentB, record.PinB)))
            .Where(one => one is { A: not null, B: not null }).Select(one => new WiredPins(one.Record, one.A!, one.B!))];
        ConnectedPins = new HashSet<int>(Wired.SelectMany(wire => new[] { wire.A.Index, wire.B.Index }));
        OnePin = new(Pins.Count);
        foreach (var part in parts)
            JoinInside(part);
        Links = [.. parts.SelectMany(LinksOf)];
        _nets = new(Pins.Count);
        foreach (var pin in Pins)
            _nets.Join(pin.Index, OnePin.Root(pin.Index));
        foreach (var wire in Wired)
            _nets.Join(wire.A.Index, wire.B.Index);
        foreach (var link in Links)
            _nets.Join(link.A.Index, link.B.Index);
    }

    public IReadOnlyList<ElectricPart> Parts { get; }

    // Each connection, also one with a pin that is not in the sheet now.
    public IReadOnlyList<ConnectionRecord> Records { get; }

    public IReadOnlyList<PartPin> Pins { get; }

    public IReadOnlyList<WiredPins> Wired { get; }

    public IReadOnlySet<int> ConnectedPins { get; }

    public IReadOnlyList<InnerLink> Links { get; }

    // The pins that are one pin inside a part: each minus pin, and each plus pin of a motor or of a source. The links of a sheet say it better, when it has some.
    public PinSets OnePin { get; }

    public static ElectricNets Of(Document document)
    {
        var parts = GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<ComponentRecord>().ToDictionary(component => component.Id))
            .DistinctBy(component => component.Id)
            .Select(component =>
            {
                var sheet = DataSheetResults.Find(document, component.SheetId)!;
                return new ElectricPart(component, new(component.Id, DataSheetText.Read(sheet.Text).Sheet!, DataValues.InEffect(sheet)));
            });
        return new([.. parts], WiringResults.Connections(document));
    }

    public PartPin? Find(Guid component, string pin) => _byName.GetValueOrDefault((component, pin));

    // The number of the net of a pin.
    public int Net(int pin) => _nets.Root(pin);

    public IReadOnlyList<PartPin> PinsOf(ElectricPart part, params string[] roles) => [.. _byPart[part.Id].Where(pin => roles.Length == 0 || roles.Contains(pin.Pin.Role))];

    public IReadOnlyList<IReadOnlyList<int>> Groups() => [.. Pins.Select(pin => pin.Index).GroupBy(Net).Select(group => group.ToList())];

    public ElectricPin PinOf(int pin) => new(Pins[pin].Part.Id, Pins[pin].Pin.Id, Pins[pin].Pin.Name, Pins[pin].Pin.Role);

    private void JoinInside(ElectricPart part)
    {
        var linked = part.Sheet.Parts.Links.SelectMany(link => new[] { link.FromPin, link.ToPin }).ToHashSet();
        foreach (var role in part.IsMotor || part.IsSource ? new[] { "plus", "minus" } : ["minus"])
        {
            var pins = PinsOf(part, role);
            if (pins.Any(pin => linked.Contains(pin.Pin.Id)))
                continue;
            foreach (var pin in pins)
                OnePin.Join(pin.Index, pins[0].Index);
        }
    }

    // A switch and a fuse with two pins and no link in the sheet go from one pin to the other. The bridge of a driver is no link: a motor is between its pins.
    private IEnumerable<InnerLink> LinksOf(ElectricPart part)
    {
        var pins = PinsOf(part);
        if (part.Kind is "switch" or "fuse" && part.Sheet.Parts.Links.Count == 0 && pins.Count == 2)
            return [new(part, pins[0], pins[1], null)];
        return part.Sheet.Parts.Links.Select(link => new InnerLink(part, Find(part.Id, link.FromPin)!, Find(part.Id, link.ToPin)!, link))
            .Where(link => part.Kind != "driver" || link.A.Pin.Role != "motorOut" && link.B.Pin.Role != "motorOut");
    }
}
