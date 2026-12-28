using Design.Contracts;

namespace Design.Core.Commands;

/// <summary>
/// Section 8 of forme-libre: the matter that stays around a cut or a hole of a free form, before the cut is made.
/// Thickness is in mm. 0 takes the matter away.
/// </summary>
public sealed record KeepMatterCommand : Command
{
    public override string Name => "KeepMatter";
    public override int SchemaVersion => 1;

    public required Guid FeatureId { get; init; }
    public required Guid StepId { get; init; }
    public required double Thickness { get; init; }
}
