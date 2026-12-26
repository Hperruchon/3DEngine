using Design.Contracts;
using Design.Contracts.Strength;

namespace Design.Core.Queries;

// ADR-0814 item 3 (row B5.6, TASK-1639): the saved questions about the strength.
public sealed record GetStrengthChecksQuery : Query
{
    public override string Name => "GetStrengthChecks";
    public override int SchemaVersion => 1;
}

// In the order of the log. LiveBodyId and LiveOtherBodyId are the bodies of now, or null for a body that left the project.
public sealed record StrengthChecksInfo(IReadOnlyList<StrengthCheckInfo> Checks);

public sealed record StrengthCheckInfo(StrengthCheckRecord Check, Guid? LiveBodyId, Guid? LiveOtherBodyId);
