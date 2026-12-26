using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0813 item 3 (row S5.6, TASK-1635).
public sealed class SetElectricConditionsCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetElectricConditions";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["ambientCelsius"] = new("string", Required: true),
        ["wantedMinutes"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = WiringResults.ConditionsOutputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var wiring = (SetElectricConditionsCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["ambientCelsius"] = wiring.AmbientCelsius,
            ["wantedMinutes"] = wiring.WantedMinutes,
        };
    }

    public Command Create(CommandInput input) => new SetElectricConditionsCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        AmbientCelsius = (string)input.Parameters["ambientCelsius"]!,
        WantedMinutes = input.Parameters.GetValueOrDefault("wantedMinutes") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(WiringResults.SetConditions((SetElectricConditionsCommand)command, document));
}
