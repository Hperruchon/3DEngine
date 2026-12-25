using Design.Contracts;
using Design.Contracts.Data;

namespace Design.Core.Queries;

// ADR-0604 item 6 (row B2.1, TASK-1205): how each live body is made. It gives no verdict.
public sealed record GetMakingQuery : Query
{
    public override string Name => "GetMaking";
    public override int SchemaVersion => 1;
}

// One live body. A field that is not known is null. FromBodyId is the body that gives the two fields: the body itself, or the source of an
// instance that has no making of its own. It is null when no body gives them.
public sealed record BodyMaking(Guid BodyId, Guid? MaterialId, string? Filling, Guid? FromBodyId);

// One data sheet that a body has as its material, with its values in effect.
public sealed record MaterialValues(Guid SheetId, string Key, int Version, string Name, IReadOnlyList<DataValue> Values);

// Each live body, and each sheet that one of them uses, in the order of the log.
public sealed record MakingInfo(IReadOnlyList<BodyMaking> Bodies, IReadOnlyList<MaterialValues> Materials);
