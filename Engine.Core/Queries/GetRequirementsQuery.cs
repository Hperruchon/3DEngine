using Engine.Contracts;
using Engine.Contracts.Requirements;

namespace Engine.Core.Queries;

// ADR-0226 item 7 (phase P13a, TASK-0538): the requirements of the Document, as GetJoints gives the joints.
public sealed record GetRequirementsQuery : Query
{
    public override string Name => "GetRequirements";
    public override int SchemaVersion => 1;
}

// The result of GetRequirements: each requirement in the order of the log of its AddRequirement, with its whole record.
public sealed record RequirementsInfo(IReadOnlyList<RequirementRecord> Requirements);
