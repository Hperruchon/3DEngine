namespace Design.Contracts;

// ADR-0279 item 1 (P0.251, TASK-0619; finding E19 of the codebase review of 2026-10-04, answer Q5 A of the owner of
// 2026-12-20): the members of the Document that a reader can see. DocumentSession.Read gives a view that is valid in its
// section only, so a reference that leaves the section throws at its next use and does not read a Document that changes.
public interface IDocumentView
{
    Guid DocumentId { get; }
    Guid? ProjectId { get; }
    int SchemaVersion { get; }
    DateTime CreatedAt { get; }
    DateTime UpdatedAt { get; }
    string LengthUnit { get; }
    string Kind { get; }
    long Version { get; }
    IReadOnlyList<LogEntry> Log { get; }
    IReadOnlyCollection<BodyRecord> Bodies { get; }
    IReadOnlyCollection<Sketch.SketchRecord> Sketches { get; }
    IReadOnlyCollection<Images.ImageRecord> Images { get; }
    IReadOnlyCollection<Sketch.DatumRecord> Datums { get; }
    IReadOnlyCollection<Assembly.PartReference> References { get; }
    IReadOnlyCollection<Drawing.SheetRecord> Sheets { get; }
    IReadOnlyCollection<Joints.JointRecord> Joints { get; }
    IReadOnlyCollection<Requirements.RequirementRecord> Requirements { get; }
    IReadOnlyCollection<Groups.GroupRecord> Groups { get; }
    IReadOnlyCollection<Requirements.IntendedContactRecord> IntendedContacts { get; }
    IReadOnlyCollection<Fasteners.ScrewRecord> Screws { get; }

    // ADR-0297 item 2 (P0.287, TASK-0657): the live records of one kind. A property above gives the same records of its kind.
    IReadOnlyCollection<T> Records<T>() where T : class, IDesignRecord;
}
