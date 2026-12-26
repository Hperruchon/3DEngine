namespace Design.Contracts.Mechanics;

// ADR-0810 item 1 (row S7.5, TASK-1632): the floor of the project, a plane with no end. The plane goes through (0, 0, Height), in mm. The normal goes out of the floor, and
// its Z number is above 0. Its length has no meaning. A slope is this direction and never an angle.
// Surface is the name of the surface, such as "steel". "unknown" is the floor that nobody chose yet.
public sealed record FloorRecord(double Height, double NormalX, double NormalY, double NormalZ, string Surface) : IDesignRecord
{
    public const string UnknownSurface = "unknown";

    // A project has one floor at most, so each floor has the same identifier.
    public static readonly Guid Only = new("0a9f7c52-6c0e-4d0b-9a53-5f1002000075");

    Guid IDesignRecord.Id => Only;
}
