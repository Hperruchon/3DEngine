using System.Text.Json.Serialization;
using Design.Contracts.Sketch;

namespace Design.Contracts.Joints;

// ADR-0193 items 1 to 4 (phase P11a, TASK-0479): one joint of the Document, between a parent body and a child body of one part.
// A record never changes: a change of the value gives a new record with the same identifier, as a sheet does. Id is the
// identifier of the command AddJoint. Kind is one of Kinds. Parent and Child are the two connectors, each with its frame in
// the frame of its body. Value is the value of the joint, and Limits is null for a joint with no limits. ADR-0194 item 1 (phase
// P11b, TASK-0489, the answer Q5 A): State is one of States, "tight" by default, so a log of P11a gives the same record.
// ADR-0231 item 1 (phase P11c2, TASK-0543): Alignment is one of Alignments, "opposite" by default, so each earlier log gives the
// same record. Only a planar joint and a ball take "same".
// ADR-0232 item 1 (phase R38a, TASK-0544, the answer Q2 A of 2026-12-11): AsPlaced is true for a joint that AddJoint made with
// the option asPlaced, so a client can say "as placed": the record alone cannot tell such a child connector from a
// connector of numbers. It is false by default and not written when false, so each earlier record keeps its bytes.
public sealed record JointRecord(
    Guid Id,
    string Kind,
    Guid ParentBodyId,
    JointConnector Parent,
    Guid ChildBodyId,
    JointConnector Child,
    JointValue Value,
    JointLimits? Limits,
    string State = "tight",
    string Alignment = "opposite",
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool AsPlaced = false) : IDesignRecord
{
    // ADR-0194 item 1: a tight joint gives the placement of its child; a loose joint keeps its record, its connectors, its value
    // and its intended pair, and gives no placement.
    public const string Tight = "tight";
    public const string Loose = "loose";

    // ADR-0807 item 5 (row S3.2, TASK-1626): a joint that closes a loop, such as the one of a connecting rod, waits for the calculation of
    // loops. It places nothing, it is no parent joint, and it does not count for a loop. Each check of a motion leaves it out and says so.
    public const string Waiting = "waiting";

    public static readonly IReadOnlyList<string> States = [Tight, Loose, Waiting];

    // ADR-0193 item 1: the three kinds of a joint. A fixed joint has no value, a pivot turns the child about the normal of the
    // parent connector, and a slider moves the child along that normal.
    public const string Fixed = "fixed";
    public const string Pivot = "pivot";
    public const string Slider = "slider";

    // ADR-0231 item 1: a planar joint puts a face of the child on the face of the parent. Its value holds a turn about the normal
    // of the parent connector (Cos and Sin), two distances along that face (U and V), and the offset along the normal (Distance).
    public const string Planar = "planar";

    // ADR-0893 (row S11.2, TASK-1762): a ball turns the child in all directions about the common centre of its two connectors. A turning
    // slide turns the child about the normal of the parent connector and moves it along that normal.
    public const string Ball = "ball";
    public const string TurningSlide = "turning-slide";

    public static readonly IReadOnlyList<string> Kinds = [Fixed, Pivot, Slider, Planar, Ball, TurningSlide];

    // ADR-0231 item 1: the normals of the two connectors point at each other ("opposite", the flip of ADR-0193 item 3) or the
    // same way ("same", no flip).
    public const string Opposite = "opposite";
    public const string Same = "same";

    public static readonly IReadOnlyList<string> Alignments = [Opposite, Same];
}

// ADR-0193 item 2 (the answer Q1 A): a connector names a face of the body as GetConnectors names it (Face), or a datum in
// effect on the body (DatumId), and not both. Frame is the right-handed frame of the connector in the frame of the body: the
// origin, a direction U at a right angle to the normal, V = Normal × U, and the normal. The command AddJoint reads it one time,
// so the frame follows each later placement of the body.
public sealed record JointConnector(DatumReference? Face, Guid? DatumId, DatumFrame Frame);

// ADR-0193 item 4 (the answer Q3 A): the value of a joint. A pivot holds the cosine and the sine of its turn, as a direction of
// a length greater than zero, and no angle (CLAUDE.md, determinism rule 2). A slider holds a distance in millimetres along the
// normal of the parent connector. The other numbers are 1, 0 and 0, so a fixed joint has the value (1, 0, 0).
// ADR-0231 item 1 (phase P11c2, TASK-0543): U and V are the two distances of a planar joint along the U and the V of the parent
// connector, 0 for each other kind. A value of 0 is not written, so the value of each earlier joint keeps its bytes.
public sealed record JointValue(double Cos, double Sin, double Distance)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public double U { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public double V { get; init; }

    // ADR-0893 (row S11.2): the whole turn of a ball. It is null for a ball with no turn and for each other kind, and null is not written.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JointTurn? Turn { get; init; }

    public static JointValue None { get; } = new(1, 0, 0);
}

// ADR-0893 (row S11.2): a turn in space as a quaternion of a length greater than zero. The record keeps the four numbers as the command
// gave them, and no angle.
public sealed record JointTurn(double W, double X, double Y, double Z);

// ADR-0193 item 5: the limits of a pivot or of a slider. The values of a pivot go counterclockwise about the normal of the
// parent connector from Lower to Upper; the distance of a slider goes from Lower to Upper.
// ADR-0893 (row S11.2): a turning slide holds its turn and its distance in the same two values. The turn of a ball about its own axis is
// held as the turn of a pivot, and TiltCos is the cosine of the largest lean of that axis. Free names the freedom that has no limit: its
// numbers in Lower and Upper say nothing. Both are not written when they are empty, so earlier limits keep their bytes.
public sealed record JointLimits(JointValue Lower, JointValue Upper)
{
    public const string FreeTurn = "turn";
    public const string FreeTravel = "travel";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public double? TiltCos { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public string? Free { get; init; }
}
