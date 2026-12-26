namespace Design.Contracts.Strength;

// ADR-0814 item 1 (row B5.6, TASK-1639): one question about the strength of a part, such as "does the catch of the lid hold". The project keeps the
// question and never the answer. BodyId is the part, and OtherBodyId is the part that it holds on. Each one is the identifier that the body has from its
// first step, so a later cut keeps the question. ContentsMass is a decimal text in grams: what the lid carries, or null when nobody said it.
public sealed record StrengthCheckRecord(Guid Id, string Name, string Kind, Guid BodyId, Guid? OtherBodyId, string? ContentsMass) : IDesignRecord
{
    // The catch of a lid that slides. BodyId is the lid, and OtherBodyId is its box.
    public const string Catch = "catch";
}
