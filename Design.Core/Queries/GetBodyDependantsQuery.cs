using Design.Contracts;
using Design.Core.Features;

namespace Design.Core.Queries;

// ADR-0246 item 3 (phase P25, TASK-0559): the dependants of a body. With a BodyId, the dependants of that body, live or removed
// by a RemoveBody in effect: for a live body, what a removal makes unresolved. With no BodyId, the dependants of each body that a
// RemoveBody in effect removed: the unresolved references of the Document.
public sealed record GetBodyDependantsQuery : Query
{
    public override string Name => "GetBodyDependants";
    public override int SchemaVersion => 1;

    public Guid? BodyId { get; init; }
}

// The result of GetBodyDependants, in the order of Dependants.Of, the removed bodies in the order of their removal.
public sealed record BodyDependantsInfo(IReadOnlyList<DependantEntry> Dependants);
