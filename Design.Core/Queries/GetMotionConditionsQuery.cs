using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.Queries;

/// <summary>ADR-0854 item 1: this query gives the conditions of the motions, or null when the project holds none.</summary>
public sealed record GetMotionConditionsQuery : Query
{
    public override string Name => "GetMotionConditions";
    public override int SchemaVersion => 1;
}

/// <summary>The conditions of the motions of the project.</summary>
public sealed record MotionConditionsInfo(MotionConditionsRecord? Conditions);
