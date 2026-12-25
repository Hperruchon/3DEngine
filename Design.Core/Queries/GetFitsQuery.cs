using Design.Contracts;
using Design.Contracts.Fits;

namespace Design.Core.Queries;

// ADR-0298 item 4 (row B1.1, TASK-0659): the functions of the gaps of the Document. It gives no gap and no verdict: CheckFits gives them.
public sealed record GetFitsQuery : Query
{
    public override string Name => "GetFits";
    public override int SchemaVersion => 1;
}

// One function: its record, and the class of the standard that gives its range, for example H11/c11. The class is null when typed
// limits give the range, and for "rest".
public sealed record FitEntry(FitRecord Fit, string? FitClass);

// Each function in the order of the log of its AddFit.
public sealed record FitsInfo(IReadOnlyList<FitEntry> Fits);
