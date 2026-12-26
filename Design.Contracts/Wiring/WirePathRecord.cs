namespace Design.Contracts.Wiring;

// ADR-0834 (row S5.13, TASK-1669): the way of one wire, of one cable, or of some wires that go together. ConnectionIds holds the wires, and one id for a cable.
// BendRadius and Slack are decimal texts in millimetres. No BendRadius: the sheet of the wire gives it. Slack is the wire kept at each end.
public sealed record WirePathRecord(Guid Id, IReadOnlyList<Guid> ConnectionIds, IReadOnlyList<WirePathPoint> Points, string? BendRadius, string? Slack) : IDesignRecord;

// A point is in the frame of its body, so it follows the body. BodyId is the origin of the body, which stays when a step changes the shape.
// Clamp: the body holds the wire here.
public sealed record WirePathPoint(Guid BodyId, double X, double Y, double Z, bool Clamp);
