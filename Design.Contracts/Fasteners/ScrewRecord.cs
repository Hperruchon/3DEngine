using Design.Contracts.Sketch;

namespace Design.Contracts.Fasteners;

// ADR-0255 items 1 and 2 (row P19, TASK-0571, Q3 A and Q5 A of 2026-12-18): one screw of the Document, as data with no body. A
// record never changes. Id is the identifier of the command AddScrew. Size is a size of the table (M2 to M12, ISO metric coarse
// thread), Length the nominal length in millimetres, and Head the standard of the head. BodyId is the identity of the body that
// holds the hole and the seat: the first body of its chain of consumers (BodyRecord.Origin), as a member of a group holds it.
// Hole names the side of a cylinder (the hole) and Seat the plane face that the head sits on. The engine computes the place of
// the screw from the two faces at each read, so the screw follows each move of the body.
public sealed record ScrewRecord(Guid Id, string Size, double Length, string Head, Guid BodyId, DatumReference Hole, DatumReference Seat) : IDesignRecord
{
    // Item 3 (Q4 A): the standards of the head.
    public const string SocketHead = "ISO 4762";
    public const string ButtonHead = "ISO 7380";
    public const string Countersunk = "ISO 10642";

    public static readonly IReadOnlyList<string> Heads = [SocketHead, ButtonHead, Countersunk];
}
