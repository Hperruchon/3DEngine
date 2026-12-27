using Design.Contracts.Making;

namespace Design.Contracts;

// Per-body Document-side projection per ADR-0012 §3. The Document holds the
// handle list and minimum metadata; the backend owns the geometry data
// (ADR-0001 §3). Kind discriminates primitive type for V1 ("Box");
// extends additively as new primitives land. Name and Visible are the name and
// the visibility of the body (ADR-0028 item 1): no name and visible until a
// command changes them.
//
// ADR-0037 items 1 and 6: Geometry is the key of the solid of the body in the
// backend, or null when the key is the handle. A rebuild gives a body a new key and
// keeps its handle. Fault is the reason that the last rebuild failed, or null.
//
// ADR-0191 item 1 (phase P11.0, TASK-0474): Placement is the placement of the body in the Document, or null for the
// identity. The solid under the geometry key is the shape of the body in its own frame; each reader of the geometry applies
// the placement. A move with PlaceBody changes only the placement, so the key and the shape stay.
//
// ADR-0197 item 1 (phase P14, TASK-0494, the answers Q1 A and Q2 A): Role is the role of the body, one of Roles, or null for
// Print, so a log of before gives the same record.
//
// ADR-0227 item 5 (phase K32, TASK-0539, the answer Q3 A): Origin is the first body of the chain of consumers of the body, or
// null for a body that no command made from another body. A client shows an unnamed body as the kind and the identifier of its
// origin, and keeps one place in its list for each origin, so a Translate, a Rotate or a boolean changes no shown name.
//
// ADR-0262 item 1 (phase P20a, TASK-0578, the answer Q1 A): Source is the body whose shape an instance has, or null for a body
// with a shape of its own. An instance has the kind InstanceKind, the geometry key of its source and its own placement; it
// follows each change of the shape of its source through the chain of consumers of the source.
//
// ADR-0617 item 2 (row B6.6, TASK-1227): Mirror is the normal of the plane that mirrors the shape of the source for this instance, or null for an
// instance with the shape of its source. The normal is in the frame of the shape of the source, and the plane goes through the origin of
// that frame. The placement holds the rest, so a placement stays a turn and a move.
public sealed record BodyRecord(
    BodyHandle Handle,
    string Kind,
    string? Name = null,
    bool Visible = true,
    Guid? Geometry = null,
    BodyFault? Fault = null,
    BodyPlacement? Placement = null,
    string? Role = null,
    BodyOrigin? Origin = null,
    Guid? Source = null,
    BodyDirection? Mirror = null) : IDesignRecord
{
    // ADR-0297 item 1. Explicit, so the JSON of a body does not change.
    Guid IDesignRecord.Id => Handle.Id;

    // The key of the solid in the backend (ADR-0037 item 2): each read of a solid uses it.
    public Guid GeometryKey => Geometry ?? Handle.Id;

    // ADR-0197 item 1: a part to print; a context volume that the design must clear and that is not printed; a body that the
    // envelope of K13 does not take and that is not printed. ADR-0876 item 5: a bought part, which is counted and cleared and not printed.
    public const string Print = "print";
    public const string Context = "context";
    public const string Excluded = "excluded";
    public const string Bought = "bought";

    public static readonly IReadOnlyList<string> Roles = [Print, Context, Excluded, Bought];

    // ADR-0262 item 1: the kind of an instance.
    public const string InstanceKind = "Instance";

    // The role of the body: Print for null.
    [System.Text.Json.Serialization.JsonIgnore]
    public string RoleOrPrint => Role ?? Print;
}

// ADR-0227 item 5: the identifier and the kind of the first body of a chain of consumers.
public sealed record BodyOrigin(Guid Id, string Kind);
