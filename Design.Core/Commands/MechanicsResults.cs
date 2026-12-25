using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Values;

namespace Design.Core.Commands;

// ADR-0807 items 1 to 4 (row S3.2, TASK-1626): the shared fields, checks and results of the commands of a motor, a spring and a transmission.
internal static class MechanicsResults
{
    public static IReadOnlyDictionary<string, FieldSchema> MotorFields { get; } = new Dictionary<string, FieldSchema>
    {
        ["jointId"] = new("guid", Required: true),
        ["sheetId"] = new("guid", Required: true),
        ["reverse"] = new("boolean"),
    };

    public static IReadOnlyDictionary<string, FieldSchema> SpringFields { get; } = new Dictionary<string, FieldSchema>
    {
        ["sheetId"] = new("guid", Required: true),
        ["jointId"] = new("guid", Required: true),
        ["freePlace"] = new("string", Required: true),
    };

    public static IReadOnlyDictionary<string, FieldSchema> TransmissionFields { get; } = new Dictionary<string, FieldSchema>
    {
        ["sheetId"] = new("guid", Required: true),
        ["driverJointId"] = new("guid", Required: true),
        ["drivenJointId"] = new("guid", Required: true),
        ["ratioTop"] = new("string"),
        ["ratioBottom"] = new("string"),
        ["lead"] = new("string"),
    };

    public static CommandHandlerResult Success(string id, RecordChange change)
        => CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { [id] = change.Id }), changes: [change]);

    public static CommandHandlerResult Failure(string code, string message) => CommandHandlerResult.Failure(new ErrorDetail(code, message));

    public static CommandHandlerResult NoMotor(Guid id) => Failure(DiagnosticCodes.MotorNotFound, $"The project has no motor with the id '{id}'.");

    public static CommandHandlerResult NoSpring(Guid id) => Failure(DiagnosticCodes.SpringNotFound, $"The project has no spring with the id '{id}'.");

    public static CommandHandlerResult NoTransmission(Guid id) => Failure(DiagnosticCodes.TransmissionNotFound, $"The project has no transmission with the id '{id}'.");

    // Item 1: one motor on a pivot or a slider. Only the kinds of a motor are open in the family "component", so the family says that the sheet is one of a
    // motor. The row that opens another kind (S5.5) must look at the kind here.
    public static (MotorRecord? Motor, CommandHandlerResult? Refusal) Motor(Document document, Guid id, Guid jointId, Guid sheetId, bool reverse)
    {
        if (JointResults.Find(document, jointId) is not { } joint)
            return (null, JointResults.NotFound(jointId));
        if (!Moves(joint))
            return (null, Failure(DiagnosticCodes.MotorJointKind, $"The joint '{jointId}' is '{joint.Kind}', and a motor needs a pivot or a slider (ADR-0807 item 1)."));
        if (((IDocumentView)document).Records<MotorRecord>().FirstOrDefault(other => other.Id != id && other.JointId == jointId) is { } other)
            return (null, Failure(DiagnosticCodes.MotorJointTaken, $"The joint '{jointId}' already has the motor '{other.Id}', and a joint has one motor (ADR-0807 item 1)."));
        return SheetFault(document, sheetId, DataSheetRecord.Component) is { } fault ? (null, fault) : (new MotorRecord(id, jointId, sheetId, reverse), null);
    }

    // Item 2.
    public static (SpringRecord? Spring, CommandHandlerResult? Refusal) Spring(Document document, Guid id, Guid sheetId, Guid jointId, string freePlace)
    {
        if (JointResults.Find(document, jointId) is not { } joint)
            return (null, JointResults.NotFound(jointId));
        if (!Moves(joint))
            return (null, Failure(DiagnosticCodes.SpringInvalid, $"The joint '{jointId}' is '{joint.Kind}', and a spring needs a pivot or a slider (ADR-0807 item 2)."));
        if (DecimalText.Read(freePlace) is null)
            return (null, Failure(DiagnosticCodes.SpringInvalid, $"The free place '{freePlace}' is not a decimal number, such as 90 or -12.5 (ADR-0807 item 2)."));
        return SheetFault(document, sheetId, DataSheetRecord.Spring) is { } fault ? (null, fault) : (new SpringRecord(id, sheetId, jointId, freePlace), null);
    }

    // Item 3.
    public static (TransmissionRecord? Transmission, CommandHandlerResult? Refusal) Transmission(
        Document document, Guid id, Guid sheetId, Guid driverId, Guid drivenId, string? ratioTop, string? ratioBottom, string? lead)
    {
        if (JointResults.Find(document, driverId) is not { } driver)
            return (null, JointResults.NotFound(driverId));
        if (JointResults.Find(document, drivenId) is not { } driven)
            return (null, JointResults.NotFound(drivenId));
        if (!Moves(driven))
            return (null, Invalid($"The driven joint '{drivenId}' is '{driven.Kind}', and a transmission moves a pivot or a slider"));
        if (driver != driven && driver.Kind != JointRecord.Pivot)
            return (null, Invalid($"The driver joint '{driverId}' is '{driver.Kind}', and the ratio and the lead count its turns, so it is a pivot"));
        if (NumberFault(driven.Kind, ratioTop, ratioBottom, lead) is { } number)
            return (null, Invalid(number));

        var others = ((IDocumentView)document).Records<TransmissionRecord>().Where(other => other.Id != id).ToDictionary(other => other.DrivenJointId);
        if (others.TryGetValue(drivenId, out var taken))
            return (null, Invalid($"The transmission '{taken.Id}' already moves the joint '{drivenId}', and two of them can disagree"));

        // Each joint is driven one time at most, so the drivers of the driver are one line. It has an end: the loops are refused here.
        for (var at = driverId; driverId != drivenId && others.TryGetValue(at, out var before) && before.DriverJointId != at; at = before.DriverJointId)
        {
            if (before.DriverJointId == drivenId)
                return (null, Invalid($"The joint '{drivenId}' already moves the driver joint '{driverId}', so the two would move each other"));
        }

        return SheetFault(document, sheetId, DataSheetRecord.Transmission) is { } fault
            ? (null, fault)
            : (new TransmissionRecord(id, sheetId, driverId, drivenId, ratioTop, ratioBottom, lead), null);
    }

    private static string? NumberFault(string driven, string? ratioTop, string? ratioBottom, string? lead)
    {
        if (driven == JointRecord.Slider)
            return ratioTop is not null || ratioBottom is not null || !IsNumber(lead) ? "A driven slider takes a lead that is a decimal number and not 0, in mm for each turn, and no ratio" : null;
        return lead is not null || !IsNumber(ratioTop) || !IsNumber(ratioBottom) || ratioBottom!.StartsWith('-')
            ? "A driven pivot takes a ratio top that is a decimal number and not 0, a ratio bottom above 0, and no lead"
            : null;
    }

    private static bool IsNumber(string? text) => text is not null && DecimalText.Read(text) is { Shortest: not "0" };

    private static bool Moves(JointRecord joint) => joint.Kind is JointRecord.Pivot or JointRecord.Slider;

    private static CommandHandlerResult Invalid(string message) => Failure(DiagnosticCodes.TransmissionInvalid, message + " (ADR-0807 item 3).");

    // Item 4: the first motor, spring or transmission with this sheet, or null.
    public static (string Kind, Guid Id)? UserOf(IDocumentView document, Guid sheetId)
    {
        foreach (var motor in document.Records<MotorRecord>().Where(motor => motor.SheetId == sheetId))
            return ("motor", motor.Id);
        foreach (var spring in document.Records<SpringRecord>().Where(spring => spring.SheetId == sheetId))
            return ("spring", spring.Id);
        foreach (var transmission in document.Records<TransmissionRecord>().Where(transmission => transmission.SheetId == sheetId))
            return ("transmission", transmission.Id);
        return null;
    }

    // Item 4: the sheet is in the project, and it has the family that the record needs.
    private static CommandHandlerResult? SheetFault(Document document, Guid id, string family)
        => DataSheetResults.Find(document, id) is not { } sheet ? DataSheetResults.NotFound(id)
            : sheet.Family != family ? Failure(DiagnosticCodes.DataSheetInvalid, $"The data sheet '{id}' has the family '{sheet.Family}', and this command needs one of the family '{family}' (ADR-0807 item 4).")
            : null;
}
