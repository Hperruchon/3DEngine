using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Values;

namespace Client.App;

// Row B5.13 (TASK-0696, ADR-0318): the lid that is put on. A plate covers the box, and its rim goes into the opening.
internal sealed partial record LidPlan
{
    // How far the lid still goes up when its rim is out of the box, and the largest total gap that the card takes.
    private const double RimOut = 20, MostRimGap = 1.5, MostRimDepth = 30;

    // A lid with clips is a lid that is put on, with two arms (ADR-0864).
    internal static bool IsRim(string kind) => kind is CutForLidCommand.Rim or CutForLidCommand.Clip;

    private double RimWall(string kind) => Loaded?.Kind == kind && Values.TryGetValue("rimThickness", out var value) ? value : kind == CutForLidCommand.Clip ? 2 : 1.6;

    // The sizes of the clips: the ones of the lid, or the ones that the row B5.10 calculates.
    private (double Arm, double Width, double Slit, double Hook, double Window, double Bump, double Crest) Clip
    {
        get
        {
            double Of(string name, double other) => Loaded?.Kind == CutForLidCommand.Clip && Values.TryGetValue(name, out var value) ? value : other;
            return (Of("armLength", 34), Of("armWidth", 10), Of("slitWidth", 1.6), Of("hookLength", 2.4), Of("notchLength", 5), Of("bumpHeight", 0.8), Of("bumpCrest", 0.4));
        }
    }

    // The depth that the arms need, with free space below them. The rim makes the box deeper.
    private double ClipDepth => Clip.Arm + Math.Max(Clip.Hook, RimWall(CutForLidCommand.Clip) / 2) + 0.6;

    // The choice of another kind. The least sizes of a clip are larger than the ones of the other lids.
    public LidChoice As(LidChoice choice, string kind)
    {
        var to = choice with { Kind = kind };
        return kind != CutForLidCommand.Clip ? to : to with
        {
            Held = false,
            Thickness = Math.Max(to.Thickness, Range(to, LidField.Thickness).Low),
            RimDepth = Math.Max(to.RimDepth, Range(to, LidField.RimDepth).Low),
        };
    }

    // The gap of the card: the typed one, or the middle of what « Entrer facilement » permits on the two sides at the same time.
    private double? RimGapOf(LidChoice choice)
        => choice.RimGap ?? (RimRange is { } range ? (range.Least + range.Most) / 2 : null);

    private (double Least, double Most)? RimRange
        => FitTable.Range(FitTable.Wide, Inside[Along]) is { } one && FitTable.Range(FitTable.Wide, Inside[Across]) is { } two
            && (Math.Max(one.Minimum, two.Minimum), Math.Min(one.Maximum, two.Maximum)) is var (least, most) && least <= most ? (least, most) : null;

    // What the card says of the rim before the lid exists.
    public string RimText(LidChoice choice)
        => RimRange is { } range ? WindowTexts.Say("lid.read-rim", Shown(choice.RimDepth), Shown(range.Least), Shown(range.Most)) : WindowTexts.Say("lid.no-gap");

    private string? RimFault(LidChoice choice, LidField? changed)
    {
        // The rim keeps an empty middle at each gap that the card takes.
        var wall = RimWall(choice.Kind);
        var least = (2 * wall) + MostRimGap + 0.3;
        if (choice.Kind == CutForLidCommand.Clip)
        {
            least = (2 * (wall + ((Clip.Window + Clip.Width) / 2) + Clip.Slit)) + MostRimGap;
            var depth = ClipDepth - MostRimDepth;
            if (Math.Min(Inside[Along], Inside[Across]) < least || Inside[Open] < depth)
                return WindowTexts.Say("lid.clip-narrow", Shown(Up(least)), Shown(Up(depth)));
        }

        if (Math.Min(Inside[Along], Inside[Across]) < least)
            return WindowTexts.Say("lid.narrow-rim", Shown(least));
        return changed is null or LidField.Gap && RimGapOf(choice) is null ? WindowTexts.Say("lid.no-gap") : null;
    }

    // The rim fits on two pairs of sides, the plate rests on the walls, and the joint goes straight up.
    private IEnumerable<Command> Rimmed(LidChoice choice, Guid box, Guid step, Guid lid)
    {
        var room = RimStep == Hollow ? Box : Hollow;
        foreach (var axis in new[] { Along, Across })
        {
            var (low, high) = (Face(axis, -1), Face(axis, 1));
            yield return new AddFitCommand { Function = CutOf(choice).GapFunction, Faces = $"face:{step}:rim{low},face:{room}:{low},face:{step}:rim{high},face:{room}:{high}" };
        }

        var (under, top) = (Face(Open, -OpenSign), Face(Open, OpenSign));
        yield return new AddFitCommand { Function = FitRecord.Rest, Faces = $"face:{step}:{under},face:{RimStep}:{top}" };
        yield return new AddJointCommand
        {
            Kind = JointRecord.Slider,
            ParentBodyId = box, ParentFeatureId = RimStep, ParentElement = top,
            ChildBodyId = lid, ChildFeatureId = step, ChildElement = under,
            Distance = 0, LowerDistance = 0, UpperDistance = Limits(choice).UpperDistance,
        };
    }
}
