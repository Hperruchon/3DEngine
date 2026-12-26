using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0810 item 1 (row S7.5, TASK-1632): removes the floor of the project.
public sealed record RemoveFloorCommand : Command
{
    public override string Name => "RemoveFloor";
    public override int SchemaVersion => 1;
}
