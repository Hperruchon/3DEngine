namespace Design.Values;

// Where a value comes from (docs/design/registry.md, section 3.2). The order goes from the weakest state to the strongest one:
// LowHigh gives the weakest state of its inputs to a result. A state that nobody set is "unknown", which proves nothing.
public enum ValueState
{
    Unknown,
    Unconfirmed,
    Supposed,
    Chosen,
    Typed,
    Measured,
    Published,
    Sheet,
    Standard,
}

// The words of the states in a saved value (ADR-0604 item 1).
public static class ValueStates
{
    // In the order of the enumeration.
    public static readonly IReadOnlyList<string> Words =
        ["unknown", "unconfirmed", "supposed", "chosen", "typed", "measured", "published", "sheet", "standard"];

    // The state of a word, or null for a text that is not in the list.
    public static ValueState? Read(string word)
    {
        for (var i = 0; i < Words.Count; i++)
        {
            if (Words[i] == word)
                return (ValueState)i;
        }

        return null;
    }
}
