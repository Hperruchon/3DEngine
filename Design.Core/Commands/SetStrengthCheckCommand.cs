using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0814 item 1 (row B5.6, TASK-1639): gives a question about the strength its new values. A value that is not given is removed.
public sealed record SetStrengthCheckCommand : Command
{
    public override string Name => "SetStrengthCheck";
    public override int SchemaVersion => 1;

    public required Guid StrengthCheckId { get; init; }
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
