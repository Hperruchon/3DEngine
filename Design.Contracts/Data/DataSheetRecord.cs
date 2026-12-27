namespace Design.Contracts.Data;

// ADR-0604 item 2 (row B2.1, TASK-1205): the copy of one data sheet in the project. Text is the JSON of the sheet, and it never changes: a
// correction is a new version with a new record. Hash is the SHA-256 of its canonical text. Changes holds the values that a person typed or
// measured in place of those of the text.
public sealed record DataSheetRecord(
    Guid Id, string Family, string Key, int Version, string Name, string Hash, string Text, IReadOnlyList<DataValue> Changes) : IDesignRecord
{
    // The family of the sheets that a body can have as its material.
    public const string Material = "material";

    // The family of the sheets of two surfaces that touch, for example the friction of PLA on PLA. It is no material of a body.
    public const string SurfacePair = "surface-pair";

    // ADR-0610 item 3 (row B7.1, TASK-1216): the family of the sheets that a body can have as its process, for example a printer or a shop.
    public const string Process = "process";

    // ADR-0807 items 1 to 4 (row S3.2, TASK-1626): the family of a bought part. Now it is the one of a motor. One sheet holds the mechanics and the
    // electricity of a motor.
    public const string Component = "component";

    // The family of the sheets of a spring, on a pivot or on a slider.
    public const string Spring = "spring";

    // The family of the sheets of a transmission: its losses and its play.
    public const string Transmission = "transmission";

    // ADR-0873 (row B11.2, TASK-1731): the family of the screws, nuts, washers and inserts, and of the clearance holes for them.
    public const string Fastener = "fastener";

    // ADR-0873: the family of the tools that turn a screw.
    public const string Tool = "tool";
}
