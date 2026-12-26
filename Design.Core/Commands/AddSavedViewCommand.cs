using Design.Contracts;
using Design.Contracts.View;

namespace Design.Core.Commands;

// ADR-0317 item 2 (row B7.13, TASK-0695). The new view takes the id of the command; the id in View has no effect.
public sealed record AddSavedViewCommand : Command
{
    public override string Name => "AddSavedView";
    public override int SchemaVersion => 1;

    public required SavedViewRecord View { get; init; }
}
