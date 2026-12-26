using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Making;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.Sketch;
using Design.Values;

namespace Design.Core.Commands;

// ADR-0604 items 5 and 6 (row B2.1, TASK-1205): the making of a body.
internal static class MakingResults
{
    public static IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid") };

    public static Guid OriginOf(BodyRecord body) => body.Origin?.Id ?? body.Handle.Id;

    // A record with no value is no record.
    public static MakingRecord? Stored(MakingRecord? making) => making is { MaterialId: null, Filling: null, Mass: null, ProcessId: null, Down: null } ? null : making;

    public static RecordChange Change(Guid origin, MakingRecord? before, MakingRecord? after)
        => after is null ? RecordChange.Removed<MakingRecord>(origin) : before is null ? RecordChange.Created(after) : RecordChange.Changed(after);

    // "25" and "25.0" are one filling.
    public static string? Number(string? filling) => filling is null ? null : DecimalText.Read(filling)?.Shortest ?? filling;

    // The record of a live body, or the record of its source for an instance that has none, with the live body that gives it.
    public static (MakingRecord? Making, Guid? Giver) Of(Document document, BodyRecord body)
    {
        if (document.FindRecord(typeof(MakingRecord), OriginOf(body)) is MakingRecord own)
            return (own, body.Handle.Id);
        return SourceOf(document, body) is { } giver && document.FindRecord(typeof(MakingRecord), OriginOf(giver)) is MakingRecord shared
            ? (Mirrored(shared, body), giver.Handle.Id) : (null, null);
    }

    // The live body that has the shape of an instance, or null for a body that is no instance.
    public static BodyRecord? SourceOf(Document document, BodyRecord body)
        => body.Source is { } source
            && KernelProjection.End(FeatureGraph.Of(document), source).End is { } end
            && document.Bodies.FirstOrDefault(other => other.Handle.Id == end) is { Source: null } giver ? giver : null;

    // ADR-0617 item 8: a mirrored copy takes the material, the filling and the process of its source, and the direction down through the mirror. A typed mass
    // is a measure of the source, so the copy has the mass of its shape.
    private static MakingRecord Mirrored(MakingRecord making, BodyRecord body) => body.Mirror is not { } mirror ? making : making with
    {
        Mass = null,
        MassGeometry = null,
        Down = making.Down is { } down ? Mirrors.Direction(down, mirror) : null,
    };
}
