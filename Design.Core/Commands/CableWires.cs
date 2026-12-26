using Design.Contracts.Handlers;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Wiring;
using Design.Core.Data;

namespace Design.Core.Commands;

// ADR-0813 item 5 (row S5.6, TASK-1635): the wires of a ready-made cable. The numbers of the pins of the two plugs say which pins the cable joins: two plugs with the
// same shape can have another order.
internal static class CableWires
{
    // A fixed random guid. It gives each wire an id of its own under the id of the command.
    private static readonly Guid Step = new("0d7c1b84-5e39-4f62-9a07-c3b2d8e41f76");

    public static CommandHandlerResult Connect(ConnectPlugsCommand connect, Document document)
    {
        if (ComponentResults.SheetFault(document, connect.CableSheetId) is { } fault)
            return fault;
        var sheet = DataSheetResults.Find(document, connect.CableSheetId)!;
        if (WiringResults.KindOf(sheet) != ConnectionRecord.Cable)
            return WiringResults.CarrierRefused($"The data sheet '{sheet.Id}' is not the one of a cable");

        var (map, reason) = Map(DataSheetText.Read(sheet.Text).Sheet!, DataValues.InEffect(sheet).FirstOrDefault(value => value.Key == DataKeys.PinMap)?.Text, connect.PinMap);
        if (map is null)
            return WiringResults.CarrierRefused(reason);

        List<ConnectionRecord> wires = [];
        foreach (var (a, b) in map)
        {
            var (pinA, faultA) = PinOf(document, connect.ComponentA, connect.ConnectorA, a);
            var (pinB, faultB) = PinOf(document, connect.ComponentB, connect.ConnectorB, b);
            if ((faultA ?? faultB) is { } pin)
                return pin;
            wires.Add(new(GeometryKeys.Derive(connect.CommandId, GeometryKeys.Derive(Step, new Guid(wires.Count, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0))), connect.ComponentA, pinA!, connect.ComponentB, pinB!,
                connect.ConnectionName, ConnectionRecord.Cable, sheet.Id, connect.CommandId, connect.LengthMillimetres, null));
        }

        return WiringResults.TextFault(wires[0]) ?? WiringResults.PairFault(document, wires) ?? CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["cableId"] = connect.CommandId, ["connectionIds"] = wires.Select(wire => wire.Id).ToList() }),
            changes: wires.Select(RecordChange.Created).ToList());
    }

    // The wires still join the pins that the sheet names now. A sheet that never said it changes nothing: a person looked at the cable.
    public static bool Agrees(DataSheetRecord record, IEnumerable<(string? A, string? B)> wires)
    {
        var sheet = DataSheetText.Read(record.Text).Sheet!;
        var ofSheet = DataValues.InEffect(record).FirstOrDefault(value => value.Key == DataKeys.PinMap);
        return sheet.Parts.Links.Count == 0 && ofSheet is null || Map(sheet, ofSheet?.Text, null).Pairs is { } pairs && pairs.Select(pair => ((string?)pair.A, (string?)pair.B)).ToHashSet().SetEquals(wires);
    }

    // The numbers of the pins at the two ends of each wire: from the links of the sheet, or from one text such as "1-3, 2-2, 3-1".
    private static (IReadOnlyList<(string A, string B)>? Pairs, string Reason) Map(DataSheetText.Content sheet, string? ofSheet, string? given)
    {
        List<(string A, string B)> pairs = [];
        if (sheet.Parts.Links.Count > 0)
        {
            if (given is not null)
                return (null, "The sheet of the cable says which pins it joins, so the command gives no pin map");
            var ends = sheet.Parts.Connectors;
            if (ends.Count != 2)
                return (null, $"The sheet of the cable has {ends.Count} connectors, and a cable has two");
            foreach (var link in sheet.Parts.Links)
            {
                var (from, to) = (sheet.Parts.Pins.First(pin => pin.Id == link.FromPin), sheet.Parts.Pins.First(pin => pin.Id == link.ToPin));
                if (from.ConnectorId == ends[1].Id)
                    (from, to) = (to, from);
                if (from.ConnectorId != ends[0].Id || to.ConnectorId != ends[1].Id || from.Number is null || to.Number is null)
                    return (null, $"The link from '{link.FromPin}' to '{link.ToPin}' of the cable does not go from a pin with a number of one connector to a pin with a number of the other one");
                pairs.Add((from.Number, to.Number));
            }
        }
        else
        {
            if (ofSheet is not null && given is not null)
                return (null, "The sheet of the cable says which pins it joins, so the command gives no pin map");
            if ((ofSheet ?? given) is not { } text)
                return (null, "Nobody says which pins the cable joins. Look at the cable, and give the pin map, for example '1-3, 2-2, 3-1'");
            foreach (var part in text.Split(','))
            {
                if (part.Trim().Split('-') is not [{ Length: > 0 } a, { Length: > 0 } b] || a.Trim() != a || b.Trim() != b)
                    return (null, $"The pin map '{text}' does not have the form '1-3, 2-2, 3-1'");
                pairs.Add((a, b));
            }
        }

        return pairs.Distinct().Count() == pairs.Count ? (pairs, string.Empty) : (null, "The pin map has the same wire two times");
    }

    private static (string? Pin, CommandHandlerResult? Refusal) PinOf(Document document, Guid componentId, string connector, string number)
    {
        if (WiringResults.Parts(document, componentId) is not { } parts)
            return (null, ComponentResults.NotFound(componentId));
        if (parts.Connectors.All(one => one.Id != connector))
            return (null, NotFound($"The component '{componentId}' has no connector '{connector}'"));
        return parts.Pins.Where(pin => pin.ConnectorId == connector && pin.Number == number).ToList() is [var one]
            ? (one.Id, null)
            : (null, NotFound($"The connector '{connector}' of the component '{componentId}' does not have one pin with the number '{number}'"));
    }

    private static CommandHandlerResult NotFound(string message) => MechanicsResults.Failure(DiagnosticCodes.WiringPinNotFound, message + " (ADR-0813 item 5).");
}
