using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Wiring;
using Design.Core.Data;

namespace Design.Core.Commands;

// ADR-0813 item 2 (row S5.6, TASK-1635): the look at the order of the pins of one plug. A new look at the same plug replaces the old one.
internal static class PinOrders
{
    private static readonly string[] Methods = [PinOrderRecord.Sheet, PinOrderRecord.Marking, PinOrderRecord.Meter];

    public static CommandHandlerResult Confirm(ConfirmPinOrderCommand confirm, Document document)
    {
        var component = ComponentResults.Find(document, confirm.OwnerId);
        var wires = component is null ? WiringResults.Wires(document, confirm.OwnerId).Where(wire => wire.CableId is not null).ToList() : [];
        if (component is null && wires.Count == 0)
            return MechanicsResults.Failure(DiagnosticCodes.WiringNotFound, $"The project has no component and no cable with the id '{confirm.OwnerId}' (ADR-0813 item 2).");
        if (component is null && confirm.ConnectorId is not null)
            return WiringResults.Invalid("The look at a cable is for its two plugs together, so it names no connector");
        if (component is not null && WiringResults.Parts(document, component.Id)!.Connectors.All(one => one.Id != confirm.ConnectorId))
            return MechanicsResults.Failure(DiagnosticCodes.WiringPinNotFound, $"The component '{component.Id}' has no connector '{confirm.ConnectorId}' (ADR-0813 item 2).");
        if (!Methods.Contains(confirm.Method))
            return WiringResults.Invalid($"The method '{confirm.Method}' is not in the list: {string.Join(", ", Methods)}");
        if (!DataValues.IsDate(confirm.Date))
            return WiringResults.Invalid($"The date '{confirm.Date}' is not a day in the form yyyy-mm-dd");
        if (confirm.Note is { } note && WiringResults.LabelFault(note) is { } fault)
            return WiringResults.Invalid(fault);

        var before = ((IDocumentView)document).Records<PinOrderRecord>().FirstOrDefault(order => order.OwnerId == confirm.OwnerId && order.ConnectorId == confirm.ConnectorId);
        var after = new PinOrderRecord(before?.Id ?? confirm.CommandId, confirm.OwnerId, confirm.ConnectorId, component?.SheetId ?? wires[0].WireSheetId!.Value, confirm.Method, confirm.Date, confirm.Note);
        return after == before ? WiringResults.Invalid("This look at the pins is already in the project, so the command changes nothing")
            : MechanicsResults.Success("pinOrderId", before is null ? RecordChange.Created(after) : RecordChange.Changed(after));
    }
}
