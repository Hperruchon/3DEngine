using Design.Values;

namespace Design.Making;

// The two surfaces of one part along the height that its layers have, each between two heights over the plate in mm. Layers is null for a part that keeps its
// drawn size in this direction.
public sealed record LayeredSize((double Low, double High) Bottom, (double Low, double High) Top, LayerHeight? Layers)
{
    internal decimal Drawn => ((decimal)Top.Low + (decimal)Top.High - (decimal)Bottom.Low - (decimal)Bottom.High) / 2;

    internal IEnumerable<decimal> Printed
        => Layers is null ? [Drawn] : Layers.Printed(Bottom.Low, Bottom.High).SelectMany(bottom => Layers.Printed(Top.Low, Top.High).Select(top => top - bottom));
}

// ADR-0816 item 2 (row B7.3, TASK-1644): the gap between two parts when the height of one or of the two is a whole number of layers. The errors of the
// process come on top of it, as for each other gap.
public sealed class LayeredGap
{
    // More tries than this prove nothing.
    private const int MostHeights = 100_000;

    private readonly double _drawn;
    private readonly FitRange _range;
    private readonly PartError _inside, _outside;
    private readonly LayeredSize _slot, _tongue;
    private readonly List<MadeGap> _made;

    public LayeredGap(double drawn, FitRange range, (PartError Inside, PartError Outside) errors, LayeredSize slot, LayeredSize tongue)
    {
        ArgumentNullException.ThrowIfNull(slot);
        ArgumentNullException.ThrowIfNull(tongue);
        (_drawn, _range, (_inside, _outside), _slot, _tongue) = (drawn, range, errors, slot, tongue);
        Gaps = [.. slot.Printed.SelectMany(high => tongue.Printed.Select(thick => GapOf(high, thick))).Distinct().Order()];
        _made = [.. Gaps.Select(gap => new MadeGap(gap, range, _inside, _outside))];
        (Best, Worst) = (Whole(made => made.Best), Whole(made => made.Worst));
    }

    // The gaps that the layers give with no other error, the least first.
    public IReadOnlyList<double> Gaps { get; }

    public LowHigh Best { get; }

    public LowHigh Worst { get; }

    // True when one of the parts can lose its last layer here. Such a part does not exist.
    public bool HasNoLayer => _slot.Printed.Concat(_tongue.Printed).Any(size => size <= 0);

    // The word of each possible gap, or "depends" when they do not agree.
    public Verdict Word()
    {
        if (HasNoLayer)
            return Verdict.NotVerified;
        var words = _made.Select(made => made.Word()).Distinct().ToList();
        return words.Contains(Verdict.NotVerified) ? Verdict.NotVerified : words.Count == 1 ? words[0] : Verdict.Depends;
    }

    // True when each other height of the slot is refused too, with its lower surface where it is. It is a proof: a search that is too long gives false.
    public bool NoHeightWorks()
    {
        if (_slot.Layers is not { } layers)
            return false;
        var (least, most) = ((decimal)(_range.Minimum - (Worst.High!.Value - Gaps[^1])), (decimal)(_range.Maximum - (Worst.Low!.Value - Gaps[0])));
        foreach (var bottom in layers.Printed(_slot.Bottom.Low, _slot.Bottom.High))
        {
            foreach (var thick in _tongue.Printed)
            {
                // The gap grows by one layer from each height to the next.
                var first = (decimal)GapOf(layers.First - bottom, thick);
                var (from, to) = (Math.Max(0, Math.Floor((least - first) / layers.Layer) - 1), Math.Ceiling((most - first) / layers.Layer) + 1);
                if (to - from > MostHeights)
                    return false;
                for (var layer = from; layer <= to; layer++)
                {
                    // A slot has an upper surface above its lower one.
                    if (layers.HeightOf(layer) > bottom && new MadeGap(GapOf(layers.HeightOf(layer) - bottom, thick), _range, _inside, _outside).Word() != Verdict.Refused)
                        return false;
                }
            }
        }

        return true;
    }

    private double GapOf(decimal high, decimal thick) => (double)Math.Round((decimal)_drawn + (high - _slot.Drawn) - (thick - _tongue.Drawn), 9);

    private LowHigh Whole(Func<MadeGap, LowHigh> side) => new(_made.Min(made => side(made).Low), null, _made.Max(made => side(made).High), side(_made[0]).State);
}
