using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0616 and ADR-0620 (rows B5.2 and B5.8): the box and the lid of one CutForLid, for each kind of lid. Each solid is in the frame of the body.
internal interface ILidPair
{
    // The box in the owned kernel, and the same steps in the backend.
    KernelSolid? Box(Guid document, CutForLidCommand cut);

    (Action<Guid>? Run, string? Missing) Calls(IGeometryBackend backend);

    // The lid, whose faces have the identifier of the lid, and the same steps in the backend.
    KernelSolid? Plate(Guid lid);

    (Action<Guid>? Run, string? Missing) PlateCalls(IGeometryBackend backend);

    // The names of the round faces with their true curves.
    IEnumerable<(string Element, SideCurve Curve)> BoxCurves { get; }

    IEnumerable<(string Element, SideCurve Curve)> LidCurves { get; }
}

internal static class LidPair
{
    // The pair of the kind of the cut, or the code and the reason of a refusal, from the steps of the body with their sizes in effect.
    public static (ILidPair? Pair, string? Code, string? Message) Of(CutForLidCommand cut, FeatureGraph graph)
    {
        ArgumentNullException.ThrowIfNull(cut);
        if (cut.Kind == CutForLidCommand.Hinge)
            return HingeShape.Of(cut, graph);
        return LidShape.Of(cut, graph);
    }

    // The sizes that belong to one kind only, with their names in the command.
    public static IEnumerable<(string Name, double? Value)> SlideSizes(CutForLidCommand cut) =>
    [
        ("wallSide", cut.WallSide), ("grooveDepth", cut.GrooveDepth), ("grooveHeight", cut.GrooveHeight), ("lidThickness", cut.LidThickness), ("lipThickness", cut.LipThickness),
    ];

    public static IEnumerable<(string Name, double? Value)> HingeSizes(CutForLidCommand cut) =>
    [
        ("pinDiameter", cut.PinDiameter), ("pinLength", cut.PinLength), ("knuckleDiameter", cut.KnuckleDiameter), ("knuckleWidth", cut.KnuckleWidth),
        ("knuckleCount", cut.KnuckleCount), ("lidHeight", cut.LidHeight), ("wall", cut.Wall),
    ];

    public static IEnumerable<(string Name, double? Value)> CatchSizes(CutForLidCommand cut) =>
    [
        ("armLength", cut.ArmLength), ("armWidth", cut.ArmWidth), ("slitWidth", cut.SlitWidth), ("hookLength", cut.HookLength),
        ("notchLength", cut.NotchLength), ("notchDepth", cut.NotchDepth), ("bumpHeight", cut.BumpHeight), ("bumpCrest", cut.BumpCrest),
    ];

    // The reason that the sizes are not those of the kind, or null: each own size is a finite length above zero, and no size of another kind is there.
    public static string? SizeFault(CutForLidCommand cut, IEnumerable<(string Name, double? Value)> own, IEnumerable<(string Name, double? Value)> others)
    {
        foreach (var (name, value) in own)
        {
            if (value is not { } size || !(double.IsFinite(size) && size > 0))
                return $"The value {name} must be a finite number greater than zero for a lid of the kind '{cut.Kind}'.";
        }

        if (others.FirstOrDefault(size => size.Value is not null).Name is { } foreign)
            return $"The value {foreign} is not a size of a lid of the kind '{cut.Kind}'.";
        return double.IsFinite(cut.LidLengthExtra ?? 0) && double.IsFinite(cut.LidWidthExtra ?? 0) ? null
            : "The differences lidLengthExtra and lidWidthExtra must be finite numbers of millimetres.";
    }
}
