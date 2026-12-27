namespace Design.Contracts.Sizes;

// ADR-0878 (row B17.4, TASK-1739): a size that has a name, for example paroi = 3.2. Kind is "length" or "number".
// Formula has the decimal point, a comma between two arguments, and each other size as its id in braces: a rename changes no formula.
public sealed record NamedSizeRecord(Guid Id, string Name, string Formula, string Kind) : IDesignRecord;
