using Design.Contracts;
using Design.Core.Hosting;

namespace Design.Core;

// One Document, its backend, its command bus, its query bus and its event sink
// behind one serial section (TASK-0034).
//
// A command, a query and a read never overlap, so a reader never sees a commit
// in the middle. ADR-0008 section 6 says that a query is serialized against
// commands, and ADR-0014 section 3 says that the backend is single-threaded from
// the view of the engine. Before this type the Document, the backends and the
// readers had no common lock, and a probe gave thousands of exceptions
// (DocumentSessionConcurrencyTests).
//
// The order of the locks is fixed: this section first, then the semaphore of the
// bus. A commit takes the lock of the sink and releases it, and only then takes
// the lock of a host (for example the broadcaster of the HTTP host), so a commit
// never holds the two. The handshake of the HTTP host, inside Read, takes the lock
// of the broadcaster and then the lock of the sink (EventBroadcaster.AttachAndPrime).
// No deadlock occurs, because only the handshake holds the two locks together. A
// host that reads the Document and also takes a lock of its own must do it inside
// Read, after this section. Finding E24 of the codebase review of 2026-10-04
// (R-0033, TASK-0321): until TASK-0321 this comment gave the order "the sink, then
// the host", which the handshake does not keep.
//
// One queue for each kind of access is the accepted cost: a long query delays a
// command. TASK-0034, section "Scope (out)", gives the reason not to add a
// reader-writer lock or snapshot isolation now.
public sealed class DocumentSession
{
    private readonly SemaphoreSlim _serial = new(1, 1);
    private readonly Document _document;
    private readonly IEventSink _events;
    private readonly CommandBus _commands;
    private readonly QueryBus _queries;
    private readonly Design.Contracts.Geometry.IGeometryBackend _backend;

    // The sink is the decorated sink when a host decorates one, and the sink of
    // the kit when a host does not. The session builds the one command bus of
    // the Document; a second bus on the same Document is refused (CommandBus).
    public DocumentSession(DesignKit kit, IEventSink? events = null)
    {
        ArgumentNullException.ThrowIfNull(kit);

        _document = kit.Document;
        _events = events ?? kit.Events;
        _commands = kit.CreateCommandBus(_events);
        _queries = kit.CreateQueryBus();
        CommandRegistry = kit.CommandRegistry;
        QueryRegistry = kit.QueryRegistry;
        Kinds = kit.Kinds;
        BackendIdentity = kit.Backend.Identity;
        _backend = kit.Backend;
        Runs = new Analysis.CalculationRunner(kit.App);
    }

    // ADR-0605 (row B2.2, TASK-1206): the results of the calculations, beside the project and never in the Document, and the runner of the
    // long calculations. The two are here, so the desktop, the phone and the surface have the same ones.
    public Persistence.ResultStore Results { get; } = new();

    public Analysis.CalculationRunner Runs { get; }

    // The registries are filled before the session exists and do not change
    // after, so a host can read them with no lock.
    public CommandRegistry CommandRegistry { get; }

    public QueryRegistry QueryRegistry { get; }

    // ADR-0297 item 5: the kinds of record of the Document, for a fork.
    internal HistoryKinds.RecordKinds Kinds { get; }

    // The identifier does not change for the life of the Document.
    public Guid DocumentId => _document.DocumentId;

    // ADR-0015 item 7: the unit does not change for the life of the Document.
    public string LengthUnit => _document.LengthUnit;

    // ADR-0071 item 1: the kind of the Document, which is fixed when the Document is made.
    public string Kind => _document.Kind;

    // ADR-0015 item 5: the backend that each log entry of this session records.
    public Design.Contracts.Geometry.BackendIdentity BackendIdentity { get; }

    // The path of the document file, or null for a session with no file. It changes
    // at a save.
    public string? FilePath => _commands.Journal?.FilePath;

    // ADR-0015 items 8 to 10: a host gives the session its file before the first
    // command, after an open applied each entry with no write.
    internal void Attach(Persistence.DocumentJournal journal)
    {
        ArgumentNullException.ThrowIfNull(journal);
        if (_commands.Journal is not null)
            throw new InvalidOperationException("The session has a document file.");
        _commands.Journal = journal;
        Results.MoveTo(Persistence.ResultStore.FolderOf(journal.FilePath));
    }

    // ADR-0015 item 9: moves the document file to a new name, in the serial section,
    // and later entries go there. The target must not exist. It gives null, or the
    // error E-IO-SAVE-FAILED, and the file then stays where it was.
    public Task<ErrorDetail?> SaveAs(string path, CancellationToken ct = default)
        => SaveAs(path, [], ct);

    // The same save; a save that leaves the old file, because its delete failed, adds the warning W-IO-OLD-FILE-KEPT to
    // the list (finding E164 of the codebase review of 2026-11-06 (e), TASK-0251).
    public async Task<ErrorDetail?> SaveAs(string path, ICollection<Diagnostic> warnings, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(warnings);
        ArgumentException.ThrowIfNullOrEmpty(path);

        RefuseReentry();
        RefuseClosed();
        await _serial.WaitAsync(ct).ConfigureAwait(false);
        Hold();
        try
        {
            if (_commands.Journal is not { } journal)
                return new ErrorDetail(DiagnosticCodes.IoSaveFailed, "The session has no document file.");
            if (journal.Broken)
                return new ErrorDetail(DiagnosticCodes.IoSaveFailed, $"An earlier write of the document file {journal.FilePath} failed.");

            try
            {
                if (journal.MoveTo(Path.GetFullPath(path)) is { } kept)
                    warnings.Add(new Diagnostic(
                        Severity.Warning,
                        DiagnosticCodes.IoOldFileKept,
                        $"The document is saved, but the old file {kept} could not be deleted. It opens as a second document.",
                        kept));
                // ADR-0605 item 4: the results follow their project.
                Results.MoveTo(Persistence.ResultStore.FolderOf(journal.FilePath));
                return null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new ErrorDetail(DiagnosticCodes.IoSaveFailed, $"The save to {path} failed: {ex.Message}");
            }
        }
        finally
        {
            Release();
        }
    }

    // A cancellation stops the command while it waits for the section. After
    // the bus starts the commit, it does not stop (ADR-0006 section 4).
    public Task<CommandResult> Apply(Command command, CancellationToken ct = default)
        => Apply(command, entry: false, ct);

    // ADR-0204 item 5 (TASK-0507, finding E6 (c)): a command name that no handler holds goes through the bus, so its refusal
    // takes the next Seq and gives the event command.rejected, as each other refusal does. A host calls it after the registry
    // of the session holds no handler for the name; a name that a handler holds throws ArgumentException.
    public async Task<CommandResult> RefuseUnknown(string name, int schemaVersion, Guid commandId, CancellationToken ct = default)
    {
        RefuseReentry();
        RefuseClosed();
        await _serial.WaitAsync(ct).ConfigureAwait(false);
        Hold();
        try
        {
            return await _commands.RefuseUnknown(name, schemaVersion, commandId, ct).ConfigureAwait(false);
        }
        finally
        {
            Release();
        }
    }

    // ADR-0015 item 8: an open applies each entry of the file one time, with no
    // look-up in the idempotency cache (finding E75).
    internal Task<CommandResult> ApplyEntry(Command command, CancellationToken ct = default)
        => Apply(command, entry: true, ct);

    private async Task<CommandResult> Apply(Command command, bool entry, CancellationToken ct)
    {
        RefuseReentry();
        RefuseClosed();
        await _serial.WaitAsync(ct).ConfigureAwait(false);
        Hold();
        try
        {
            return await (entry ? _commands.ApplyEntry(command, ct) : _commands.Apply(command, ct)).ConfigureAwait(false);
        }
        finally
        {
            Release();
        }
    }

    // ADR-0188 item 5 (phase P16, TASK-0463): the commands of one group in one serial section, so no other command comes between
    // the check of the version and the last command. Each command must have the same group, which is not null. When version is
    // not null and the Document has another version, nothing applies and the outcome is stale: the caller compares again.
    //
    // Each command commits as a step of the group, with its own log entry (Q3 A of the codebase review of 2026-11-23). The apply
    // stops at the first command that does not apply: a refusal, a cancellation before its handler, or a command whose identifier
    // the bus knows (finding E198: the bus gives the cached result, and the version does not move). The section then applies one
    // Undo with no cancellation, which reverses each step of the group that applied (ADR-0188 item 3), and the log holds it.
    // A handler that throws gets the same Undo, and its exception then goes to the caller. The bus has no rollback of the backend
    // (finding E21), so a group never needs one.
    // TASK-0473 (finding E245 of the codebase review of 2026-11-25): the exception of a handler that throws in a group holds the
    // index of its command under this key, so a caller names the command that threw. Until TASK-0473 the accept named the index
    // 0 for each command that threw, because its list of results was still empty.
    public const string FailedIndexKey = "Design.Core.DocumentSession.FailedIndex";

    // Finding E250 of the codebase review of 2026-11-28 (TASK-0477): the same exception holds under this key false when the Undo of
    // the steps that applied did not apply, or threw, so a caller says that they stay applied; true when no step stays. Until
    // TASK-0477 the session dropped the result of that Undo, and the accept said that nothing applied.
    public const string ReversedKey = "Design.Core.DocumentSession.Reversed";

    // Finding E266 of the codebase review of 2026-11-29 (TASK-0502): the same exception holds under this key the results of the
    // commands of the group before it went out, an IReadOnlyList<CommandResult>, so a caller keeps the refusal of the command
    // whose Undo threw. Until TASK-0502 the results stayed in a local list of the session.
    public const string ResultsKey = "Design.Core.DocumentSession.Results";

    public async Task<GroupOutcome> ApplyGroup(IReadOnlyList<Command> commands, long? version, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(commands);
        if (commands.Count == 0 || commands[0].GroupId is not { } group || commands.Any(command => command.GroupId != group))
            throw new ArgumentException("A group holds at least one command, and each command has the same group, which is not null.", nameof(commands));

        RefuseReentry();
        RefuseClosed();
        await _serial.WaitAsync(ct).ConfigureAwait(false);
        Hold();
        try
        {
            if (version is { } expected && _document.Version != expected)
                return new GroupOutcome(true, _document.Version, [], null, false, null);

            var start = _document.Version;
            var results = new List<CommandResult>(commands.Count);
            for (var i = 0; i < commands.Count; i++)
            {
                CommandResult result;
                try
                {
                    result = await _commands.Apply(commands[i], ct).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    bool reversed;
                    try
                    {
                        reversed = await ReverseGroup(start, group).ConfigureAwait(false) is null or { Status: CommandStatus.Applied };
                    }
                    catch (Exception)
                    {
                        // E250: the exception of the handler goes out, not the exception of the Undo. Finding E255 of the second
                        // codebase review of 2026-11-28 (TASK-0488): a cancellation of the Undo too; the Undo runs with no token of
                        // the caller, so it is a fault of the journal or of a handler, and until TASK-0488 it went out with no keys.
                        reversed = false;
                    }

                    exception.Data[FailedIndexKey] = i;
                    exception.Data[ReversedKey] = reversed;
                    exception.Data[ResultsKey] = results.ToArray();
                    throw;
                }

                var known = result.Status == CommandStatus.Applied && result.DocumentVersion != start + results.Count + 1;
                if (!known)
                    results.Add(result);
                if (known || result.Status != CommandStatus.Applied)
                {
                    CommandResult? undo;
                    try
                    {
                        undo = await ReverseGroup(start, group).ConfigureAwait(false);
                    }
                    catch (Exception exception)
                    {
                        // Finding E258 of the third codebase review of 2026-11-28 (TASK-0498): the Undo after a refused or a known
                        // command throws too, so its exception says where the group stopped and that the steps stay, as E255 does.
                        exception.Data[FailedIndexKey] = i;
                        exception.Data[ReversedKey] = false;
                        exception.Data[ResultsKey] = results.ToArray();
                        throw;
                    }

                    return new GroupOutcome(false, start, results, i, known, undo);
                }
            }

            return new GroupOutcome(false, start, results, null, false, null);
        }
        finally
        {
            Release();
        }
    }

    // The Undo of the steps of a group that applied after the version start, or null when none applied. It runs in the section
    // of the caller and is not cancelled: a commit does not stop (ADR-0006 section 4). ADR-0190 (TASK-0473, finding E242): the
    // Undo has the group, so the log marks the reversal, and no Redo applies the part of the proposal that ran.
    private async Task<CommandResult?> ReverseGroup(long start, Guid group)
        => _document.Version == start ? null : await _commands.Reverse(group).ConfigureAwait(false);

    public async Task<QueryResult<T>> Query<T>(Query query, CancellationToken ct = default)
        where T : class // ADR-0278 item 1 (TASK-0618)
    {
        RefuseReentry();
        RefuseClosed();
        await _serial.WaitAsync(ct).ConfigureAwait(false);
        Hold();
        Func<CancellationToken, QueryResult<T>> rest;
        try
        {
            rest = await _queries.Begin<T>(query, ct).ConfigureAwait(false);
        }
        finally
        {
            Release();
        }

        // ADR-0276 item 3 (P0.248, TASK-0616; finding E275): the long part of a check runs after the section, on the copy that
        // its first part made, so a command does not wait for it.
        return rest(ct);
    }

    // ADR-0605 item 1 (row B2.2, TASK-1206): the start of the long form of a query, in the section. The work of its plan runs later, on
    // the copy that the plan holds.
    public async Task<Analysis.CalculationStart> StartOf(Query query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        RefuseReentry();
        RefuseClosed();
        await _serial.WaitAsync(ct).ConfigureAwait(false);
        Hold();
        try
        {
            var start = QueryRegistry.TryFind(query.Name, query.SchemaVersion, out var handler) && handler is Analysis.ICalculationHandler calculation
                ? calculation.Begin(query, _document, _backend, ct)
                : new Analysis.CalculationStart(null, new ErrorDetail(DiagnosticCodes.RunQuery, NoLongForm(query)));
            return start with { Version = _document.Version };
        }
        finally
        {
            Release();
        }
    }

    private string NoLongForm(Query query)
    {
        var names = QueryRegistry.Handlers.Where(handler => handler is Analysis.ICalculationHandler).Select(handler => handler.QueryName).Order(StringComparer.Ordinal).ToList();
        return $"The query '{query.Name}'@{query.SchemaVersion} has no long form. " + (names.Count == 0 ? "No query has one now." : $"These queries have one: {string.Join(", ", names)}.");
    }

    // A read of the Document and of the events in the section. ADR-0279 items 3 and 4 (P0.251, TASK-0619; finding E19): the
    // function gets a view that the end of the section closes, so a reference that leaves the section throws at its next
    // use, and it gets the events without Append.
    public async Task<T> Read<T>(Func<IDocumentView, IEventLog, T> read, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(read);
        SectionView? view = null;

        RefuseReentry();
        RefuseClosed();
        await _serial.WaitAsync(ct).ConfigureAwait(false);
        Hold();
        try
        {
            view = new SectionView(_document, _events);
            return read(view, view);
        }
        finally
        {
            view?.Close();
            Release();
        }
    }

    // ADR-0048 item 3 (phase P8g, TASK-0157): a read of the Document and of the geometry of its bodies in the
    // section, as a query reads them, for an export that is not a query. The function must not keep a
    // reference to the Document or to the backend after it returns.
    // ADR-0279 item 4 (TASK-0619): the function gets the view of the Document that the end of the section closes.
    public async Task<T> ReadGeometry<T>(Func<IDocumentView, Design.Contracts.Geometry.IGeometryBackend, T> read, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(read);
        SectionView? view = null;

        RefuseReentry();
        RefuseClosed();
        await _serial.WaitAsync(ct).ConfigureAwait(false);
        Hold();
        try
        {
            view = new SectionView(_document, _events);
            return read(view, _backend);
        }
        finally
        {
            view?.Close();
            Release();
        }
    }

    // A call into the session from code that runs inside the section, an event
    // sink or a read function, waited for the section that its own flow holds,
    // and each other client waited behind it (finding E20 of the review of
    // 2026-10-04, TASK-0051). The flow that holds the section carries a token in
    // an AsyncLocal, and the session refuses a call that carries the token of the
    // current holder. A task that code inside the section starts inherits the
    // token, so it is refused too while the section is held. After the section
    // ends the token is stale, and the task waits like each other caller.
    //
    // Two limits (findings E42 and E43 of the review of 2026-10-09, TASK-0058):
    //   - A task that a sink starts and does not wait for is refused or accepted
    //     by timing: refused while the section is held, accepted after. Such a
    //     task cannot wait for itself, so a refusal of it is a false alarm. Start
    //     detached work inside ExecutionContext.SuppressFlow, so that it carries
    //     no token and waits like each other caller.
    //   - A flow that carries no execution context, for example a dedicated
    //     thread, carries no token, so the session does not see its call back.
    //     If the sink waits for such a flow, the call waits for ever.
    // The rule for a sink therefore is: do not wait for work on another thread.
    private readonly AsyncLocal<object?> _flow = new();
    private object? _holder;

    private void RefuseReentry()
    {
        var token = _flow.Value;
        if (token is not null && ReferenceEquals(token, Volatile.Read(ref _holder)))
            throw new InvalidOperationException(
                "A call entered the DocumentSession from inside its own serial section: from an event sink, "
                + "from a read function, or from a task that one of them started. The call would wait for "
                + "itself. Make the call after the section ends.");
    }

    // The end of the session (finding E66 of the codebase review of 2026-10-17,
    // TASK-0079). A host calls this before it frees the backend. The session refuses
    // each later call, and Close returns when the serial section is free, so that no
    // command, query or read still runs on the backend. Until TASK-0079 the stop of a
    // host ended its wait for an open request after about 3 s, and the backend was
    // freed under a command that still ran.
    //
    // Close has no time limit. A commit does not stop (ADR-0006 section 4), and a
    // backend that is freed under a native call can corrupt memory, so a command that
    // never ends holds the stop of its host. A caller that waits for the section when
    // Close starts gets the section after it, sees the flag and is refused.
    public void Close()
    {
        RefuseReentry();
        Volatile.Write(ref _closed, true);
        // ADR-0605 item 7: the calculations stop, and no result goes to a file after the end of the session.
        Runs.Close();
        Results.Close();
        _serial.Wait();
        try
        {
            // ADR-0015: no command runs, so the file closes after its last line.
            _commands.Journal?.Dispose();
        }
        finally
        {
            _serial.Release();
        }
    }

    private bool _closed;

    private void RefuseClosed()
    {
        if (Volatile.Read(ref _closed))
            throw new InvalidOperationException(
                "The DocumentSession is closed: its host stopped, and its backend is freed or about to be freed.");
    }

    // Not async, so that the value of the AsyncLocal stays in the caller and
    // reaches the code that the caller runs in the section. A caller that waited
    // for the section while Close ran leaves it at once.
    private void Hold()
    {
        if (Volatile.Read(ref _closed))
        {
            _serial.Release();
            RefuseClosed();
        }

        var token = new object();
        Volatile.Write(ref _holder, token);
        _flow.Value = token;
    }

    private void Release()
    {
        Volatile.Write(ref _holder, null);
        _serial.Release();
    }
}

// ADR-0188 item 5 (phase P16, TASK-0463): the outcome of DocumentSession.ApplyGroup. Stale is true when the Document had another
// version, and then nothing applied. Version is the version of the Document before the group. Results holds the result of each
// command that ran, with no result for a known command. FailedIndex names the command that stopped the group, Known is true
// when the bus knew its identifier, and Undo is the result of the Undo that reversed the group, or null when no step applied.
public sealed record GroupOutcome(
    bool Stale,
    long Version,
    IReadOnlyList<CommandResult> Results,
    int? FailedIndex,
    bool Known,
    CommandResult? Undo);
