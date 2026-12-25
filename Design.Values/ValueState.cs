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
