using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Data;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Data;
using Design.Core.Mechanics;
using Design.Values;

namespace Design.Core.Commands;

// ADR-0812 items 1 to 4 (row S5.5, TASK-1634): the shared checks and results of the commands of an electric part.
internal static class ComponentResults
{
    private const int MostJumperText = 100;

    // The settings that are open. The ones of a sensor are in SensorSettings.
    private const string Address = "address";
    private const string RowVolts = "rowVolts";
    private const string Jumper = "jumper";

    private static readonly string[] SettingKeys = [Address, RowVolts, Jumper, .. SensorSettings.Keys];

    public static IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["componentId"] = new("guid") };

    public static ComponentRecord? Find(Document document, Guid id) => (ComponentRecord?)document.FindRecord(typeof(ComponentRecord), id);

    public static MotorRecord? MotorOf(IDocumentView document, Guid id) => document.Records<MotorRecord>().FirstOrDefault(motor => motor.ComponentId == id);

    public static CommandHandlerResult NotFound(Guid id) => MechanicsResults.Failure(DiagnosticCodes.ComponentNotFound, $"The project has no component with the id '{id}'.");

    public static CommandHandlerResult Invalid(string message) => MechanicsResults.Failure(DiagnosticCodes.ComponentInvalid, message);

    public static CommandHandlerResult NothingChanges(Guid id) => Invalid($"The component '{id}' already has this value, so the command changes nothing.");

    public static CommandHandlerResult Changed(ComponentRecord after) => MechanicsResults.Success("componentId", RecordChange.Changed(after));

    public static CommandHandlerResult? NameFault(string name)
        => string.IsNullOrWhiteSpace(name) ? Invalid("A component needs a name (ADR-0812 item 1).")
            : BodyNames.Refusal(name) is { } fault ? Invalid(fault)
            : null;

    public static CommandHandlerResult? SheetFault(Document document, Guid sheetId) => MechanicsResults.SheetFault(document, sheetId, DataSheetRecord.Component);

    // Item 4: the origin of the live body, or the refusal.
    public static (Guid? Origin, CommandHandlerResult? Refusal) Body(Document document, Guid? bodyId)
        => bodyId is not { } id ? (null, null)
            : MotionResults.BodyOf(document, id) is { } body ? (MakingResults.OriginOf(body), null)
            : (null, Invalid($"No live body has the id '{id}' (ADR-0812 item 4)."));

    // Item 2: the reason that the setting is not right, or null. The address can still be one that the part does not have: a wrong circuit is not an error.
    public static string? SettingFault(Document document, string key, string? value) => key switch
    {
        _ when !SettingKeys.Contains(key) => $"The setting '{key}' is not in the list: {string.Join(", ", SettingKeys)}",
        _ when value is null => null,
        Address when !ComponentParts.IsAddress(value) => $"The address '{value}' is not a whole number from 0 to {ComponentParts.LastAddress}",
        RowVolts when DecimalText.Read(value) is not { } volts || !volts.IsAbove(DecimalText.Read("0")!) => $"The voltage '{value}' is not a decimal number above 0, in volts",
        Jumper when value.Length > MostJumperText || value.Trim() != value || BodyNames.Refusal(value) is not null => $"The text of a jumper has at most {MostJumperText} characters, and no space at its start or its end",
        _ => SensorSettings.Fault(document, key, value),
    };
}
