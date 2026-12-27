namespace Design.Contracts.Look;

// ADR-0874 item 1 (row B18.1, TASK-1734): the colour and the texture of a part. BodyId is the origin of the body, as in MakingRecord. Colour is "#rrggbb" in
// small letters. A field that is null is not chosen. A look is presentation: no calculation, no answer and no key of a result reads it.
public sealed record LookRecord(Guid BodyId, string? Colour = null, string? Texture = null) : IDesignRecord
{
    Guid IDesignRecord.Id => BodyId;

    public static IReadOnlyList<string> Textures { get; } = ["stripes", "dots", "checks", "grid", "wood", "brushed"];
}
