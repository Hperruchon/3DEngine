using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0613 (row B7.2, TASK-1221): the gap that each function has when the parts are made. BodyIds is one identifier or more, separated by commas, and
// the lines are those of these bodies; null is each body. ProcessId is a data sheet that takes the place of the process of these bodies, to compare
// two ways to make them. It changes no Document, and a bought part stays bought.
public sealed record CheckMakingQuery : Query
{
    public override string Name => "CheckMaking";
    public override int SchemaVersion => 1;
    public string? BodyIds { get; init; }
    public Guid? ProcessId { get; init; }
}

// Verdict is the word of the worst line, those of the parts too, and "not-verified" when no line exists. Lines has the order of CheckFits. A line for a
// surface in the air comes after the line of its gap. Parts has each body that a person makes, and no bought part.
public sealed record MakingCheckInfo(string Verdict, IReadOnlyList<MakingLine> Lines, IReadOnlyList<PartCheck> Parts)
{
    // Row B7.3 (ADR-0816): one line for each saved question about a catch of these bodies. Verdict counts them.
    public IReadOnlyList<MadeCatch> Catches { get; init; } = [];
}

// How a printed catch comes out. Verdict is the word of CheckCatch about the lid alone, and "not-verified" when a value of the print is missing.
public sealed record MadeCatch(Guid StrengthCheckId, string Verdict, string? Reason)
{
    public IReadOnlyList<MissingValue> Missing { get; init; } = [];

    // What CheckCatch supposes: words of CatchWords.
    public IReadOnlyList<string> Supposes { get; init; } = [];

    public string? NotCounted { get; init; }
}

// The face of a part that lies on the plate of the printer, with the area in mm2 of each flat face there. Face is null when the body has no such face.
// Calculated is false when a person typed which side is down. Reason is not null when the face is not sure, so no height of this part has a word.
public sealed record PlateFace(Guid BodyId, DatumReference? Face, double Area, bool Calculated, string? Reason)
{
    // A round face that can come lower than the plate. The check does not know its lowest point.
    public DatumReference? UnknownFace { get; init; }
}

// The coarsest class that the two parts can have in their sheets and that gives "good" with a usual thickness of the layers, in mm.
public sealed record ClassChoice(string Class, double Layer);

// The gap with one thickness of the layers, in mm. PrintedGaps are the gaps with no other error, and Worst is the gap between the worst parts.
public sealed record LayerChoice(double Layer, IReadOnlyList<double> PrintedGaps, MadeRange Worst, string Verdict);

// ADR-0615 (row B7.4, TASK-1224): one body on the plate of its printer, and its thinnest wall.
public sealed record PartCheck(Guid BodyId, Guid? ProcessId, PlateLine Plate, WallLine Wall)
{
    // The face on the plate, for a part with layers.
    public PlateFace? PlateFace { get; init; }

    // Row B7.10: the surfaces in the air while the part is printed. They are information and change no word. Null when nobody said that the part is made in
    // layers or which side is down, or when its shape was not read.
    public AirSurfaces? InAir { get; init; }
}

// The area in mm2, and each face that has a part of it, the largest first. A face that is not in the air has no entry.
public sealed record AirSurfaces(double Area, IReadOnlyList<AirFace> Faces);

// Face is the reference that GetFaces gives, so a client can mark the face. Area is only the part of the face that is in the air: a round face has the
// facets that look down.
public sealed record AirFace(DatumReference Face, double Area);

// Length and Width are the sides of the part when it stands straight on the plate, in mm. For a round part they are those of its flat facets, and the
// word counts the true surface. Null when nobody said which side is down.
public sealed record PlateLine(string Verdict, string? Reason)
{
    public double? Length { get; init; }
    public double? Width { get; init; }
    public double? Height { get; init; }
    public IReadOnlyList<MissingValue> Missing { get; init; } = [];

    // The word is about the size only. This names what has no place in it, and it is null when the body has no size.
    public string? NotCounted { get; init; }
}

// The thinnest wall of the body against its limit, in mm. RequirementId is the requirement that gives the limit, and null when the process gives it.
public sealed record WallLine(string Verdict, string? Reason)
{
    public double? Thickness { get; init; }
    public double? Limit { get; init; }
    public Guid? RequirementId { get; init; }
    public IReadOnlyList<MissingValue> Missing { get; init; } = [];
}

// One line. Verdict is "good", "depends", "refused" or "not-verified". Each length is in mm, and it is null when it was not calculated.
public sealed record MakingLine(string Verdict, string? Reason)
{
    public Guid? FitId { get; init; }
    public string? Function { get; init; }
    public Guid? BodyIdA { get; init; }
    public Guid? BodyIdB { get; init; }

    // The body that has the surface in the air, for a line of a surface. Null for the line of a gap.
    public Guid? SurfaceBodyId { get; init; }

    // The drawn gap, as CheckFits gives it, with its word and its reason.
    public double? Size { get; init; }
    public double? Minimum { get; init; }
    public double? Maximum { get; init; }
    public double? TotalGap { get; init; }
    public string? DrawnVerdict { get; init; }
    public string? DrawnReason { get; init; }

    // The gap between the best parts, and the gap between the worst parts. A tightening is below 0.
    public MadeRange? Best { get; init; }
    public MadeRange? Worst { get; init; }

    // The drawn gaps that these errors permit. Null when the errors are larger than the range, or when the word has no range.
    public MadeRange? PermittedGap { get; init; }

    // The two sizes, the one of the body A first. Empty when no gap was measured.
    public IReadOnlyList<MadeSize> Sizes { get; init; } = [];

    // For a gap along the direction in which the layers go up. The gaps that the layers give with no other error: two of them when a face is in the middle of
    // a layer.
    public IReadOnlyList<double> PrintedGaps { get; init; } = [];

    // For a slanted lip that no thickness makes good with the classes of the sheets. Null when no class of the sheets helps.
    public ClassChoice? Better { get; init; }

    // What the word supposes: layers of one thickness. Null for a gap that has no height.
    public string? Supposes { get; init; }

    // The answer for the usual thicknesses, when the word is not "good" and the other values are known.
    public IReadOnlyList<LayerChoice> Layers { get; init; } = [];

    // True when no other height of the slot has a better word with these layers.
    public bool NoHeightWorks { get; init; }

    public IReadOnlyList<PlateFace> PlateFaces { get; init; } = [];

    // For a surface in the air: how much it can go down, in mm, before it touches the other part in the worst case. CanRub is true when the typed drop is more.
    public double? PermittedDrop { get; init; }
    public bool CanRub { get; init; }

    // What the project must have before this line can have a word.
    public IReadOnlyList<MissingValue> Missing { get; init; } = [];

    // What the word does not count, as in CheckFits.
    public string? NotCounted { get; init; }
}

public sealed record MadeRange(double Low, double High);

// One size of a gap. Feature is "inside" for a slot, "hole", or "outside" for the part in it. Best and Worst are how much the made size is below or
// above the drawn one. PermittedError is how wrong this size can be to each side when the drawn gap stays. Decides is true when this size has the
// largest error, and the word is not "good".
public sealed record MadeSize(
    Guid BodyId, Guid? ProcessId, string Feature, string? GradeBest, string? GradeWorst, MadeRange? Best, MadeRange? Worst, double? PermittedError, bool Decides);

// Key is "process", "material", "down", "error for this size", or the key of a value of the process.
public sealed record MissingValue(Guid BodyId, string Key);

// The reasons of a line that is not good. HoldNotCalculated and the reasons of the drawn gap are in FitReason.
public static class MakingReason
{
    public const string NoProcess = "no process";
    public const string ValueMissing = "missing value";
    public const string NotConfirmed = "value not confirmed";
    public const string Guessed = "guessed value";
    public const string Drawing = "see the drawn gap";
    public const string NoRule = "no rule for this function";
    public const string Tilted = "tilted gap";
    public const string LayersDecide = "the layers decide";
    public const string FixedLayers = "layers of one thickness";
    public const string NoPlateFace = "no flat face known on the plate";
    public const string AcrossLayers = "arm not flat in the layers";
    public const string Catch = "see the check of the catch";
    public const string PartsDecide = "the made parts decide";
    public const string LongSize = "longer than the measured parts";
    public const string MeasuredErrors = "measured errors larger than the range";
    public const string OutOfRange = "errors larger than the range";
    public const string SurfaceInAir = "surface in the air";

    // The plate and the walls (ADR-0615).
    public const string TooHigh = "higher than the machine";
    public const string TooLarge = "larger than the plate";
    public const string ClosedCorner = "closed corner";
    public const string TurnThePart = "turn the part on the plate";
    public const string NoTurnFound = "no turn found";
    public const string NearLimit = "too near the limit";
    public const string ThinWall = "wall below the limit";
    public const string NoOppositeSide = "no opposite side";
    public const string SearchStopped = "search not complete";
}
