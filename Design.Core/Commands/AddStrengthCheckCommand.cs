using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0814 item 1 (row B5.6, TASK-1639): keeps a question about the strength of a part. A check gives the answer, and the project does not keep it.
public sealed record AddStrengthCheckCommand : Command
{
    public override string Name => "AddStrengthCheck";
    public override int SchemaVersion => 1;

    public required string CheckName { get; init; }
    public required string Kind { get; init; }
    public required Guid BodyId { get; init; }
    public Guid? OtherBodyId { get; init; }

    // A decimal text in grams.
    public string? ContentsMass { get; init; }

    // ADR-0837 item 1: only for the kind "whole". StrengthFaces gives the form of the two lists.
    public string? HeldFaces { get; init; }
    public string? Forces { get; init; }
    public Guid? MotionId { get; init; }
}
