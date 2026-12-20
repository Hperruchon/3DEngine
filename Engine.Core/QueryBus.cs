using System.Diagnostics;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Core.Geometry;

namespace Engine.Core;

// Per ADR-0008 §6: queries are read-only, snapshot-consistent, never logged, never emit events.
// Per ADR-0012 §2: the bus passes the active backend to handlers, same rationale as CommandBus.
public sealed class QueryBus
{
    private readonly Document _document;
    private readonly QueryRegistry _registry;
    private readonly IGeometryBackend _backend;

    public QueryBus(Document document, QueryRegistry registry, IGeometryBackend? backend = null)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _backend = backend ?? NullGeometryBackend.Instance;
    }

    public async Task<QueryResult<T>> Query<T>(Query query, CancellationToken ct = default)
        where T : class // ADR-0278 item 1 (TASK-0618)
        => (await Begin<T>(query, ct).ConfigureAwait(false))(ct);

    // ADR-0276 item 2 (P0.248, TASK-0616): the part of a query in the serial section. A handler of two parts
    // (ISplitQueryHandler) reads the Document and the backend here, and the function that this gives runs its long part;
    // the session calls the function after the section. Each other handler runs whole here. The version of the answer is the
    // version that the section read.
    internal async Task<Func<CancellationToken, QueryResult<T>>> Begin<T>(Query query, CancellationToken ct)
        where T : class
    {
        if (query is null) throw new ArgumentNullException(nameof(query));

        var stopwatch = Stopwatch.StartNew();
        var version = _document.Version;

        if (!_registry.TryFind(query.Name, query.SchemaVersion, out var handler))
        {
            var error = new ErrorDetail(
                DiagnosticCodes.QueryUnknown,
                $"No handler registered for query '{query.Name}'@{query.SchemaVersion}.");
            var unknown = new QueryResult<T>(
                QueryName: query.Name,
                AsOfDocumentVersion: version,
                Result: default,
                Diagnostics: Array.Empty<Diagnostic>(),
                Error: error,
                DurationMs: stopwatch.ElapsedMilliseconds);
            return _ => unknown;
        }

        if (handler is Queries.ISplitQueryHandler split)
        {
            var rest = split.Begin(query, _document, _backend, ct);
            return token => Typed<T>(query, version, rest(token), stopwatch);
        }

        var handlerResult = await handler.Handle(query, _document, _backend, ct).ConfigureAwait(false);
        var whole = Typed<T>(query, version, handlerResult, stopwatch);
        return _ => whole;
    }

    private static QueryResult<T> Typed<T>(Query query, long version, QueryHandlerResult handlerResult, Stopwatch stopwatch)
        where T : class
    {
        // Box-to-T cast. Failure here is a programmer error (caller asked for
        // the wrong T); surface as an error rather than throwing through to
        // the transport surface. Default(T) on null Result is intentional
        // when the handler legitimately returned null. TASK-0485: the code is E-QRY-RESULT-TYPE, because E-QRY-UNKNOWN
        // means a query that no handler matches.
        T? typed = default;
        if (handlerResult.IsSuccess && handlerResult.Result is not null)
        {
            if (handlerResult.Result is T cast)
                typed = cast;
            else
                return new QueryResult<T>(
                    QueryName: query.Name,
                    AsOfDocumentVersion: version,
                    Result: default,
                    Diagnostics: handlerResult.Diagnostics,
                    Error: new ErrorDetail(
                        DiagnosticCodes.QueryResultType,
                        $"Query '{query.Name}' returned {handlerResult.Result.GetType().Name}, " +
                        $"but caller requested {typeof(T).Name}."),
                    DurationMs: stopwatch.ElapsedMilliseconds);
        }

        return new QueryResult<T>(
            QueryName: query.Name,
            AsOfDocumentVersion: version,
            Result: typed,
            Diagnostics: handlerResult.Diagnostics,
            Error: handlerResult.Error,
            DurationMs: stopwatch.ElapsedMilliseconds);
    }
}
