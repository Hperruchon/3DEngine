using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0814 item 4 (row B5.6, TASK-1639): does the catch of a sliding lid hold (docs/design/objects.md, sections 3.3 to 3.8). StrengthCheckId is a
// saved question of the kind "catch".
public sealed record CheckCatchQuery : Query
{
    public override string Name => "CheckCatch";
    public override int SchemaVersion => 1;

    public Guid StrengthCheckId { get; init; }
}

// Verdict is the worst word of the lines. Unverified holds what the check supposes, and NotCounted is the same for each catch.
public sealed record CatchCheckInfo(string Verdict, IReadOnlyList<CatchLine> Lines, IReadOnlyList<string> Unverified, IReadOnlyList<string> NotCounted);

// One question, with its word. Reason is a word of CatchWords, and it is null for the word "good". For the word "depends" it is the value that
// decides. For the word "not-verified" it is what is missing, or what the calculation does not know.
public sealed record CatchLine(string Name, string Verdict, string? Reason, IReadOnlyList<CatchNumber> Numbers);

// A side with no number is not known.
public sealed record CatchNumber(string Name, double? Low, double? High, string Unit);

// The words of the answer.
public static class CatchWords
{
    // The lines: the lid does not come out alone, a hand opens and closes it, the arms stay whole, the things that lie on the lid, and the play.
    public const string Falls = "falls", Opens = "opens", Breaks = "breaks", Contents = "contents", Gap = "gap";

    // What the check needs and does not have.
    public const string NoBody = "no-body", NoMaterial = "no-material", LowFilling = "low-filling", MissingValue = "missing-value", NoWay = "no-way", NoError = "no-process-value";

    // What the check found on the two bodies, and cannot calculate.
    public const string OtherJoint = "other-joint", NotInPlace = "not-in-place", Pieces = "pieces", ArmShape = "arm-shape", BoxShape = "box-shape", NotClosed = "not-closed",
        OneSide = "one-side", SidesDiffer = "sides-differ", NotHeld = "not-held", TooShort = "too-short", OutsideLaw = "outside-law", LayersAcross = "layers-across";

    // Why the arm can break: the round end of the slit is smaller than half the width of the arm.
    public const string SlitEnd = "slit-end";

    // Why the word is "refused": the lid has no catch at all, or nothing bends.
    public const string NoCatch = "no-catch", NothingBends = "nothing-bends";

    // The values that can decide.
    public const string Filling = "filling", Stiffness = "stiffness", Friction = "friction", Bump = "bump", SidePlay = "side-play", Corners = "printed-corners", Length = "length",
        Along = "arm-width", Across = "arm-height", Load = "load";

    // What the check supposes: the layers lie flat in the plate, the lid has its drawn height because the thickness of the layers is not known, the friction comes
    // from the library, and no process gives the errors of the sizes.
    public const string Layers = "layers", LayerHeight = "layer-height", LibraryFriction = "library-friction", Process = "process";

    // The numbers of the lines. The two accelerations are for a push that grows slowly and for one that starts at once. The two speeds are for a box
    // that stops at once, flat and with its opening down: below the low side the lid stays shut, and above the high side it opens.
    public const string Hold = "hold", Weight = "weight", Times = "times", Slow = "slow-push", AtOnce = "sudden-push", FlatSpeed = "speed-flat", DownSpeed = "speed-opening-down",
        Slides = "slides-at", Stuck = "stuck", OpeningForce = "opening-force", ClosingForce = "closing-force", Hand = "hand", Stretch = "stretch", Limit = "limit",
        SureMass = "sure-mass", WorstTilt = "worst-tilt", Pull = "pull", DrawnPlay = "drawn-play", MadePlay = "made-play";

    // The limits that are the same for each catch.
    public static IReadOnlyList<string> NotCounted { get; } = [.. BendingWords.NotCounted, "repeated-shake"];
}
