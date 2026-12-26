using Design.Contracts;
using Design.Contracts.View;

namespace Design.Core.Commands;

// ADR-0317 item 2 (row B7.13, TASK-0695): all the values of the view with the id of View.
public sealed record SetSavedViewCommand : Command
{
    public override string Name => "SetSavedView";
    public override int SchemaVersion => 1;

    public required SavedViewRecord View { get; init; }
}
