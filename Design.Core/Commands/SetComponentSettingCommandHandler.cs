using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Data;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0812 item 2 (row S5.5, TASK-1634): the command that gives one setting of a component, or takes it away when the value is absent or empty.
public sealed class SetComponentSettingCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetComponentSetting";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["componentId"] = new("guid", Required: true),
        ["key"] = new("string", Required: true),
        ["value"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = ComponentResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetComponentSettingCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["componentId"] = set.ComponentId,
            ["key"] = set.Key,
            ["value"] = set.Value,
        };
    }

    public Command Create(CommandInput input) => new SetComponentSettingCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ComponentId = (Guid)input.Parameters["componentId"]!,
        Key = (string)input.Parameters["key"]!,
        Value = input.Parameters.GetValueOrDefault("value") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetComponentSettingCommand)command, document));

    private static CommandHandlerResult Result(SetComponentSettingCommand set, Document document)
    {
        if (ComponentResults.Find(document, set.ComponentId) is not { } before)
            return ComponentResults.NotFound(set.ComponentId);
        var value = DataValues.Known(set.Value);
        if (ComponentResults.SettingFault(document, set.Key, value) is { } fault)
            return ComponentResults.Invalid($"{fault} (ADR-0812 item 2).");
        if (before.Settings.FirstOrDefault(setting => setting.Key == set.Key)?.Value == value)
            return ComponentResults.NothingChanges(before.Id);
        var others = before.Settings.Where(setting => setting.Key != set.Key);
        return ComponentResults.Changed(before with
        {
            Settings = [.. (value is null ? others : others.Append(new ComponentSetting(set.Key, value))).OrderBy(setting => setting.Key, StringComparer.Ordinal)],
        });
    }
}
