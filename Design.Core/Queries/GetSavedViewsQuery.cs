using Design.Contracts;
using Design.Contracts.View;

namespace Design.Core.Queries;

// ADR-0317 item 2 (row B7.13, TASK-0695): the saved views with their light, in the order of the log.
public sealed record GetSavedViewsQuery : Query
{
    public override string Name => "GetSavedViews";
    public override int SchemaVersion => 1;
}

public sealed record SavedViewsInfo(IReadOnlyList<SavedViewRecord> Views);
