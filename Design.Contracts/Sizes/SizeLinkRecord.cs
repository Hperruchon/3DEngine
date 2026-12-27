namespace Design.Contracts.Sizes;

// ADR-0878 (row B17.4, TASK-1739): the formula of one field of a step, or of one constraint of a sketch. TargetId and Field are the key.
// The step keeps its number: the link says what the person wants, and it never changes a shape.
public sealed record SizeLinkRecord(Guid Id, Guid TargetId, string Field, string Formula) : IDesignRecord;
