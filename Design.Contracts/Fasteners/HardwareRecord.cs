using Design.Contracts.Sketch;

namespace Design.Contracts.Fasteners;

// ADR-0876 item 1 (row B11.4, TASK-1737): one bought piece on the axis of a hole: a screw, a nut, a washer, an insert, a pin or a bearing.
// Its sizes are in the data sheet SheetId; the record holds no number of the sheet. BodyId is the origin of the chain of its body, as for a
// screw, so the piece moves with the body. Length is the length that a person orders, for a screw only. Offset is the distance from the seat
// along the axis, positive out of the body. Turn is the direction of one corner of the hexagon in the frame of the body, or null when nobody
// gave it. Flip turns the piece over. Its place is calculated at each read (GetHardware).
public sealed record HardwareRecord(
    Guid Id,
    string Kind,
    Guid SheetId,
    string Size,
    double? Length,
    Guid BodyId,
    DatumReference Hole,
    DatumReference Seat,
    double Offset = 0,
    DatumAxis? Turn = null,
    bool Flip = false) : IDesignRecord
{
    public const string Screw = "screw";

    public static readonly IReadOnlyList<string> Kinds = [Screw, "nut", "washer", "insert", "pin", "bearing"];
}
