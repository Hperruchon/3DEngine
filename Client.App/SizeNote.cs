namespace Client.App;

// ADR-0245 item 8 (phase P12, TASK-0558): what an edit of a size changed, for the status line. The checks run again as before:
// after the edit, the host starts a new check of the overlaps. When the first check that started after the
// edit ends, the note compares its overlaps with the overlaps of the last check that ended before the edit, as "Size set · 1 new
// overlap: Knob and Bracket". The note stays until the next check ends, and the next edit of a size starts a new note. The note is
// presentation (ADR-0007): nothing enters the Document.
internal sealed class SizeNote(OverlapCheck check)
{
    public static string SetText => WindowTexts.Say("size.set");
    public static string NoNewText => WindowTexts.Say("size.none");

    // The most pairs that the note names; the count names the others.
    public const int Named = 2;

    private bool _waiting;
    private IReadOnlyList<OverlapPair>? _before;
    private int _after;
    private int? _shown;
    private string? _text;

    // At an applied edit: the overlaps of the last check that ended, and the count of the checks that started.
    public void Start()
    {
        (_waiting, _before, _after, _shown, _text) = (true, check.Pairs, check.Computed, null, null);
    }

    // In each frame: the note, or null. Name gives the shown name of a body.
    public string? Text(Func<Guid, string> name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (!_waiting)
            return null;
        if (_shown is null)
        {
            if (check.Ended <= _after)
                return null;
            _shown = check.Ended;
            _text = Of(_before, check.Pairs, name);
            return _text;
        }

        if (check.Ended > _shown)
        {
            (_waiting, _text) = (false, null);
            return null;
        }

        return _text;
    }

    // The text of the note from the overlaps before and after the edit. A check that did not end before the edit counts as no
    // overlap; a check that did not end after the edit gives the text of a check that did not end.
    internal static string Of(IReadOnlyList<OverlapPair>? before, IReadOnlyList<OverlapPair>? after, Func<Guid, string> name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (after is null)
            return $"{SetText} · {WindowTexts.Say("size.not-checked")}";
        var old = (before ?? []).ToHashSet();
        var added = after.Where(pair => !old.Contains(pair)).ToList();
        var gone = old.Count(pair => !after.Contains(pair));
        var parts = new List<string> { SetText };
        if (added.Count > 0)
        {
            var named = string.Join(", ", added.Take(Named).Select(pair => WindowTexts.Say("size.pair", name(pair.A), name(pair.B))));
            if (added.Count > Named)
                named = WindowTexts.Say("size.more", named, added.Count - Named);
            parts.Add(added.Count == 1 ? WindowTexts.Say("size.new-one", named) : WindowTexts.Say("size.new-many", added.Count, named));
        }
        if (gone > 0)
            parts.Add(gone == 1 ? WindowTexts.Say("size.gone-one") : WindowTexts.Say("size.gone-many", gone));
        if (added.Count == 0 && gone == 0)
            parts.Add(NoNewText);
        return string.Join(" · ", parts);
    }
}
