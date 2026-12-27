using Design.Contracts;

namespace Design.Core.Commands;

/// <summary>
/// Section 8 of forme-libre: the base is exact again.
/// The pulls and the creases go away; an undo gives them back.
/// </summary>
public sealed record UnfreeBaseCommand : Command
{
    public override string Name => "UnfreeBase";
    public override int SchemaVersion => 1;

    public required Guid FeatureId { get; init; }
}
