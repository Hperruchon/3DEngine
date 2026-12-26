using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Wiring;
using Design.Core.Wiring;

namespace Design.Core.Queries;

// Row S5.16 (TASK-1689): the query reads the records only, so it gives no error.
public sealed class GetWiringStepsQueryHandler : IQueryHandler
{
    private const string Address = "address", Battery = "battery";

    private static readonly string[] Order = [Address, "minus", "plus", "signal", "motor", Battery];

    public string QueryName => "GetWiringSteps";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["steps"] = new("array"), ["sources"] = new("array"), ["fuses"] = new("array"), ["motors"] = new("array"), ["lost"] = new("array") };

    public Query Create(QueryInput input) => new GetWiringStepsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var nets = ElectricNets.Of(document);
        var orders = ElectricCheck.PinOrders(document);
        var wireSheets = ElectricCheck.WireSheets(document, nets);
        var roles = nets.Groups().ToDictionary(net => nets.Net(net[0]), net => net.Select(pin => nets.Pins[pin].Pin.Role).ToHashSet());
        var wires = nets.Wired.GroupBy(Hand).Select(step => new WiringStep(step.Select(Kind).MaxBy(kind => Array.IndexOf(Order, kind))!, null, null, null, null, [.. step.Select(Lead)]));
        return Task.FromResult(QueryHandlerResult.Success(new WiringStepsInfo(
            [.. nets.Parts.Select(AddressOf).OfType<WiringStep>().Concat(wires).OrderBy(step => Array.IndexOf(Order, step.Kind))],
            [.. nets.Parts.Where(part => part.IsSource).Select(SourceOf)],
            [.. nets.Parts.Where(part => part.Kind == "fuse").Select(part => new WiringFuse(part.Id, part.Component.Name, Sure(part.Sheet.Number("amps")).Low))],
            [.. nets.Parts.Where(part => part.Kind is "motor" or "stepper" or "servo").Select(part => new WiringMotor(part.Id, part.Component.Name))],
            [.. nets.Records.Except(nets.Wired.Select(wire => wire.Record)).Select(record => record.Id)])));

        // One move of the hands: a wire, a cable with all its wires, or one plug with all its pins.
        static object Hand(WiredPins wire) => wire.Record.CableId is { } cable ? cable
            : wire.Record.Carrier == ConnectionRecord.Plug && wire.A.Pin.ConnectorId is { } a && wire.B.Pin.ConnectorId is { } b ? (wire.A.Part.Id, a, wire.B.Part.Id, b) : wire.Record.Id;

        // A wire of the source is last, also when it is a minus wire.
        string Kind(WiredPins wire)
        {
            var found = roles[nets.Net(wire.A.Index)];
            return wire.A.Part.IsSource || wire.B.Part.IsSource ? Battery
                : found.Contains("motorOut") || wire.A.Part.Kind is "motor" or "stepper" || wire.B.Part.Kind is "motor" or "stepper" ? "motor"
                : found.Contains("minus") ? "minus" : found.Contains("plus") || found.Contains("plusOut") ? "plus" : "signal";
        }

        WiringLead Lead(WiredPins wire) => new(wire.Record.Id, wire.Record.Carrier, wire.Record.Color, WirePlan.LengthOf(document, wire.Record),
            wire.Record.WireSheetId is { } id && wireSheets.TryGetValue(id, out var sheet) ? Sure(sheet.Number("coreMm2")).Low : null, End(wire.A), End(wire.B));

        WiringEnd End(PartPin pin)
        {
            var parts = pin.Part.Sheet.Parts;
            var connector = parts.Connectors.FirstOrDefault(one => one.Id == pin.Pin.ConnectorId);
            var ids = connector?.PinIds ?? [pin.Pin.Id];
            // The two sides of a plug have the opposite order.
            var cells = (connector?.ViewSide == "mating" ? ids.Reverse() : ids).Select(id => parts.Pins.First(one => one.Id == id)).Select(one => new WiringCell(one.Id, one.Number ?? one.Name ?? one.Id, one.Role));
            return new(pin.Part.Id, pin.Part.Component.Name, pin.Pin.Id, pin.Pin.Role, connector is null ? null : connector.Name ?? connector.Id, [.. cells],
                ids.Count == 1 || connector!.ViewSide is not null && ElectricCheck.IsOrderSure(document, orders, pin.Part, connector));
        }
    }

    // A part whose address is not the one of its maker gets it alone on the bus, so that two parts never answer together.
    private static WiringStep? AddressOf(ElectricPart part)
    {
        var typed = part.Component.Settings.FirstOrDefault(setting => setting.Key == Address)?.Value;
        var factory = part.Sheet.Parts.Pins.Select(pin => pin.AddressDefault).FirstOrDefault(address => address is not null);
        return typed is null || typed == factory ? null : new(Address, part.Id, part.Component.Name, typed, factory, []);
    }

    private static WiringSource SourceOf(ElectricPart part)
    {
        var (empty, full) = part.Kind == Battery ? ("voltsEmpty", "voltsFull") : ("voltsLow", "voltsHigh");
        var (low, high) = (part.Sheet.Number(empty), part.Sheet.Number(full));
        return new(part.Id, part.Component.Name, Sure(low).Low, Sure(high).High);
    }

    private static SheetNumber Sure(SheetNumber number) => number.IsSupposed ? default : number;
}
