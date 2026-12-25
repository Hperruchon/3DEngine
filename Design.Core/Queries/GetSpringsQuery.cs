using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Mechanics;

namespace Design.Core.Queries;

// ADR-0807 item 7 (row S3.2, TASK-1626): the springs of the project.
public sealed record GetSpringsQuery : Query
{
    public override string Name => "GetSprings";
    public override int SchemaVersion => 1;
}

// One spring: its record, and the values in effect of its sheet. Word and Reasons hold words of MechanicsWords.
public sealed record SpringEntry(SpringRecord Spring, IReadOnlyList<DataValue> Values, string Word, IReadOnlyList<string> Reasons);

// Each spring in the order of the log of its AddSpring.
public sealed record SpringsInfo(IReadOnlyList<SpringEntry> Springs);
