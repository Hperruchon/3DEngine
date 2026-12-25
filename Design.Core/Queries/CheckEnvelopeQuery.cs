using System.Text.Json.Serialization;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;

namespace Design.Core.Queries;

// ADR-0201 items 1 to 4 (phase K13, TASK-0500): the envelope of the bodies beyond a reference face. The reference is a plane
// face of a live body, as GetConnectors names it (bodyId, featureId, element and an optional itemId). With a jointId, the
// query also moves the child of that pivot or slider and each body under it through tight joints, from the lower to the upper
// limit, in memory. It changes nothing: no command, no fork.
public sealed record CheckEnvelopeQuery : Query
{
    public override string Name => "CheckEnvelope";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public required Guid FeatureId { get; init; }
    public required string Element { get; init; }
    public Guid? ItemId { get; init; }
    public Guid? JointId { get; init; }
}

// ADR-0201 item 3: the answer of an envelope. Extent is the largest distance in millimetres of a vertex of a taken body beyond
// the plane of the reference face, along its outward normal, over the travel when the query names a joint; it is at least 0,
// because the reference face is on its plane. BodyId is the body of that vertex, or the reference body for an extent of 0.
// Value is null for a body that does not move, else the value of the joint at which the body reaches the extent. Normal is the
// outward unit normal of the reference face. Taken is the count of the taken bodies: each live body with the role print or
// context. Excluded holds each live body with the role excluded, in the order of the log.
public sealed record EnvelopeInfo(
    double Extent,
    Guid BodyId,
    JointValue? Value,
    DatumAxis Normal,
    Guid? JointId,
    int Taken,
    IReadOnlyList<Guid> Excluded)
{
    // ADR-0807 item 6 (row S3.2, TASK-1626): the waiting joints between a body that moves and a body that does not. The bodies behind them stay
    // where they are, so the extent does not hold their motion.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Guid>? WaitingJoints { get; init; }

    // ADR-0807 item 6: the transmissions that would move another joint too. The envelope moves its own joint only.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Guid>? Transmissions { get; init; }
}
