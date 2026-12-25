using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;

namespace Design.Core.Queries;

// ADR-0182 items 1 and 2 (phase K11, TASK-0436): the pair check at one position. A parameter of a query is flat (ADR-0016),
// so each list is one text:
// - BodyIds: the identifiers of the bodies to check, separated by commas, two or more. With no value, each live body of the
//   Document is checked, in the order of the Document.
// - IntendedPairs: the pairs whose contact or overlap is intended, separated by commas; the two identifiers of a pair are
//   separated by a colon, as "a:b". With no value, no pair is intended.
public sealed record CheckInterferenceQuery : Query
{
    public override string Name => "CheckInterference";
    public override int SchemaVersion => 1;

    public string? BodyIds { get; init; }
    public string? IntendedPairs { get; init; }

    // ADR-0253 item 1 (row P13b, TASK-0569): a requirement whose value is the least gap of each pair (the rule of a gap of the
    // process), or null.
    public Guid? GapRequirementId { get; init; }

    // ADR-0188 item 8 (phase P16, TASK-0463, Q6 A of the codebase review of 2026-11-23): the most work that this check may do,
    // as a count of tests (ADR-0206 item 3, phase K24, TASK-0493). The fork of a preview gives the work that its bound leaves; a client
    // cannot give it, because the binder knows no such parameter, so a check of a client has the limit of ADR-0182 item 8.
    // ADR-0229 item 3 (phase R49, TASK-0541): public, so a host in the same process gives a smaller limit for the count of the
    // status line. The schema of the query does not change: a client of the surface still cannot give it. A value above
    // FullWork gives FullWork.
    public long WorkLimit { get; init; } = CheckInterferenceQueryHandler.WorkLimit;

    // ADR-0229 item 3: the limit of a check that gives no WorkLimit (ADR-0206 item 3).
    public const long FullWork = CheckInterferenceQueryHandler.WorkLimit;
}

// Item 3: the class of a pair. Apart: a gap above zero. Touching: no shared volume and a gap of zero, on a face, an edge or a
// point. Overlapping: a shared volume above zero.
public enum PairClass
{
    Apart,
    Touching,
    Overlapping,
}

// Item 6: the basis of the geometric answer, one of the classes of a check result. "Guaranteed": the class, the volume, the
// box and the gap come from the geometry alone. ADR-0210 adds "Crossings". A later check adds the other classes.
public enum CheckBasis
{
    Guaranteed,

    // ADR-0210 item 1 (phase K27, TASK-0516, the answer of the owner of 2026-12-04): the class comes from the geometry alone, from
    // the crossings of the boundaries of a pair with a mesh body; the pair gives no volume (0) and no box (null).
    Crossings,

    // ADR-0252 item 5 (row K30b, TASK-0568): the result depends on data that the Document holds, as the pass or
    // the fail of a measure against the value of a requirement.
    DependsOnData,
}

// Items 3 to 6: the answer for one pair, A before B in the order of the bodies of the check. Volume is the volume of the
// overlap in mm³, and Box its box, or null when the class is not Overlapping. Gap is the minimum distance in mm, 0 when the
// bodies touch or overlap, with a point of A and a point of B at that distance; the points are null when the class is
// Overlapping. Intended is true for a pair of IntendedPairs. Fault is true for a pair that overlaps and is not intended. ADR-0239
// (phase P11e, TASK-0552): the pair of a joint is not intended (item 1), and a joint pair with the basis Crossings has no fault
// (item 3).
// MeshOnly is true when a body is a mesh body of an STL file or has a curved face: each value is then exact for its
// triangles or its facets only.
public sealed record PairCheck(
    Guid BodyIdA,
    Guid BodyIdB,
    PairClass Class,
    double Volume,
    Aabb? Box,
    double Gap,
    DatumPoint? PointA,
    DatumPoint? PointB,
    bool Intended,
    bool Fault,
    bool MeshOnly,
    CheckBasis Basis);

// The answer of the check: each pair of the bodies, in the order of the bodies.
public sealed record InterferenceInfo(IReadOnlyList<PairCheck> Pairs)
{
    // ADR-0188 item 8 (Q6 A): the work that the check counted, the count of the tests of ADR-0206 item 3 (TASK-0493). The fork of a
    // preview adds it to the work of its other pairs. Internal, so the answer of the query to a client does not change.
    internal long Work { get; init; }

    // ADR-0253 items 2 and 3 (row P13b, TASK-0569): the rule of a gap, null when the query names no requirement. One item for each
    // pair, in the order of the pairs. A pair with a fault fails, and each other pair in contact is undecided. The class is DependsOnData.
    // ADR-0403: the word holds for the true round faces, and an excluded body has no item unless the query names it.
    public LimitCheck? Gaps { get; init; }
}
