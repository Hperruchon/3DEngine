using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Data;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Wiring;
using Design.Core.Data;
using Design.Values;

namespace Design.Core.Commands;

// ADR-0813 (row S5.6, TASK-1635): the rules of the commands of the wiring. A wrong circuit is no error of a command: the electric check says it.
internal static class WiringResults
{
    public const int MostComponents = 60;
    public const int MostConnections = 200;

    // The law of the heat of a wire knows the air from 0 to 70 degrees.
    private const int WarmestAir = 70;
    public const int LongestMillimetres = 100_000;
    private const int MostMinutes = 1_000_000;

    public static IReadOnlyDictionary<string, FieldSchema> ConnectionOutputs { get; } = Output("connectionId");
    public static IReadOnlyDictionary<string, FieldSchema> PinOrderOutputs { get; } = Output("pinOrderId");
    public static IReadOnlyDictionary<string, FieldSchema> ConditionsOutputs { get; } = Output("conditionsId");

    public static IReadOnlyDictionary<string, FieldSchema> CableOutputs { get; } = new Dictionary<string, FieldSchema>
    {
        ["cableId"] = new("guid"),
        ["connectionIds"] = new("array"),
    };

    public static IReadOnlyDictionary<string, FieldSchema> RemovedOutputs { get; } = new Dictionary<string, FieldSchema> { ["connectionIds"] = new("array"), ["wirePathIds"] = new("array") };

    public static CommandHandlerResult Connect(ConnectPinsCommand connect, Document document)
    {
        var connection = new ConnectionRecord(connect.CommandId, connect.ComponentA, connect.PinA, connect.ComponentB, connect.PinB, connect.ConnectionName,
            connect.Carrier ?? ConnectionRecord.Wire, connect.WireSheetId, null, connect.LengthMillimetres, connect.Color);
        return CarrierFault(document, connection) ?? TextFault(connection) ?? PairFault(document, [connection])
            ?? MechanicsResults.Success("connectionId", RecordChange.Created(connection));
    }

    public static CommandHandlerResult Set(SetConnectionCommand set, Document document)
    {
        var before = Wires(document, set.ConnectionId);
        if (before.Count == 0)
            return NotFound(document, set.ConnectionId);

        List<RecordChange> changes = [];
        foreach (var wire in before)
        {
            var after = wire with
            {
                Name = set.ConnectionName,
                Carrier = set.Carrier,
                WireSheetId = wire.CableId is null ? set.WireSheetId : set.WireSheetId ?? wire.WireSheetId,
                LengthMillimetres = set.LengthMillimetres,
                Color = set.Color,
            };
            if (wire.CableId is not null && (after.Carrier != ConnectionRecord.Cable || after.WireSheetId != wire.WireSheetId))
                return CarrierRefused($"The connection is a wire of the cable '{wire.CableId}', so its carrier is '{ConnectionRecord.Cable}' and its sheet stays. Disconnect the cable and connect another one");
            if ((wire.CableId is null ? CarrierFault(document, after) : null) is { } carrier)
                return carrier;
            if (after.Carrier == ConnectionRecord.Plug && WirePathResults.Of(document, wire) is { } path)
                return CarrierRefused($"The wire has the drawn path '{path.Id}', and the carrier 'plug' has no wire. Remove the path first");
            if (TextFault(after) is { } text)
                return text;
            if (after != wire)
                changes.Add(RecordChange.Changed(after));
        }

        return changes.Count == 0
            ? Invalid($"The connection '{set.ConnectionId}' already has these values, so the command changes nothing")
            : CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["connectionId"] = set.ConnectionId }), changes: changes);
    }

    public static CommandHandlerResult Disconnect(DisconnectPinsCommand disconnect, Document document)
    {
        var wires = Wires(document, disconnect.ConnectionId);
        if (wires.Count == 0)
            return NotFound(document, disconnect.ConnectionId);
        var (paths, changes) = Removal(document, wires, null);
        return CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["connectionIds"] = wires.Select(wire => wire.Id).ToList(), ["wirePathIds"] = paths }), changes: changes);
    }

    // Item 7, and ADR-0834 item 2: a component leaves with its connections and their paths, and the answer names each one.
    public static (IReadOnlyList<ConnectionRecord> Wires, IReadOnlyList<Guid> Paths, IReadOnlyList<RecordChange> Changes) OfRemovedComponent(Document document, Guid componentId)
    {
        List<ConnectionRecord> wires = [.. Connections(document).Where(wire => wire.ComponentA == componentId || wire.ComponentB == componentId)];
        var (paths, changes) = Removal(document, wires, componentId);
        return (wires, paths, changes);
    }

    public static CommandHandlerResult SetConditions(SetElectricConditionsCommand set, Document document)
    {
        if (DecimalText.Read(set.AmbientCelsius) is not { } air || Read("0").IsAbove(air) || air.IsAbove(Read($"{WarmestAir}")))
            return Invalid($"The temperature '{set.AmbientCelsius}' of the air is not a decimal number from 0 to {WarmestAir}, in degrees Celsius");
        if (set.WantedMinutes is { } wanted && !IsAboveZero(wanted, MostMinutes))
            return Invalid($"The time '{wanted}' is not a decimal number above 0 and at most {MostMinutes}, in minutes");

        var before = Conditions(document);
        var after = new ElectricConditionsRecord(before?.Id ?? set.CommandId, set.AmbientCelsius, set.WantedMinutes);
        return after == before ? Invalid("The conditions already have these values, so the command changes nothing")
            : MechanicsResults.Success("conditionsId", before is null ? RecordChange.Created(after) : RecordChange.Changed(after));
    }

    public static ElectricConditionsRecord? Conditions(IDocumentView document) => document.Records<ElectricConditionsRecord>().SingleOrDefault();

    // Each connection in the order of the log. The wires of one cable follow each other in the order of their pins.
    public static IReadOnlyList<ConnectionRecord> Connections(Document document)
    {
        var wires = ((IDocumentView)document).Records<ConnectionRecord>().ToLookup(wire => wire.CableId ?? wire.Id);
        return [.. document.Log.Select(entry => entry.Command.CommandId).Distinct()
            .SelectMany(id => wires[id].OrderBy(wire => wire.PinA, StringComparer.Ordinal).ThenBy(wire => wire.PinB, StringComparer.Ordinal))];
    }

    // The one wire with this id, or each wire of the cable with this id.
    public static IReadOnlyList<ConnectionRecord> Wires(Document document, Guid id)
        => [.. Connections(document).Where(wire => (wire.CableId ?? wire.Id) == id)];

    public static SheetParts? Parts(Document document, Guid componentId)
        => ComponentResults.Find(document, componentId) is { } component ? DataSheetText.Read(DataSheetResults.Find(document, component.SheetId)!.Text).Sheet!.Parts : null;

    // The new wires name two pins that exist, no pair has two connections, and the project stays in its limits.
    public static CommandHandlerResult? PairFault(Document document, IReadOnlyList<ConnectionRecord> wires)
    {
        foreach (var wire in wires)
        {
            if ((PinFault(document, wire.ComponentA, wire.PinA) ?? PinFault(document, wire.ComponentB, wire.PinB)) is { } fault)
                return fault;
            if (wire.ComponentA == wire.ComponentB && wire.PinA == wire.PinB)
                return MechanicsResults.Failure(DiagnosticCodes.WiringSamePin, $"The pin '{wire.PinA}' cannot be connected to itself (ADR-0813 item 4).");
        }

        var before = Connections(document);
        if (wires.Select(wire => before.FirstOrDefault(other => SamePins(other, wire))).FirstOrDefault(other => other is not null) is { } taken)
            return MechanicsResults.Failure(DiagnosticCodes.WiringExists, $"The connection '{taken.Id}' already joins the pins '{taken.PinA}' and '{taken.PinB}' (ADR-0813 item 4).");

        List<ConnectionRecord> all = [.. before, .. wires];
        var components = all.SelectMany(wire => new[] { wire.ComponentA, wire.ComponentB }).Distinct().Count();
        return all.Count <= MostConnections && components <= MostComponents ? null
            : MechanicsResults.Failure(DiagnosticCodes.WiringLimit,
                $"The project would have {all.Count} connections between {components} components. The limits are {MostConnections} connections and {MostComponents} connected components (ADR-0813 item 4).");
    }

    // The length, the name and the colour of a wire.
    public static CommandHandlerResult? TextFault(ConnectionRecord wire)
        => wire.LengthMillimetres is { } length && !IsAboveZero(length, LongestMillimetres)
            ? Invalid($"The length '{length}' is not a decimal number above 0 and at most {LongestMillimetres}, in millimetres")
            : new[] { wire.Name, wire.Color }.OfType<string>().Select(LabelFault).FirstOrDefault(fault => fault is not null) is { } label ? Invalid(label) : null;

    public static string? LabelFault(string text) => string.IsNullOrWhiteSpace(text) ? "A text is empty. Leave it out when there is none" : BodyNames.Refusal(text);

    public static CommandHandlerResult CarrierRefused(string message) => MechanicsResults.Failure(DiagnosticCodes.WiringCarrier, message + " (ADR-0813 items 1 and 5).");

    public static CommandHandlerResult Invalid(string message) => MechanicsResults.Failure(DiagnosticCodes.WiringInvalid, message.TrimEnd('.') + " (ADR-0813).");

    public static string? KindOf(DataSheetRecord sheet) => DataSheetText.Read(sheet.Text).Sheet!.Kind;

    // A wire has the sheet of a wire or of a cable that someone cuts. A ready-made cable comes from ConnectPlugs, and two pins that touch have nothing between them.
    private static CommandHandlerResult? CarrierFault(Document document, ConnectionRecord wire)
    {
        if (wire.Carrier == ConnectionRecord.Plug)
            return wire.WireSheetId is null && wire.LengthMillimetres is null ? null : CarrierRefused("The carrier 'plug' has no wire, so it has no data sheet and no length");
        if (wire.Carrier != ConnectionRecord.Wire)
            return CarrierRefused(wire.Carrier == ConnectionRecord.Cable ? "ConnectPlugs makes the wires of a ready-made cable"
                : $"The carrier '{wire.Carrier}' is not in the list: {ConnectionRecord.Wire}, {ConnectionRecord.Plug}");
        if (wire.WireSheetId is not { } id)
            return null;
        if (ComponentResults.SheetFault(document, id) is { } fault)
            return fault;
        return KindOf(DataSheetResults.Find(document, id)!) is ConnectionRecord.Wire or ConnectionRecord.Cable ? null
            : CarrierRefused($"The data sheet '{id}' is not the one of a wire or of a cable");
    }

    private static CommandHandlerResult? PinFault(Document document, Guid componentId, string pin)
        => Parts(document, componentId) is not { } parts ? ComponentResults.NotFound(componentId)
            : parts.Pins.Any(one => one.Id == pin) ? null
            : MechanicsResults.Failure(DiagnosticCodes.WiringPinNotFound,
                $"The component '{componentId}' has no pin '{pin}'. {(parts.Pins.Count == 0 ? "Its data sheet names no pin" : $"Its pins are {string.Join(", ", parts.Pins.Select(one => one.Id))}")} (ADR-0813 item 4).");

    private static bool SamePins(ConnectionRecord a, ConnectionRecord b)
        => (a.ComponentA, a.PinA, a.ComponentB, a.PinB) == (b.ComponentA, b.PinA, b.ComponentB, b.PinB) || (a.ComponentA, a.PinA, a.ComponentB, a.PinB) == (b.ComponentB, b.PinB, b.ComponentA, b.PinA);

    // The looks at the pins of the component and of each cable that leaves go with them. A path with no wire goes too, and Paths names it.
    private static (IReadOnlyList<Guid> Paths, IReadOnlyList<RecordChange> Changes) Removal(Document document, IReadOnlyList<ConnectionRecord> wires, Guid? componentId)
    {
        var gone = wires.Select(wire => wire.Id).ToHashSet();
        var kept = Connections(document).Where(wire => !gone.Contains(wire.Id)).Select(wire => wire.CableId).ToHashSet();
        var owners = wires.Select(wire => wire.CableId).Where(cable => cable is not null && !kept.Contains(cable)).Append(componentId).ToHashSet();
        var paths = WirePathResults.Without(document, wires);
        return ([.. paths.Where(change => change.Action == RecordAction.Removed).Select(change => change.Id)], [.. paths, .. wires.Select(wire => RecordChange.Removed<ConnectionRecord>(wire.Id)),
            .. ((IDocumentView)document).Records<PinOrderRecord>().Where(order => owners.Contains(order.OwnerId)).OrderBy(order => order.Id).Select(order => RecordChange.Removed<PinOrderRecord>(order.Id))]);
    }

    public static CommandHandlerResult NotFound(Document document, Guid id)
        => MechanicsResults.Failure(DiagnosticCodes.WiringNotFound, Connections(document).FirstOrDefault(wire => wire.Id == id)?.CableId is { } cable
            ? $"The connection '{id}' is a wire of the cable '{cable}'. Name the cable (ADR-0813 item 6)."
            : $"The project has no connection and no cable with the id '{id}' (ADR-0813 item 6).");

    public static bool IsAboveZero(string text, int most) => DecimalText.Read(text) is { } number && number.IsAbove(Read("0")) && !number.IsAbove(Read($"{most}"));

    private static DecimalText Read(string text) => DecimalText.Read(text)!;

    public static Dictionary<string, FieldSchema> Output(string name) => new() { [name] = new("guid") };
}
