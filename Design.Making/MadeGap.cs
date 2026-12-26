using Design.Values;

namespace Design.Making;

// ADR-0613 items 1 to 4 (row B7.2, TASK-1221; docs/design/sheets/nervures-fabrication.md, section 7.4): the gap that two made parts have. Inside is
// the hole or the slot, and Outside is the part in it. The interval is a plain sum of the errors, so it is the worst case and never a probability.
public sealed class MadeGap
{
    private readonly double _drawn;
    private readonly FitRange _range;
    private readonly PartError _inside, _outside;

    public MadeGap(double drawn, FitRange range, PartError inside, PartError outside)
    {
        (_drawn, _range, _inside, _outside) = (drawn, range, inside, outside);
        Best = LowHigh.Exact(drawn).Plus(inside.Best).Minus(outside.Best);
        Worst = LowHigh.Exact(drawn).Plus(inside.Worst).Minus(outside.Worst);
    }

    // The gap between the best parts and between the worst parts, in mm. A gap below 0 is a tightening, and it stays below 0.
    public LowHigh Best { get; }

    public LowHigh Worst { get; }

    // The word against the range. The hold of a tight part is not here: the caller does not ask for this word then.
    public Verdict Word()
    {
        var (best, worst) = (_range.VerdictOf(Best), _range.VerdictOf(Worst));
        if (best == Verdict.NotVerified || worst == Verdict.NotVerified)
            return Verdict.NotVerified;
        if (best == Verdict.Good && worst == Verdict.Good)
            return Verdict.Good;

        // A guess proves no refusal.
        if (Best.State == ValueState.Supposed || Worst.State == ValueState.Supposed)
            return Verdict.Depends;

        // A measure tells how the parts of one person are: they are refused only when their middle is outside. A seller promises two limits, and one of
        // them can be inside. A class is refused when also the best parts do not stay inside. A joined error has no middle, so all of its gaps must be outside.
        var refused = (_inside.Kind, _outside.Kind) switch
        {
            (ErrorKind.Joined, _) or (_, ErrorKind.Joined) => best == Verdict.Refused && (Best.High < _range.Minimum || Best.Low > _range.Maximum),
            (ErrorKind.Measured, _) or (_, ErrorKind.Measured) => _range.VerdictOf(LowHigh.Exact((Best.Low!.Value + Best.High!.Value) / 2)) == Verdict.Refused,
            (ErrorKind.Limits, _) or (_, ErrorKind.Limits) => best == Verdict.Refused,
            _ => best != Verdict.Good,
        };
        return refused ? Verdict.Refused : Verdict.Depends;
    }

    // The drawn gaps that these errors permit, or null when the errors are larger than the range.
    public (double Low, double High)? PermittedDrawn()
    {
        var (low, high) = (_range.Minimum - (Worst.Low!.Value - _drawn), _range.Maximum - (Worst.High!.Value - _drawn));
        return low <= high + FitTable.OnLimit ? (low, Math.Max(low, high)) : null;
    }

    // How much one size can be wrong when the drawn gap stays, in mm to each side. Two parts with a class share the margin. When the limits of the other
    // part are known, all that they leave is for this one. Null for a part with limits, and when nothing is left.
    public double? PermittedError(bool inside)
    {
        var (own, other) = inside ? (_inside, _outside) : (_outside, _inside);
        if (own.Kind != ErrorKind.Class)
            return null;
        var (low, high) = other.Kind == ErrorKind.Class ? (0, 0) : inside ? (-other.Worst.High!.Value, -other.Worst.Low!.Value) : (other.Worst.Low!.Value, other.Worst.High!.Value);
        var margin = Math.Min(_drawn + low - _range.Minimum, _range.Maximum - _drawn - high) / (other.Kind == ErrorKind.Class ? 2 : 1);
        return margin >= 0 ? margin : null;
    }
}
