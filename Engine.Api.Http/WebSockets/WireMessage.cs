using Engine.Contracts;

namespace Engine.Api.Http.WebSockets;

// Wire shapes for the /events WebSocket stream.
// Per TASK-0010 §5: every wire message is a JSON object with `kind` as the
// discriminator. Three families: Document events (full EventRecord shape),
// subscription protocol messages, and heartbeat.
//
// Incoming: SubscribeRequest is the single client→server message, expected
// as the first frame after the WebSocket upgrade.
//
// Finding E17 of the codebase review of 2026-09-30 (R-0028, TASK-0321): an unknown member is
// refused, as the request of /commands refuses one (finding E16), and the endpoint closes
// with E-API-WS-INVALID-SUBSCRIBE. Until TASK-0321 a misspelled "lastSeenSeq" gave a reset.
[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
internal sealed record SubscribeRequest(Guid? DocumentId, long? LastSeenSeq);

internal sealed record SubscriptionResumeMessage(string Kind, long FromSeq)
{
    public static SubscriptionResumeMessage Create(long fromSeq)
        => new("subscription.resume", fromSeq);
}

internal sealed record SubscriptionResetMessage(string Kind, Guid DocumentId, SnapshotMessage Snapshot)
{
    public static SubscriptionResetMessage Create(Guid documentId, SnapshotMessage snapshot)
        => new("subscription.reset", documentId, snapshot);
}

internal sealed record HeartbeatMessage(string Kind)
{
    public static HeartbeatMessage Instance { get; } = new("heartbeat");
}

// Snapshot DTO per ADR-0010 §2 + extension from ADR-0012 §6.
// V1.x scope: Document metadata + the body projection list.
//
// Version is the count of applied commands, and Seq is the highest event
// sequence number at the moment of the reset. A client continues the stream
// from Seq + 1 (ADR-0020 item 4, which replaces validation rule 2 of ADR-0010).
// Before TASK-0035 the two were one value, and a client used the version.
internal sealed record SnapshotMessage(
    Guid DocumentId,
    Guid? ProjectId,
    int SchemaVersion,
    long Version,
    long Seq,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string LengthUnit,
    IReadOnlyList<SnapshotBodyEntry> Bodies,
    IReadOnlyList<SnapshotSketchEntry> Sketches,
    IReadOnlyList<SnapshotImageEntry> Images,
    IReadOnlyList<SnapshotDatumEntry> Datums,
    string Kind,
    IReadOnlyList<SnapshotReferenceEntry> References);

// ADR-0071 item 6, which amends ADR-0012 §6: the kind of the Document, and each reference of an assembly with each
// field of its record.
internal sealed record SnapshotReferenceEntry(Guid ReferenceId, string Part, long Version, double X, double Y, double Z);

// ADR-0012 §6 and ADR-0028 item 7: each live body with its kind, its name and its visibility.
// ADR-0037 item 8: the snapshot gives the geometry key and the fault of each body.
// ADR-0191 item 8 (phase P11.0, TASK-0474): and the placement of each body, null at the identity.
// ADR-0197 item 2 (phase P14, TASK-0494): and the role of each body, print for a record with no role.
// ADR-0274 item 2 (phase P0.240, TASK-0607): and the origin of each body, or null, as body.created gives it.
internal sealed record SnapshotBodyEntry(Guid Handle, string Kind, string? Name, bool Visible, Guid Geometry, BodyFault? Fault, BodyPlacement? Placement = null, string Role = BodyRecord.Print, BodyOrigin? Origin = null);

// ADR-0033 item 9, which amends ADR-0012 §6: each live sketch with its datum and its name.
internal sealed record SnapshotSketchEntry(Guid SketchId, Guid DatumId, string? Name);

// ADR-0045 item 10, which amends ADR-0012 §6: each live image with each field of its record.
internal sealed record SnapshotImageEntry(
    Guid ImageId, string Asset, Guid DatumId, double OriginU, double OriginV, int Width, int Height, double Scale);

// ADR-0051 item 9, which amends ADR-0012 §6: each datum in effect with its name. A client reads its frame
// and its fault with GetDatum.
internal sealed record SnapshotDatumEntry(Guid DatumId, string? Name);

internal static class SnapshotProjector
{
    public static SnapshotMessage Project(IDocumentView doc, long seq) => new(
        DocumentId: doc.DocumentId,
        ProjectId: doc.ProjectId,
        SchemaVersion: doc.SchemaVersion,
        Version: doc.Version,
        Seq: seq,
        CreatedAt: doc.CreatedAt,
        UpdatedAt: doc.UpdatedAt,
        // ADR-0015 item 7, which amends ADR-0010 section 2.
        LengthUnit: doc.LengthUnit,
        // ADR-0192 (phase K25, TASK-0478): the live bodies in the order of the log, as GetBodies gives them.
        Bodies: Engine.Core.LogOrder.Bodies(doc)
            .Select(b => new SnapshotBodyEntry(b.Handle.Id, b.Kind, b.Name, b.Visible, b.GeometryKey, b.Fault, b.Placement, b.RoleOrPrint, b.Origin))
            .ToArray(),
        Sketches: doc.Sketches
            .Select(s => new SnapshotSketchEntry(s.Id, s.DatumId, s.Name))
            .ToArray(),
        Images: doc.Images
            .Select(i => new SnapshotImageEntry(i.Id, i.Asset, i.DatumId, i.OriginU, i.OriginV, i.Width, i.Height, i.Scale))
            .ToArray(),
        Datums: doc.Datums
            .Select(d => new SnapshotDatumEntry(d.Id, d.Name))
            .ToArray(),
        Kind: doc.Kind,
        References: doc.References
            .Select(r => new SnapshotReferenceEntry(r.Id, r.Part, r.Version, r.X, r.Y, r.Z))
            .ToArray());
}
