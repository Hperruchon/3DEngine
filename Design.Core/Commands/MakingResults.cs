using Design.Contracts;
using Design.Contracts.Making;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.Sketch;

namespace Design.Core.Commands;

// ADR-0604 items 5 and 6 (row B2.1, TASK-1205): the making of a body.
internal static class MakingResults
{
    public static IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid") };

    public static Guid OriginOf(BodyRecord body) => body.Origin?.Id ?? body.Handle.Id;

    // The record of a live body, or the record of its source for an instance that has none, with the live body that gives it.
    public static (MakingRecord? Making, Guid? Giver) Of(Document document, BodyRecord body)
    {
        if (document.FindRecord(typeof(MakingRecord), OriginOf(body)) is MakingRecord own)
            return (own, body.Handle.Id);
        if (body.Source is not { } source
            || KernelProjection.End(FeatureGraph.Of(document), source).End is not { } end
            || document.Bodies.FirstOrDefault(other => other.Handle.Id == end) is not { Source: null } giver)
            return (null, null);
        return document.FindRecord(typeof(MakingRecord), OriginOf(giver)) is MakingRecord shared ? (shared, end) : (null, null);
    }
}
