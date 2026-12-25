using Design.Contracts;
using Design.Contracts.Sketch;

namespace Design.Core.Queries;

// ADR-0250 items 1 and 2 (row K30a, TASK-0565): the thinnest wall of each body and the
// smallest gap between two bodies. The query reads the solids in memory and changes nothing. A parameter of a query is flat
// (ADR-0016), so the list is one text:
// - BodyIds: the bodies to measure, separated by commas, one or more, each once. With no value, each live body of the Document,
//   in the order of the log.
public sealed record CheckWallsAndGapsQuery : Query
{
    public override string Name => "CheckWallsAndGaps";
    public override int SchemaVersion => 1;

    public string? BodyIds { get; init; }

    // ADR-0252 item 1 (row K30b, TASK-0568): a requirement whose value is the least thickness of each wall. ADR-0307 item 2 (row B2.4): with no
    // value, each requirement of the Document with the measure "wall" gives its limit by itself.
    public Guid? WallRequirementId { get; init; }

    // ADR-0252 item 1: a requirement whose value is the least gap between two bodies, or null.
    public Guid? GapRequirementId { get; init; }
}

// Item 3: the thinnest wall of one body. Thickness is the distance in mm between a point of one piece of the boundary and a
// point of an opposite piece, through the material, with the two points; null when the body has no two opposite pieces that
// do not meet. Complete is false when a pair of pieces nearer than the answer stayed undecided at the depth limit of item 4,
// so a thinner wall can exist. MeshOnly is true for a mesh body or a body with a curved face: the value is then exact for its
// triangles or its facets only (ADR-0250 item 6).
public sealed record WallMeasure(Guid BodyId, double? Thickness, DatumPoint? PointA, DatumPoint? PointB, bool Complete, bool MeshOnly);

// Item 5: the smallest gap of the pairs that the pair check classes as Apart (ADR-0250 item 5), with its two bodies and a
// point of each, A before B in the order of the bodies of the query.
public sealed record GapMeasure(Guid BodyIdA, Guid BodyIdB, double Gap, DatumPoint PointA, DatumPoint PointB, bool MeshOnly);

// ADR-0252 items 3 and 4 (row K30b, TASK-0568): the result of one measure against the limit of a requirement. BodyIdB is the
// second body of a gap, null for a wall. Value is the measure, null for a body with no wall or for no gap. Outcome is "pass",
// "fail" or "undecided" (a wall that is not complete and not below the limit, two bodies in contact, ADR-0299 item 1, or a gap that a round face
// can make smaller than its drawing, ADR-0403).
public sealed record LimitItem(Guid BodyId, Guid? BodyIdB, double? Value, string Outcome, bool MeshOnly);

// ADR-0252 items 2 to 5: the check of one requirement. Measure is "wall" or "gap". Limit is the value of the requirement in mm.
// Items holds one item for each wall, or the item of the gap with the worst word and one item for each pair of bodies in contact. Outcome is "fail" when an item
// fails, else "undecided" when an item is undecided, else "pass". Basis is DependsOnData: the limit is data of the Document.
// ADR-0307 item 2: Source is the source of the limit, or null. Guess is true when nobody confirmed the limit, and no item then passes.
public sealed record LimitCheck(Guid RequirementId, string Measure, double Limit, string Outcome, IReadOnlyList<LimitItem> Items, CheckBasis Basis, string? Source = null, bool Guess = false)
{
    public const string Wall = "wall";
    public const string Gap = "gap";
    public const string Pass = "pass";
    public const string Fail = "fail";
    public const string Undecided = "undecided";
}

// Items 3 to 6: the answer. BodyIds gives the bodies that the two measures cover, in the order of the query. Walls holds one
// wall for each body. Gap is null when fewer than two bodies are measured, or when no pair is Apart. Contacts is the count of
// the pairs that touch or overlap, which the gap does not cover. Basis is the class of each measure (ADR-0250 item 6):
// Guaranteed, from the nominal geometry alone. ADR-0252 item 5: Limits holds the check of each requirement that the query names,
// the walls first, and of each wall requirement of the Document (ADR-0307 item 2); it is empty when there is none.
public sealed record WallsAndGapsInfo(
    IReadOnlyList<Guid> BodyIds,
    IReadOnlyList<WallMeasure> Walls,
    GapMeasure? Gap,
    int Contacts,
    CheckBasis Basis,
    IReadOnlyList<LimitCheck> Limits);
