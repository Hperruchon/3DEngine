using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;

namespace Design.Core.Queries;

// ADR-0299 items 3 to 8 (rows B1.2 and B1.3): the gap of each function of the Document (ADR-0298), and the word of it. ADR-0303 (row B1.4):
// the bodies with no function that overlap, touch or are near. The answer is for the drawn place of the bodies.
public sealed record CheckFitsQuery : Query
{
    public override string Name => "CheckFits";
    public override int SchemaVersion => 1;
}

// Verdict is the word of the worst line (docs/design/registry.md, section 11.4), and "not-verified" when no line exists. Lines holds one
// line for each function, in the order of GetFits, then one line for each pair of bodies with no function that overlaps or is near, in the
// order of the bodies, then one line for all the contacts with no function. Two bodies that are far have no line.
public sealed record FitsCheckInfo(string Verdict, IReadOnlyList<FitLine> Lines)
{
    // How many times the check read the pieces of a body, and the count of its tests that the limit of the work counts. Internal, so the answer of the
    // query to a client does not hold them: a test proves with them that no work is done two times.
    internal int BodiesRead { get; init; }

    internal long Work { get; init; }
}

// One line. Verdict is "good", "refused" or "not-verified". Each length is in mm, and it is null when it was not measured.
public sealed record FitLine(string Verdict, string? Reason)
{
    // The function, or null for bodies with no function. The bodies are null when a face is on no body, or on two, and in the line of the contacts.
    public Guid? FitId { get; init; }
    public string? Function { get; init; }
    public Guid? BodyIdA { get; init; }
    public Guid? BodyIdB { get; init; }

    // The width of the slot, the range of the function, and the total gap: the width of the slot less the width of the part. For a hole with
    // a shaft they are the true diameters. For a function of two flat faces the total gap is the distance of the two faces, below 0 when each one is behind the other.
    public double? Size { get; init; }
    public double? Minimum { get; init; }
    public double? Maximum { get; init; }
    public double? TotalGap { get; init; }

    // The gap between the faces A and B, then the gap between the two opposite faces. Null for a hole with a shaft.
    public IReadOnlyList<double>? SideGaps { get; init; }

    // The largest distance of the two axes over the common length of a hole and its shaft, when they are not in line.
    public double? AxisDistance { get; init; }

    // The two ends of the total gap when the faces are not parallel.
    public double? GapFrom { get; init; }
    public double? GapTo { get; init; }

    // How much is missing to the minimum, or is past the maximum, or how deep the faces are in each other.
    public double? TooTightBy { get; init; }
    public double? TooWideBy { get; init; }
    public double? Overlap { get; init; }

    // The box and the volume in mm3 of an overlap of the two bodies in another place than the faces of a function.
    public Aabb? OverlapPlace { get; init; }
    public double? OverlapVolume { get; init; }

    // For bodies with no function: the smallest distance of the drawn bodies, and the distance below which they are near.
    public double? NearestDistance { get; init; }
    public double? NearDistance { get; init; }

    // The contacts with no function, all in one line, so one action can give "rest" to all of them.
    public IReadOnlyList<FitContact>? Contacts { get; init; }

    // For "rest": true when the two faces are at most 0.01 mm apart.
    public bool? Touch { get; init; }

    // What the word does not count: "the travel", "the turn", "the way in", "the movement", or "the corners" of a pocket, which a tool or a nozzle makes round.
    public string? NotCounted { get; init; }

    public DatumReference? LostFace { get; init; }

    // For a function that needs four faces and has two: the only opposite face of each body, with the two widths. Null when there is none or
    // more than one, and a person must then give the faces.
    public OppositeFaces? Opposite { get; init; }

    // Where the gap is, for the check of the making. Internal, so the answer of the query to a client does not hold it. Null when no gap was measured.
    internal MeasuredGap? Gap { get; init; }

    // For "lock-turn": each pair of opposite sides, with the faces that it measures. This line is then the worst one of them.
    internal IReadOnlyList<(FitRecord Fit, FitLine Line)>? Pairs { get; init; }

    internal FlatSides? Sides { get; init; }
}

public sealed record OppositeFaces(DatumReference FaceA, DatumReference FaceB, double WidthA, double WidthB);

// One contact of two bodies with no function: its gap in mm and one of its points. Faces is the text of the field "faces" of AddFit for the
// function "rest". It is null when AddFit cannot take this contact, and Reason then says why.
public sealed record FitContact(Guid BodyIdA, Guid BodyIdB, double Gap, DatumPoint Point, string? Faces, string? Reason);

// The reasons of a line that is not good.
public static class FitReason
{
    public const string TooTight = "too tight";
    public const string TooWide = "too wide";
    public const string Overlap = "overlap";
    public const string NoFunction = "no function";
    public const string Contact = "contact with no function";
    public const string EdgeOrPoint = "contact on an edge or a point";
    public const string MeshBody = "imported STL";
    public const string FreeForm = "free form";
    public const string LostFace = "lost face";
    public const string FaceOnTwoBodies = "face on two bodies";
    public const string OneBody = "the two faces are on one body";
    public const string BodyFault = "body with a fault";
    public const string RoundFace = "round face";
    public const string NoRadius = "no known radius";
    public const string NotWhole = "not a whole turn";
    public const string NoOppositeFace = "no opposite face";
    public const string NotParallel = "faces not parallel";
    public const string NotFacing = "faces not in front of each other";
    public const string NotASlot = "not a slot and a part";
    public const string NoRange = "no range for this size";
    public const string NotInLine = "axes not in line";
    public const string HoldNotCalculated = "hold not calculated";
    public const string TurnNotCalculated = "turn not calculated";
    public const string JointOpen = "joint open";
    public const string DeclaredOverlap = "declared overlap";
    public const string HiddenPart = "a part can be hidden by the facets of the hole";
    public const string RoundFaceNear = "round face near the other body";
    public const string NearerPlace = "another place is nearer";
    public const string WorkLimit = "work limit";
}
