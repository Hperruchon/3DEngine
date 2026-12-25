using Design.Contracts;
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

// Verdict is the word of the worst line, and "not-verified" when no line exists. Lines has the order of CheckFits. A line for a surface in the air
// comes after the line of its gap.
public sealed record MakingCheckInfo(string Verdict, IReadOnlyList<MakingLine> Lines);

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
    public const string Layers = "layers not calculated";
    public const string PartsDecide = "the made parts decide";
    public const string OutOfRange = "errors larger than the range";
    public const string SurfaceInAir = "surface in the air";
}
