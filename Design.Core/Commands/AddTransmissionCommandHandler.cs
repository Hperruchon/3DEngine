using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0807 item 3 (row S3.2, TASK-1626): the command that gives a transmission between two joints.
public sealed class AddTransmissionCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddTransmission";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = MechanicsResults.TransmissionFields;

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["transmissionId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddTransmissionCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["sheetId"] = add.SheetId,
            ["driverJointId"] = add.DriverJointId,
            ["drivenJointId"] = add.DrivenJointId,
            ["ratioTop"] = add.RatioTop,
            ["ratioBottom"] = add.RatioBottom,
            ["lead"] = add.Lead,
        };
    }

    public Command Create(CommandInput input) => new AddTransmissionCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SheetId = (Guid)input.Parameters["sheetId"]!,
        DriverJointId = (Guid)input.Parameters["driverJointId"]!,
        DrivenJointId = (Guid)input.Parameters["drivenJointId"]!,
        RatioTop = input.Parameters.GetValueOrDefault("ratioTop") as string,
        RatioBottom = input.Parameters.GetValueOrDefault("ratioBottom") as string,
        Lead = input.Parameters.GetValueOrDefault("lead") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((AddTransmissionCommand)command, document));

    private static CommandHandlerResult Result(AddTransmissionCommand add, Document document)
    {
        // The transmission takes the identifier of its command, as a data sheet does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return MechanicsResults.Failure(DiagnosticCodes.TransmissionInvalid, $"The log holds a command with the id '{add.CommandId}', and a transmission takes the id of its command.");
        var (transmission, refusal) = MechanicsResults.Transmission(document, add.CommandId, add.SheetId, add.DriverJointId, add.DrivenJointId, add.RatioTop, add.RatioBottom, add.Lead);
        return refusal ?? MechanicsResults.Success("transmissionId", RecordChange.Created(transmission!));
    }
}
