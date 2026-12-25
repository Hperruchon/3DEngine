namespace Design.Values;

// The word of an answer (docs/design/registry.md, section 11.1). The first word is "not verified": a verdict that nobody set
// never says that a thing is good.
public enum Verdict
{
    NotVerified,
    Refused,
    Depends,
    Good,
}

public static class Verdicts
{
    // The word in the data (section 11.1).
    public static string Token(Verdict verdict) => verdict switch
    {
        Verdict.Good => "good",
        Verdict.Depends => "depends",
        Verdict.Refused => "refused",
        _ => "not-verified",
    };

    // The verdict of a word. A word that is not in the list proves nothing.
    public static Verdict Of(string token) => Enum.GetValues<Verdict>().FirstOrDefault(verdict => Token(verdict) == token);

    // The word of a whole is the word of its worst line (section 11.4): refused, not verified, depends, good. A list with no
    // line did not check anything. The mark "stale" is not a verdict: the first row that has this mark adds its rule here.
    public static Verdict Worst(IReadOnlyCollection<Verdict> lines)
    {
        if (lines.Contains(Verdict.Refused))
            return Verdict.Refused;
        if (lines.Count == 0 || lines.Contains(Verdict.NotVerified))
            return Verdict.NotVerified;
        return lines.All(line => line == Verdict.Good) ? Verdict.Good : Verdict.Depends;
    }
}
