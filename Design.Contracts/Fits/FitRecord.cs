using Design.Contracts.Sketch;

namespace Design.Contracts.Fits;

// ADR-0298 item 1 (row B1.1, TASK-0659): the function of the gap between two faces of two bodies. The opposite faces are the second
// side of a slot and of the part inside it, or null. Minimum and Maximum are the limits of the total gap that a person typed, in the
// length unit of the Document, or null: the range then comes from the table of the function. Source says where the typed limits come
// from. The record holds no verdict.
public sealed record FitRecord(
    Guid Id, string Function, DatumReference FaceA, DatumReference FaceB, DatumReference? OppositeA, DatumReference? OppositeB,
    double? Minimum, double? Maximum, string? Source) : IDesignRecord
{
    // The ten functions (docs/design/registry.md, section 11.6).
    public const string Rest = "rest";
    public const string SlideFine = "slide-fine";
    public const string SlideWide = "slide-wide";
    public const string TurnFine = "turn-fine";
    public const string TurnWide = "turn-wide";
    public const string Center = "center";
    public const string DropIn = "drop-in";
    public const string Press = "press";
    public const string LockTurn = "lock-turn";
    public const string NeverTouch = "never-touch";

    public static readonly IReadOnlyList<string> Functions =
        [Rest, SlideFine, SlideWide, TurnFine, TurnWide, Center, DropIn, Press, LockTurn, NeverTouch];
}
