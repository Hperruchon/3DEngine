using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0837 (row S8.10, TASK-1674): how far does a whole part bend, and does it hold (docs/design/sheets/resistance.md). StrengthCheckId is a saved question of the kind "whole".
// The answer is a CalculationAnswer: the short form and a run give the same lines, and a run writes them beside the project.
public sealed record CheckStrengthQuery : Query
{
    public override string Name => "CheckStrength";
    public override int SchemaVersion => 1;

    public Guid StrengthCheckId { get; init; }
}

// The words of the answer. A fault of the calculation of the solid is a word too: its name in SolidFault, in small letters, such as "lifts-off".
public static class StrengthWords
{
    // The lines: how far the part bends, if it breaks, and what stops the calculation or its word.
    public const string Bend = "bend", Strength = "strength", Stress = "stress", Part = "part", Material = "material", Held = "held", Load = "load", Motion = "motion";

    // The part of an answer while a run works.
    public const string NotEnded = "not-ended";

    // The word is "not verified" because nobody gives the largest bend that is permitted.
    public const string NoLimit = "no-limit";

    // The line that says if the part breaks. The highest stress is not known, or it is known and nothing judges it yet: the fold of a thin part and the tested list are missing (row S8.14).
    public const string StressNotVerified = "stress-not-verified", StressNotJudged = "stress-not-judged";
    public const string StrengthMissing = "strength-missing";

    public const string NoBody = "no-body", NotClosed = "not-closed", FaceGone = "face-gone", FaceNotFound = "face-not-found", LargeBend = "large-bend";

    // The person gives no held face, or no force. With no force, the part bends under its own weight only.
    public const string NoHeldFace = "no-held-face", NoForce = "no-force";

    // A force acts on a face that is held: what holds the face takes this force, and the bend shows nothing of it.
    public const string ForceOnHeldFace = "force-on-held-face";

    // A motion has many instants, and the stress is calculated at one of them: the one that bends the part the most. Another one can have more stress.
    public const string OneInstant = "one-instant";

    // Why a motion gives no forces for this part.
    public const string FreeMachine = "free-machine", NotInTheMotion = "not-in-the-motion", MovesAndIsHeld = "moves-and-is-held", MassMissing = "mass-missing", JointWithNoFace = "joint-with-no-face",
        JointOfAnotherPart = "joint-of-another-part", ForceNotKnown = "force-not-known";

    // What the forces of the motion leave out, when the machine has one. NoMotor: the calculation follows the order of a joint, or holds it at its place, and nothing in the project does that.
    public const string Transmission = "transmission", Floor = "floor", NoMotor = "no-motor";

    // The numbers. The first four are the largest movement on the finest of three grids, the error of the grids, their sum, and the one of each grid. Each is for the worst instant.
    public const string Movement = "movement", GridError = "grid-error", MovementHigh = "movement-high", Coarse = "coarse-grid", Middle = "middle-grid", Fine = "fine-grid",
        PlaceX = "place-x", PlaceY = "place-y", PlaceZ = "place-z", Force = "force", Weight = "weight", Instant = "instant", Instants = "instants", GridsDone = "grids-done", GridsInAll = "grids-in-all",
        InPlane = "strength-in-plane", Across = "strength-across", Slip = "strength-slip";

    // The highest stress of the part, how far it can be from the one with no grid error, and the most that it can be. StressWhereKnown takes the place of Highest when a place has no number:
    // it is the highest one of the other places only.
    public const string Highest = "highest-stress", StressWhereKnown = "stress-where-known", StressError = "stress-error", StressHigh = "stress-high";

    // The self check: the forces of the supports against the forces of the question and the weight of the drawn volume.
    public const string SupportsBalance = "supports-balance";

    // The limits that are the same for each part: the layers of a print bend as the weaker direction, the weight goes along -Z when there is no motion, a motor follows its orders with no
    // lag, each body has its high mass, only some instants are calculated, and a thin part can fold sideways.
    public static IReadOnlyList<string> NotCounted { get; } = [.. BendingWords.NotCounted, "layer-direction", "other-way-up", "motor-lag", "low-masses", "between-instants", "fold-sideways"];

    // The number of the method is the same for each device, so this name is the same too.
    internal static string Of(Enum fault) => string.Concat(fault.ToString().Select((letter, at) => char.IsUpper(letter) ? $"{(at > 0 ? "-" : "")}{char.ToLowerInvariant(letter)}" : $"{letter}"));
}
