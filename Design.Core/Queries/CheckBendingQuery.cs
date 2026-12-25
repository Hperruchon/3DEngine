using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Mechanics.Bars;

namespace Design.Core.Queries;

// ADR-0803 (row S4.1, TASK-1617): does a thin part hold when a force pushes on it? One face holds the part. The force acts at a point, in a
// direction across the line that is square to the held face. The body gives its material and its filling (GetMaking).
public sealed record CheckBendingQuery : Query
{
    public override string Name => "CheckBending";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }

    // The face that is held, as GetFaces names it.
    public required Guid HeldFeatureId { get; init; }
    public required string HeldElement { get; init; }
    public Guid? HeldItemId { get; init; }

    // Where the force acts, and where it goes.
    public required double X { get; init; }
    public required double Y { get; init; }
    public required double Z { get; init; }
    public required double Dx { get; init; }
    public required double Dy { get; init; }
    public required double Dz { get; init; }

    // True puts the force in the middle of the width of the part at this place.
    public bool Middle { get; init; }

    // N. The force is between the two.
    public required double ForceLow { get; init; }
    public required double ForceHigh { get; init; }
}

// The bar that the solid gives, as it is drawn, in mm: its length, and its smallest and largest cut on the way from the force to the held end.
// Force is the place of the force. Held is the middle of the cut at the held end, and Area and SecondMoment are the ones of this cut.
public sealed record BendingBar(double Length, double Width, double Thickness, double Area, double SecondMoment, DatumPoint Force, DatumPoint Held);

// The answer. Verdict is a word of registry.md, section 11.1. Bend is in mm, for a short load, and Strain is a part of 1. A side that is not known
// is null. Decides is the value that changes the word "depends". Reasons says why the word is "not-verified". NotCounted is the same for each
// part. Bar is null when the solid gives no bar. GoodForce is the largest force, up to ForceHigh, that has the word "good", in N. CornerFrom and
// CornerTo are the smallest and the largest radius, as drawn, that each corner at the held end can have for the word "good". They are null when
// there is no bar, or when it is too thin for a round corner.
public sealed record BendingInfo(
    Guid BodyId,
    string Verdict,
    string? Decides,
    IReadOnlyList<string> Reasons,
    BendingBar? Bar,
    double? BendLow,
    double? BendHigh,
    double? StrainLow,
    double? StrainHigh,
    double? StrainLimit,
    double? GoodForce,
    double? CornerFrom,
    double? CornerTo,
    string? Condition,
    IReadOnlyList<string> NotCounted);

// The words of the answer that do not come from the laws of the bar.
public static class BendingWords
{
    // A value that the calculation needs is missing, or nobody confirmed it.
    public const string MissingValue = "missing-value";

    public const string NoMaterial = "no-material", LowFilling = "low-filling";

    // Why the solid gives no bar.
    public const string RoundFace = "round-face", OffPart = "off-part", AlongBar = "along-bar", NotOnFace = "not-on-face", Curved = "curved", Shoulder = HeldBar.Shoulder,
        ThinBody = "thin-body", Pieces = "pieces", HeldElsewhere = "held-elsewhere", TooComplex = "too-complex";

    // The limits that are the same for each part.
    public static IReadOnlyList<string> NotCounted { get; } = ["wear", "dust", "long-load", "fall", "heat"];

    // Each reason that a client can get. A client that says one reason only says the first one of this list.
    public static IReadOnlyList<string> Reasons { get; } =
    [
        NoMaterial, LowFilling, MissingValue,
        RoundFace, OffPart, AlongBar, NotOnFace, Curved, Shoulder, ThinBody, Pieces,
        HeldElsewhere, TooComplex,
        HeldBar.TooLarge, HeldBar.Short, HeldBar.Wide, HeldBar.Hole, HeldBar.NotStraight, HeldBar.Beside, HeldBar.Askew, HeldBar.LargeBend, HeldBar.Sideways,
        HeldBar.ThinWall,
    ];
}
