using Engine.Contracts;
using Engine.Contracts.Sketch;

namespace Engine.Core.Queries;

// ADR-0250 items 1 and 2 (row K30a, TASK-0565): the print measures of the geometry, the thinnest wall of each body and the
// smallest gap between two bodies. The query reads the solids in memory and changes nothing. A parameter of a query is flat
// (ADR-0016), so the list is one text:
// - BodyIds: the bodies to measure, separated by commas, one or more, each once. With no value, each live body of the Document,
//   in the order of the log.
public sealed record CheckPrintMeasuresQuery : Query
{
    public override string Name => "CheckPrintMeasures";
    public override int SchemaVersion => 1;

    public string? BodyIds { get; init; }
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

// Items 3 to 6: the answer. BodyIds gives the bodies that the two measures cover, in the order of the query. Walls holds one
// wall for each body. Gap is null when fewer than two bodies are measured, or when no pair is Apart. Contacts is the count of
// the pairs that touch or overlap, which the gap does not cover. Basis is the class of each measure (ADR-0250 item 6):
// Guaranteed, from the nominal geometry alone.
public sealed record PrintMeasuresInfo(
    IReadOnlyList<Guid> BodyIds,
    IReadOnlyList<WallMeasure> Walls,
    GapMeasure? Gap,
    int Contacts,
    CheckBasis Basis);
