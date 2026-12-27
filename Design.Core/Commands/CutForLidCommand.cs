using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0616 item 1 (row B5.2, TASK-1225): the walls, the groove and the opening of a box that takes a lid, as one step of the log. The body is a box
// that HollowBody made hollow with one open face. Kind says how the lid opens. A "slide" needs the five sizes from WallSide to LipThickness, and a
// "hinge" needs the seven sizes from PinDiameter to Wall (ADR-0620); a size of the other kind is refused. A hinge also takes a box with no space.
// Direction is the way that a lid slides out, or the side that has the hinge, in the frame of the body. GapFunction is the name of a function of a gap (FitRecord), and the lid of CreateLid takes the middle of its range.
// LidLengthExtra and LidWidthExtra are the difference of the lid from the size that the box gives, and an absent one is 0.
// LipRise makes the lower face of each side lip a slope that goes up by this length across the groove (ADR-0869), and an absent one is a flat lip. LipThickness is then the lip at its free edge. Catch says what
// holds a closed lid that slides (ADR-0618): "none" or absent is a lid that can fall, and "arms" has two arms with a hook in the lid and two bumps in the box.
// The eight sizes of the catch are required with "arms", and they are refused without it. The command consumes the
// body and makes a new body. The record holds the inputs only.
public sealed record CutForLidCommand : Command
{
    public const string Slide = "slide";
    public const string Hinge = "hinge";
    public const string Rim = "rim";
    public const string Clip = "clip";
    public const string NoCatch = "none";
    public const string Arms = "arms";

    public override string Name => "CutForLid";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public required string Kind { get; init; }
    public required string OpenFace { get; init; }
    public required double DirectionX { get; init; }
    public required double DirectionY { get; init; }
    public required double DirectionZ { get; init; }
    public double? WallSide { get; init; }
    public double? GrooveDepth { get; init; }
    public double? GrooveHeight { get; init; }
    public double? LidThickness { get; init; }
    public double? LipThickness { get; init; }
    public double? LipRise { get; init; }
    public required string GapFunction { get; init; }
    public double? LidLengthExtra { get; init; }
    public double? LidWidthExtra { get; init; }
    public string? Catch { get; init; }
    public double? ArmLength { get; init; }
    public double? ArmWidth { get; init; }
    public double? SlitWidth { get; init; }
    public double? HookLength { get; init; }
    public double? NotchLength { get; init; }
    public double? NotchDepth { get; init; }
    public double? BumpHeight { get; init; }
    public double? BumpCrest { get; init; }
    public double? PinDiameter { get; init; }
    public double? PinLength { get; init; }
    public double? KnuckleDiameter { get; init; }
    public double? KnuckleWidth { get; init; }
    public long? KnuckleCount { get; init; }
    public double? LidHeight { get; init; }
    public double? Wall { get; init; }

    // Kind rim (ADR-0318): how deep the rim goes into the box, how thick it is, and the total gap of two opposite sides. An absent gap is
    // the middle of the range of the function. Kind clip (ADR-0864) is the same lid with two clips. It also needs the sizes of the arms, without NotchDepth:
    // RimThickness is the thickness of the arm, ArmWidth its two legs together, NotchLength the window between them, and HookLength the bar at its end.
    public double? RimDepth { get; init; }
    public double? RimThickness { get; init; }
    public double? Gap { get; init; }
}
