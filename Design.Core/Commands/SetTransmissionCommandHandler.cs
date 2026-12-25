using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0807 item 3 (row S3.2, TASK-1626): the command that replaces each field of a transmission between two joints.
public sealed class SetTransmissionCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetTransmission";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = 
        new Dictionary<string, FieldSchema>(MechanicsResults.TransmissionFields) { ["transmissionId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["transmissionId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetTransmissionCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["transmissionId"] = set.TransmissionId,
            ["sheetId"] = set.SheetId,
            ["driverJointId"] = set.DriverJointId,
            ["drivenJointId"] = set.DrivenJointId,
            ["ratioTop"] = set.RatioTop,
            ["ratioBottom"] = set.RatioBottom,
            ["lead"] = set.Lead,
        };
    }

    public Command Create(CommandInput input) => new SetTransmissionCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        TransmissionId = (Guid)input.Parameters["transmissionId"]!,
        SheetId = (Guid)input.Parameters["sheetId"]!,
        DriverJointId = (Guid)input.Parameters["driverJointId"]!,
        DrivenJointId = (Guid)input.Parameters["drivenJointId"]!,
        RatioTop = input.Parameters.GetValueOrDefault("ratioTop") as string,
        RatioBottom = input.Parameters.GetValueOrDefault("ratioBottom") as string,
        Lead = input.Parameters.GetValueOrDefault("lead") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetTransmissionCommand)command, document));

    private static CommandHandlerResult Result(SetTransmissionCommand set, Document document)
    {
        if (document.FindRecord(typeof(TransmissionRecord), set.TransmissionId) is not TransmissionRecord before)
            return MechanicsResults.NoTransmission(set.TransmissionId);
        var (transmission, refusal) = MechanicsResults.Transmission(document, set.TransmissionId, set.SheetId, set.DriverJointId, set.DrivenJointId, set.RatioTop, set.RatioBottom, set.Lead);
        if (refusal is not null)
            return refusal;
        return transmission == before
            ? MechanicsResults.Failure(DiagnosticCodes.TransmissionInvalid, $"The transmission '{set.TransmissionId}' already has these values, so the command changes nothing (ADR-0807 item 3).")
            : MechanicsResults.Success("transmissionId", RecordChange.Changed(transmission!));
    }
}
