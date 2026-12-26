namespace Design.Contracts.Mechanics;

// ADR-0808 item 1 (row S3.3, TASK-1627): a motion that a person wants. Orders is the one text of its list, which OrderText in Design.Core writes: JSON with codes and with
// the decimal numbers as the person typed them, so 370 degrees is not 10 degrees and "0.10" is not "0.1".
// HeldBodyIds holds the origins of the bodies that nothing can move (BodyRecord.Origin), in the order that was given. It is empty only when a floor carried the machine at that time.
// The three numbers of the weight are the direction of the weight in the frame of the project. Their length has no meaning.
// AcceptedDelay is in s, AllowedGap in mm for the sliders, and AllowedTurn in degrees for the pivots. Null says that nobody gave the value, and a check
// then says what it could not judge.
public sealed record MotionRecord(
    Guid Id,
    string Name,
    string Orders,
    IReadOnlyList<Guid> HeldBodyIds,
    double WeightX,
    double WeightY,
    double WeightZ,
    double? AcceptedDelay,
    double? AllowedGap,
    string? AllowedTurn) : IDesignRecord;
