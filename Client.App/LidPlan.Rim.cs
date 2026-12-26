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
    private const double RimOut = 20, MostRimGap = 1.5;

    private double RimWall => Loaded?.Kind == CutForLidCommand.Rim && Values.TryGetValue("rimThickness", out var value) ? value : 1.6;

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
        var least = (2 * RimWall) + MostRimGap + 0.3;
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
