namespace Design.Contracts.Wiring;

// ADR-0813 item 1 (row S5.6, TASK-1635): two pins that a wire, a wire of a ready-made cable or a plug joins. Pin A and pin B are names of the sheets of the
// two components. CableId is the shared id of the wires of one cable, and WireSheetId is the sheet of the wire or of the cable. LengthMillimetres is a
// decimal text, or null for a length that nobody knows.
public sealed record ConnectionRecord(
    Guid Id, Guid ComponentA, string PinA, Guid ComponentB, string PinB, string? Name, string Carrier, Guid? WireSheetId, Guid? CableId, string? LengthMillimetres, string? Color)
    : IDesignRecord
{
    public const string Wire = "wire";
    public const string Cable = "cable";

    // The two pins touch: no wire is between them.
    public const string Plug = "plug";
}
