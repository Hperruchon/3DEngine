namespace Design.Contracts;

// ADR-0278 item 1 (P0.250, TASK-0618; finding E13 of the codebase review of 2026-10-04, answer Q4 A of the owner of 2026-12-20):
// the result of a query is a reference type, so Result is null when the query has an error, and the compiler makes each caller
// check it before a read. Until TASK-0618 a result of a value type, as Aabb, gave a box of zeros for a failed query.
public sealed record QueryResult<T>(
    string QueryName,
    long AsOfDocumentVersion,
    T? Result,
    IReadOnlyList<Diagnostic> Diagnostics,
    ErrorDetail? Error,
    long DurationMs)
    where T : class;
