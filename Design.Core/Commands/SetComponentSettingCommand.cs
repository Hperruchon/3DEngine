using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0812 item 2 (row S5.5, TASK-1634): gives one setting of a component, or takes it away when the value is absent or empty.
public sealed record SetComponentSettingCommand : Command
{
    public override string Name => "SetComponentSetting";
    public override int SchemaVersion => 1;

    public required Guid ComponentId { get; init; }
    public required string Key { get; init; }
    public string? Value { get; init; }
}
