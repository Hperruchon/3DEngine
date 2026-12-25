namespace Design.Contracts.Making;

// ADR-0610 item 1 (row B7.1, TASK-1216): a direction in the frame of the shape of a body, never an angle. Its length has no meaning, and the three
// numbers stay as typed.
public sealed record BodyDirection(double X, double Y, double Z);
