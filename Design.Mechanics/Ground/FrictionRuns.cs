using Design.Values;

namespace Design.Mechanics.Ground;

// One run of a motion with one friction. HasSlip: a contact slid, or a part landed (GroundPiece). A landing can slide in its shock.
public readonly record struct FrictionRun(double Friction, Verdict Word, bool HasSlip);

// The word of a motion on a floor whose friction is between two ends (docs/design/sheets/sol-chocs-marche.md, section 6.7).
public static class FrictionRuns
{
    // The frictions go up, and the first one is the lowest that the floor can have. When nothing slides in its whole run, the same forces hold with each higher
    // friction, so this one run is the answer for all of them. When something slides, each friction gets its own run. The frictions between them have no run (the
    // row S7.18 looks there), so the word is then at most "it depends".
    public static (Verdict Word, IReadOnlyList<FrictionRun> Runs) Of(IReadOnlyList<double> frictions, ValueState state, Func<double, (Verdict Word, bool HasSlip)> run)
    {
        if (frictions.Count == 0 || !frictions.Zip(frictions.Skip(1), (low, high) => low < high).All(goesUp => goesUp))
            throw new ArgumentException("The frictions go up.", nameof(frictions));
        FrictionRun One(double friction) => run(friction) is var (word, hasSlip) ? new(friction, word, hasSlip) : default;

        List<FrictionRun> runs = [One(frictions[0])];
        if (runs[0].HasSlip)
            runs.AddRange(frictions.Skip(1).Select(One));
        return (state <= ValueState.Unconfirmed ? Verdict.NotVerified : Common([.. runs.Select(one => one.Word)], state == ValueState.Supposed, !runs[0].HasSlip), runs);
    }

    // The word of runs with different values. Supposed: nobody wrote these values, so their word is at most "it depends". CoversAll: there is no value between them.
    internal static Verdict Common(IReadOnlyList<Verdict> words, bool isSupposed, bool coversAll)
    {
        if (words.Contains(Verdict.NotVerified))
            return Verdict.NotVerified;
        return isSupposed || words.Distinct().Count() > 1 || !coversAll && words[0] == Verdict.Good ? Verdict.Depends : words[0];
    }
}
