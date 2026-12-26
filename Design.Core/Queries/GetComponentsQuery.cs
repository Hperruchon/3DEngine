using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Data;
using Design.Core.Data;

namespace Design.Core.Queries;

// ADR-0812 item 6 (row S5.5, TASK-1634): the electric parts of the project, each with its data sheet.
public sealed record GetComponentsQuery : Query
{
    public override string Name => "GetComponents";
    public override int SchemaVersion => 1;
}

// One component: its record, the kind and the name of its sheet, and the values in effect of the sheet. NotKnown holds each key of this kind with no value: nothing
// takes a typical number in its place. Parts holds the pins, the plugs, the links and the tables of the sheet. LiveBodyId is the body that has the origin now, and
// BodyMissing is true when the component had a body and it left. MotorId is the motor record of the component, or null.
public sealed record ComponentEntry(
    ComponentRecord Component, string Kind, string SheetName, IReadOnlyList<DataValue> Values, IReadOnlyList<string> NotKnown, SheetParts Parts, Guid? LiveBodyId, bool BodyMissing, Guid? MotorId);

// Each component in the order of the log of its AddComponent.
public sealed record ComponentsInfo(IReadOnlyList<ComponentEntry> Components);
