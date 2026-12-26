using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0317 item 2 (row B7.13, TASK-0695).
public sealed record RemoveSavedViewCommand : Command
{
    public override string Name => "RemoveSavedView";
    public override int SchemaVersion => 1;

    public required Guid SavedViewId { get; init; }
}
