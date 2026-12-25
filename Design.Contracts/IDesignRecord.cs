namespace Design.Contracts;

// ADR-0297 item 1 (P0.287, TASK-0657): one saved thing of the design, for example a body, a sketch or a screw. Each kind of record
// is one sealed record type, and the type is the name of the kind. A record does not change: a command gives a new record with the
// same identifier. RecordKindsTests fails when a type has this interface and no description in Design.Core/HistoryKinds.
public interface IDesignRecord
{
    Guid Id { get; }
}
