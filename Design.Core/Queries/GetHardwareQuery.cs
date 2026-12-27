using Design.Contracts;
using Design.Contracts.Sketch;

namespace Design.Core.Queries;

// ADR-0876 item 4 (row B11.4, TASK-1737): the hardware and the old screws of the Document together, with the place now.
public sealed record GetHardwareQuery : Query
{
    public override string Name => "GetHardware";
    public override int SchemaVersion => 1;
}

// One piece. An old screw (AddScrew) has the kind "screw", its Head and no SheetId; hardware has a SheetId and no Head. Body is the live body
// of its identity or null. When no place can be computed, Frame is null and Fault says why. Turn null says that the corner is not known.
public sealed record HardwareEntry(
    Guid Id,
    string Kind,
    Guid? SheetId,
    string? Head,
    string Size,
    double? Length,
    Guid BodyId,
    DatumReference Hole,
    DatumReference Seat,
    double Offset,
    DatumAxis? Turn,
    bool Flip,
    Guid? Body,
    DatumFrame? Frame,
    double? HoleDiameter,
    string? Fault);

// The result of GetHardware: each piece in the order of the log.
public sealed record HardwareInfo(IReadOnlyList<HardwareEntry> Hardware);
