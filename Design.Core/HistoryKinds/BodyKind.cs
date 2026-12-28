using Design.Contracts;

namespace Design.Core.HistoryKinds;

// The bodies. The backend holds the shape, and the record holds the key of the shape.
internal sealed class BodyKind : RecordKind<BodyRecord>
{
    public override string Name => "body";

    public override string Decisions => "ADR-0021 items 1 and 2, ADR-0028 item 6, ADR-0879";

    // ADR-0021 item 6: a command consumes a body. ADR-0031 item 6: an Undo removes each body that its step created.
    public override string RemovedByCommand => "body.consumed";

    // ADR-0028 item 6: a change keeps the kind of the body. ADR-0879: an exact body becomes free with its base, and becomes exact again.
    protected override bool Keeps(BodyRecord before, BodyRecord after)
        => before.Kind == after.Kind || (before.Kind == ExactSolid.FreeKind && ExactSolid.HasExactSolid(after.Kind))
            || (after.Kind == ExactSolid.FreeKind && ExactSolid.HasExactSolid(before.Kind));

    protected override Dictionary<string, object?> CreatedFields(BodyRecord body) => new()
    {
        ["bodyId"] = body.Handle.Id,
        ["kind"] = body.Kind,
        ["name"] = body.Name,
        ["visible"] = body.Visible,
        ["geometry"] = body.GeometryKey,
        ["fault"] = Fault(body.Fault),
        // ADR-0227 item 5 (phase K32, TASK-0539): the first body of the chain of consumers, or null.
        ["origin"] = body.Origin is { } origin ? new Dictionary<string, object?> { ["id"] = origin.Id, ["kind"] = origin.Kind } : null,
        ["role"] = body.RoleOrPrint,
        ["placement"] = Placement(body.Placement),
    };

    protected override Dictionary<string, object?> ChangedFields(BodyRecord body) => new()
    {
        ["bodyId"] = body.Handle.Id,
        ["name"] = body.Name,
        ["visible"] = body.Visible,
        ["geometry"] = body.GeometryKey,
        ["fault"] = Fault(body.Fault),
        ["role"] = body.RoleOrPrint,
        ["placement"] = Placement(body.Placement),
    };

    // ADR-0037 item 8: the fault of a body in an event, or null.
    private static Dictionary<string, object?>? Fault(BodyFault? fault)
        => fault is null ? null : new Dictionary<string, object?> { ["code"] = fault.Code, ["message"] = fault.Message };

    // ADR-0191 item 8 (phase P11.0, TASK-0474): the placement as an object of the seven numbers, or null at the identity.
    private static Dictionary<string, object?>? Placement(BodyPlacement? placement)
        => placement is { } p
            ? new Dictionary<string, object?> { ["qw"] = p.Qw, ["qx"] = p.Qx, ["qy"] = p.Qy, ["qz"] = p.Qz, ["dx"] = p.Dx, ["dy"] = p.Dy, ["dz"] = p.Dz }
            : null;
}
