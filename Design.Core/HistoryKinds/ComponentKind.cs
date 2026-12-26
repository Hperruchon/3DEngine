using Design.Contracts;
using Design.Contracts.Components;

namespace Design.Core.HistoryKinds;

// The electric parts of the project (ADR-0812 item 1).
internal sealed class ComponentKind : RecordKind<ComponentRecord>
{
    public override string Name => "component";

    public override string Decisions => "ADR-0812 item 1";

    public override bool Same(ComponentRecord before, ComponentRecord after)
        => before with { Settings = after.Settings } == after && before.Settings.SequenceEqual(after.Settings);

    protected override Dictionary<string, object?> CreatedFields(ComponentRecord component) => new()
    {
        ["componentId"] = component.Id,
        ["name"] = component.Name,
        ["sheetId"] = component.SheetId,
        ["bodyId"] = component.BodyId,
        ["settings"] = component.Settings,
    };
}
