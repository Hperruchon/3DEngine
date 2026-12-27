using System.Text.Json.Serialization;
using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0200 items 1 to 3 (phase K19, TASK-0499): the order of assembly along the six axis directions of the Document. The query
// moves the bodies in memory and changes nothing. A parameter of a query is flat (ADR-0016), so each list is one text:
// - BodyIds: the bodies of the assembly, separated by commas, two or more, as for CheckInterference. With no value, each live
//   body of the Document, in the order of the log.
// - Groups: the groups that move as one, separated by commas; the bodies of a group are separated by colons, as "a:b:c". With
//   no value, each body moves alone.
public sealed record CheckAssemblyOrderQuery : Query
{
    public override string Name => "CheckAssemblyOrder";
    public override int SchemaVersion => 1;

    public string? BodyIds { get; init; }
    public string? Groups { get; init; }
}

// Item 3: one step of the order: the bodies that leave together, one body or a group, and the direction in which they leave:
// "+x", "-x", "+y", "-y", "+z" or "-z". The last step is the base, which stays, with no direction.
public sealed record OrderStep(IReadOnlyList<Guid> BodyIds, string? Direction);

// Item 3: the first body that stops a part in one direction, and the distance in millimetres of the move before the bodies
// share a volume; 0 when they share a volume at once.
public sealed record OrderBlock(string Direction, Guid BodyId, double Distance);

// Item 3: a part that cannot leave, with the first body that stops it in each of the six directions.
public sealed record StuckPart(IReadOnlyList<Guid> BodyIds, IReadOnlyList<OrderBlock> Blocks);

// Item 3: the answer. Complete is true when each part leaves in the order of Steps, and the order of assembly is the reverse
// order, each part entering against its direction. Else Steps holds the parts that leave first, and Stuck each part that stays,
// which no move of this family takes out.
// ADR-0305 item 5: Outcome is pass (Complete is true), fail (Stuck names a part) or undecided. An undecided order gives the steps of the bodies, and Fault
// says why nobody knows if they are possible: a step slides between two sides with no gap, a screw has no straight way out,
// or two bodies pass over each other as a catch can do (ADR-0859).
public sealed record AssemblyOrderInfo(string Outcome, bool Complete, IReadOnlyList<OrderStep> Steps, IReadOnlyList<StuckPart> Stuck, string? Fault)
{
    // ADR-0618 item 6 (row B5.5, TASK-1229): the hooks of a lid that bend past their bumps in a step. The two bodies overlap there on purpose. The order
    // does not say that the arms hold it.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CatchTouch>? Catches { get; init; }
}
