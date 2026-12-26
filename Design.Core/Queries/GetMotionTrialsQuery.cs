using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.Queries;

/// <summary>
/// ADR-0854 item 3: this query gives the kept trials. The numbers are in the kept result that has the same key. A trial with no such
/// result is out of date, and only the host that keeps the results can say so.
/// </summary>
public sealed record GetMotionTrialsQuery : Query
{
    public override string Name => "GetMotionTrials";
    public override int SchemaVersion => 1;
}

/// <summary>The kept trials, in the order of the history.</summary>
public sealed record MotionTrialsInfo(IReadOnlyList<MotionTrialRecord> Trials);
