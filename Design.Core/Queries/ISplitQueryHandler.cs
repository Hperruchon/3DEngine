using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;

namespace Design.Core.Queries;

// ADR-0276 item 1 (P0.248, TASK-0616; finding E275 of the codebase review of 2026-12-18, answer Q2 A of the owner of
// 2026-12-20): a query in two parts. Begin runs in the serial section of the session: it reads the Document and the backend,
// and copies each record, solid and triangle list that the check needs. The function that it gives runs after the section,
// and reads only that copy, so a command of the person does not wait for the long part of a check. A refusal in Begin is
// a function that gives the refusal.
internal interface ISplitQueryHandler
{
    Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct);
}

internal static class SplitQuery
{
    // Item 1: the part after the section, for a refusal or an answer that Begin already has.
    public static Func<CancellationToken, QueryHandlerResult> Done(QueryHandlerResult result) => _ => result;

    // Item 1: the two parts in one call, for a caller that holds no section (the bus of a test, a fork).
    public static Task<QueryHandlerResult> Whole(ISplitQueryHandler handler, Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(handler.Begin(query, document, backend, ct)(ct));
}
