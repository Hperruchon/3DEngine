using Design.Contracts.Data;

namespace Design.Contracts.Making;

// ADR-0604 item 5 (row B2.1, TASK-1205): how a body is made. BodyId is the origin of the body (BodyRecord.Origin), so the record stays after a
// cut, a hole or a move. MaterialId is a data sheet of the family "material", or null. Filling is "full", or the percent as the person
// typed it, or null when it is not known. "100" is not "full".
//
// ADR-0805 items 1 and 2 (row S3.1, TASK-1622): Mass is the mass that a person typed, in g, or null. MassGeometry is the geometry key of the shape
// that had this mass. A body with another key has another shape, so the mass is not the one of the body now. It is null when the material or the
// filling changed after the mass.
//
// ADR-0610 item 1 (row B7.1, TASK-1216): ProcessId is a data sheet of the family "process", or null. Down is the direction that is down when the
// part is made, in the frame of the shape of the body, or null when nobody chose it.
public sealed record MakingRecord(Guid BodyId, Guid? MaterialId, string? Filling, DataValue? Mass = null, Guid? MassGeometry = null, Guid? ProcessId = null, BodyDirection? Down = null) : IDesignRecord
{
    public const string Full = "full";

    // A body has one record at most, so the body is its name.
    Guid IDesignRecord.Id => BodyId;
}
