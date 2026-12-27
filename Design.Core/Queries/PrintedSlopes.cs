using Design.Kernel;
using Design.Making;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0869 (row B8.4, TASK-1723): the height that a made part goes up until two mirrored slopes stop it. The errors of the two widths change it by the
// slope, and the errors of the two heights change it directly. Each printed slope is a stair, so its place is known to half a layer only.
internal sealed class PrintedSlopes(
    double total, FitRange range, Slopes slopes, (PartError Width, PartError Height) slot, (PartError Width, PartError Height) part, PrintedHeights.Side slotSide,
    PrintedHeights.Side partSide)
{
    private PrintedHeights.Side[] Layered => [.. new[] { slotSide, partSide }.Where(side => side.IsLayered)];

    public IReadOnlyList<PlateFace> Plates => [.. Layered.Select(side => side.Part.Plate).OfType<PlateFace>()];

    public LowHigh Best => Gap(slot.Width.Best, part.Width.Best, slot.Height.Best, part.Height.Best).Plus(Stair(null));

    public LowHigh Worst => Gap(slot.Width.Worst, part.Width.Worst, slot.Height.Worst, part.Height.Worst).Plus(Stair(null));

    // The state of the errors alone. The thickness of the layers can still be unknown.
    public ValueState ErrorState => Gap(slot.Width.Worst, part.Width.Worst, slot.Height.Worst, part.Height.Worst).State;

    public (Verdict Word, string? Reason) Word(string drawnVerdict) => Layered.All(side => side.Part.Plate is { Reason: null })
        ? Word(null, drawnVerdict) : (Verdict.NotVerified, MakingReason.NoPlateFace);

    // The answer for each usual thickness of the layers of the two parts. A printer with no first layer gives none.
    public IReadOnlyList<LayerChoice> Choices(string drawnVerdict) => Layered.Any(side => side.Part.Layers([], PrintedHeights.Thicknesses[0]) is null) ? [] : [.. PrintedHeights.Thicknesses.Select(thickness =>
    {
        var worst = Gap(slot.Width.Worst, part.Width.Worst, slot.Height.Worst, part.Height.Worst).Plus(Stair(thickness));
        return new LayerChoice(thickness, [], new MadeRange(worst.Low!.Value, worst.High!.Value), Verdicts.Token(Word(thickness, drawnVerdict).Word));
    })];

    // Two sides share the error of a width, so a half of it changes the height.
    private LowHigh Gap(LowHigh slotWidth, LowHigh partWidth, LowHigh slotHeight, LowHigh partHeight)
        => LowHigh.Exact(total).Plus(slotWidth.Minus(partWidth).Times(LowHigh.Exact(slopes.Across / 2))).Plus(slotHeight).Minus(partHeight);

    private (Verdict Word, string? Reason) Word(double? thickness, string drawnVerdict)
    {
        var stair = Stair(thickness);
        var best = Gap(slot.Width.Best, part.Width.Best, slot.Height.Best, part.Height.Best);
        var worst = Gap(slot.Width.Worst, part.Width.Worst, slot.Height.Worst, part.Height.Worst);
        Verdict[] plain = [range.VerdictOf(best), range.VerdictOf(worst)];
        Verdict[] printed = [range.VerdictOf(best.Plus(stair)), range.VerdictOf(worst.Plus(stair))];
        var guessed = worst.Plus(stair).State == ValueState.Supposed || best.State == ValueState.Supposed;

        // Half a layer is the limit of a stair and not its true height, so a stair refuses nothing. A class refuses as for a flat gap. Each other error
        // refuses only when all of its gaps are outside, also with the stair.
        var isClass = new[] { slot.Width, slot.Height, part.Width, part.Height }.All(error => error.Kind == ErrorKind.Class);
        var refused = !guessed && (isClass ? plain[0] != Verdict.Good
            : best.Plus(stair).High < range.Minimum - FitTable.OnLimit || best.Plus(stair).Low > range.Maximum + FitTable.OnLimit);
        var word = plain.Concat(printed).Contains(Verdict.NotVerified) ? Verdict.NotVerified
            : printed.All(one => one == Verdict.Good) && !guessed ? Verdict.Good
            : refused ? Verdict.Refused : Verdict.Depends;
        var (told, reason) = CheckMakingQueryHandler.Word(word, guessed, drawnVerdict);
        return (told, told == Verdict.Depends && !guessed && plain.All(one => one == Verdict.Good) ? MakingReason.LayersDecide : reason);
    }

    // Half a layer for each printed slope, and half a layer more when the floor of the gap is not at the top of a layer.
    private LowHigh Stair(double? thickness)
    {
        var sum = LowHigh.Exact(0);
        foreach (var side in Layered)
        {
            var (layers, state) = side.Part.Layers([], thickness)!.Value;
            var up = -side.Part.Down!.Value;
            var plate = side.Solid.Polygons.Min(polygon => polygon.Vertices.Min(point => FlatGap.Point.Of(point).Dot(up)));
            var heights = side.Faces.SelectMany(face => face.Pieces).SelectMany(piece => piece).Select(point => point.Dot(up) - plate).ToList();

            // The floor is under the highest point of the slopes for a part that is printed as it stands, and over the lowest one for a part upside down.
            var length = side == slotSide ? slopes.SlotHeight : slopes.PartHeight;
            var floor = side.IsUpright ? heights.Max() - length : heights.Min() + length;
            var step = (double)(heights.Min() < (double)layers.First ? Math.Max(layers.First, layers.Layer) : layers.Layer);
            var onLayer = floor <= FitTable.OnLimit || layers.Printed(floor, floor).Any(height => Math.Abs((double)height - floor) <= FitTable.OnLimit);
            var half = (onLayer ? 1 : 2) * step / 2;
            sum = sum.Plus(new LowHigh(-half, 0, half, state));
        }

        return sum;
    }
}
