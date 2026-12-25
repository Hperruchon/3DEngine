using System.Diagnostics;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Assets;
using Design.Core.Preview;
using Design.Core.Proposing;

namespace Design.Api.Http;

// ADR-0220 (phase P27, TASK-0529): the fork of an agent. The host gives the agent one fork of the Document that stays open: a
// second DocumentSession with its own backend, as the fork of a preview. The agent sends normal commands and queries to its fork
// (AgentForkEndpoint), and the person sees no Accept for them. The commands that the fork applied since its base are the change
// of the agent; a review adds them to the queue as one proposal, and only the Accept of the person changes the Document of the
// person: one ApplyGroup, one step of undo (item 5).
//
// The base of the fork is the version of the Document of the person that the fork copied. A commit of the person moves the
// base: the subscription marks the fork behind and asks the worker for a replay, which copies the log again and applies the
// commands of the agent again in their order (item 3). The first command that no longer applies cuts the list: the agent reads
// its index and its code, and the commands from it on are in Dropped.
//
// The locks. One request or one replay at a time holds the gate. The gate comes before the lock of the session of the person and
// before the lock of the queue. The subscription runs inside a commit of the person, so it takes neither the gate nor a lock of a
// session; it only marks the fork and queues the worker.
//
// The fork lives in the memory of the host: it is lost when the host stops (item 6).
public sealed class AgentFork : IDisposable
{
    // Item 4: a fork holds at most 256 commands of the agent.
    public const int MostCommands = 256;

    public const string Working = "working";
    public const string Review = "review";
    public const string Failed = "failed";

    private const string CommandApplied = "command.applied";

    private readonly DocumentSession _person;
    private readonly Proposals _proposals;
    private readonly Func<IGeometryBackend> _forks;
    private readonly IAssetSource? _assets;
    private readonly IDisposable _subscription;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _stop = new();
    private readonly object _workerLock = new();
    private readonly Guid _group = Guid.NewGuid();

    private List<(ProposedCommand Text, Command Command)> _commands = new();
    private List<ProposedCommand> _dropped = new();
    private DocumentSession? _session;
    private IGeometryBackend? _backend;
    private long _base;
    private long _version;
    private int? _failedIndex;
    private string? _failedCode;
    private Guid? _review;
    private ErrorDetail? _error;
    private volatile bool _behind;
    private int _shown = -1;
    private Task _worker = Task.CompletedTask;
    private bool _queued;
    private bool _disposed;
    private long _lastReplayTicks;
    private int _replays;

    internal AgentFork(
        DocumentSession person,
        Proposals proposals,
        Func<Action<EventRecord>, IDisposable> subscribe,
        Func<IGeometryBackend> forks,
        IAssetSource? assets)
    {
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(proposals);
        ArgumentNullException.ThrowIfNull(subscribe);
        ArgumentNullException.ThrowIfNull(forks);
        _person = person;
        _proposals = proposals;
        _forks = forks;
        _assets = assets;
        _subscription = subscribe(OnEvent);
    }

    // Item 5: the count of the commands of the agent while its fork is open and not in review, else null. The window reads it at
    // each frame, so the call takes no lock.
    public int? Count()
    {
        var shown = Volatile.Read(ref _shown);
        return shown >= 0 ? shown : null;
    }

    // Item 3: the time of the last replay at a commit of the person, and the count of the replays. The measure of the task reads
    // them; a replay at the open of the fork counts too.
    public TimeSpan LastReplay => TimeSpan.FromTicks(Interlocked.Read(ref _lastReplayTicks));

    public int Replays => Volatile.Read(ref _replays);

    // Item 1: opens the fork at the version of the Document of the person. Created is false when the fork was already open, and
    // the state is then the state of that fork.
    internal async Task<(AgentForkState State, bool Created)> Open(CancellationToken ct)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _stop.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            if (_session is not null)
            {
                await SyncLocked(linked.Token).ConfigureAwait(false);
                if (_session is not null)
                    return (StateLocked(), false);
            }

            ResetLocked();
            _behind = true;
            await ReplayLocked(linked.Token).ConfigureAwait(false);
            return (StateLocked(), true);
        }
        finally
        {
            _gate.Release();
        }
    }

    // Item 1: the state of the fork, or null when no fork is open.
    internal async Task<AgentForkState?> State(CancellationToken ct)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _stop.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            await SyncLocked(linked.Token).ConfigureAwait(false);
            return _session is null && _error is null ? null : StateLocked();
        }
        finally
        {
            _gate.Release();
        }
    }

    // Item 4: applies one command of the agent to its fork. The result is the result of the fork, as POST /commands gives it. Only
    // a command that the fork applied joins the list, with no expected version: the accept applies the list as a group at the
    // version of its result (item 4). Each command of the fork has the group of the fork, so the bus refuses an Undo and a Redo
    // with E-CMD-GROUP-MOVE, as it refuses them in the accept of a proposal. The refusal is the code of a fork that cannot take
    // the command, else null.
    // ADR-0223 item 1 (phase P17b, TASK-0533): open is true for POST /commands on the desktop, which opens the fork when none is
    // open.
    internal async Task<(CommandResult? Result, string? Refusal)> Apply(ProposedCommand text, Command command, CancellationToken ct, bool open = false)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _stop.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            await SyncLocked(linked.Token).ConfigureAwait(false);
            if (open)
                await OpenLocked(linked.Token).ConfigureAwait(false);
            if (RefusalLocked() is { } refusal)
                return (null, refusal);
            if (_review is not null)
                return (null, DiagnosticCodes.ApiForkInReview);
            if (_commands.Count >= MostCommands)
                return (null, DiagnosticCodes.ApiForkFull);

            var grouped = command with { GroupId = _group };
            var result = await _session!.Apply(grouped, linked.Token).ConfigureAwait(false);
            if (result.Status == CommandStatus.Applied && result.DocumentVersion == _version + 1)
            {
                _commands.Add((text with { ExpectedDocumentVersion = null }, grouped with { ExpectedDocumentVersion = null }));
                _version++;
                _failedIndex = null;
                _failedCode = null;
                _dropped = new();
            }

            PublishLocked();
            return (result, null);
        }
        finally
        {
            _gate.Release();
        }
    }

    // ADR-0223 item 1 (phase P17b, TASK-0533): POST /commands on the desktop with a name that no handler knows. The bus of the fork
    // refuses it with E-CMD-UNKNOWN, as the bus of the Document does on design-api-http, and the event goes to no client. The
    // fork opens when none is open.
    internal async Task<(CommandResult? Result, string? Refusal)> RefuseUnknown(string name, int schemaVersion, Guid commandId, CancellationToken ct)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _stop.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            await SyncLocked(linked.Token).ConfigureAwait(false);
            await OpenLocked(linked.Token).ConfigureAwait(false);
            if (RefusalLocked() is { } refusal)
                return (null, refusal);
            return (await _session!.RefuseUnknown(name, schemaVersion, commandId, linked.Token).ConfigureAwait(false), null);
        }
        finally
        {
            _gate.Release();
        }
    }

    // Item 4: a query of the agent on its fork, also while the fork is in review.
    internal async Task<(QueryResult<object>? Result, string? Refusal)> Query(Query query, CancellationToken ct)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _stop.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            await SyncLocked(linked.Token).ConfigureAwait(false);
            if (RefusalLocked() is { } refusal)
                return (null, refusal);
            return (await _session!.Query<object>(query, linked.Token).ConfigureAwait(false), null);
        }
        finally
        {
            _gate.Release();
        }
    }

    // ADR-0605 item 8 (row B2.2, TASK-1206): the start of a long calculation on the fork. A fork that cannot answer gives its code.
    internal async Task<CalculationStart> StartOf(Query query, CancellationToken ct)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _stop.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            await SyncLocked(linked.Token).ConfigureAwait(false);
            return RefusalLocked() is { } refusal
                ? new CalculationStart(null, new ErrorDetail(refusal, "The fork of the agent cannot answer."))
                : await _session!.StartOf(query, linked.Token).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    // Item 5: the agent asks for a review. The commands of the fork become one proposal at the end of the queue, and the fork
    // takes no command until the person decides. The proposal is null when the queue is full; the refusal is the code of a fork
    // that cannot ask, else null.
    // ADR-0248 item 1 (TASK-0562): the targets of the review, checked by the route, empty for none.
    internal async Task<(Proposal? Proposal, string? Refusal)> AskReview(string summary, IReadOnlyList<SelectionPath> targets, CancellationToken ct)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _stop.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            await SyncLocked(linked.Token).ConfigureAwait(false);
            if (RefusalLocked() is { } refusal)
                return (null, refusal);
            if (_review is not null)
                return (null, DiagnosticCodes.ApiForkInReview);
            if (_commands.Count == 0)
                return (null, DiagnosticCodes.ApiBadRequest);

            var commands = _commands.ToList();
            var added = await _person.Read((document, _) => _proposals.Add(summary, commands, document, targets), linked.Token).ConfigureAwait(false);
            if (added is not null)
                _review = added.Id;
            PublishLocked();
            return (added, null);
        }
        finally
        {
            _gate.Release();
        }
    }

    // Item 1: the agent closes its fork. A proposal of the fork stays in the queue. The result is false when no fork was open.
    internal async Task<bool> Close(CancellationToken ct)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _stop.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            var open = _session is not null || _error is not null;
            ResetLocked();
            return open;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        lock (_workerLock)
        {
            if (_disposed)
                return;
            _disposed = true;
        }

        _subscription.Dispose();
        _stop.Cancel();
        try
        {
            _worker.Wait();
        }
        catch (AggregateException)
        {
            // The worker reads the token of the stop; its end is the only thing that the stop waits for.
        }

        _gate.Wait();
        try
        {
            ResetLocked();
        }
        finally
        {
            _gate.Release();
        }
    }

    // Item 3: a commit of the person marks the fork behind and queues one replay. A burst of commits gives one replay at the last
    // version, as the worker of the previews does.
    // Finding E269 of the codebase review of 2026-12-18 (b) (TASK-0596): the host calls this method inside the serial section of
    // the person, so the worker starts inside ExecutionContext.SuppressFlow (DocumentSession, findings E42 and E43). Until
    // TASK-0596 the worker carried the token of that section, and a read of the replay that came before the end of the commit was
    // refused; the fork then stayed on the old base.
    private void OnEvent(EventRecord record)
    {
        if (record.Kind != CommandApplied)
            return;
        _behind = true;
        lock (_workerLock)
        {
            if (_disposed || _queued)
                return;
            _queued = true;
            using (ExecutionContext.SuppressFlow())
                _worker = _worker.ContinueWith(_ => Background(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default).Unwrap();
        }
    }

    private async Task Background()
    {
        lock (_workerLock)
            _queued = false;
        try
        {
            await _gate.WaitAsync(_stop.Token).ConfigureAwait(false);
            try
            {
                await SyncLocked(_stop.Token).ConfigureAwait(false);
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            // The host stops.
        }
    }

    // Item 5: a review that the person accepted empties the list, because its commands are now in the Document of the person; a
    // review that the person rejected, that the agent withdrew or that failed gives the list back to the agent. While the
    // proposal waits or applies, the fork does not replay, so it does not meet its own commands in the log of the person.
    private async Task SyncLocked(CancellationToken ct)
    {
        if (_session is null)
            return;

        if (_review is { } id)
        {
            var proposal = _proposals.Find(id);
            if (proposal?.State is ProposalStates.Open or ProposalStates.Applying)
            {
                PublishLocked();
                return;
            }

            _review = null;
            if (proposal?.State == ProposalStates.Accepted)
            {
                _commands = new();
                _dropped = new();
                _failedIndex = null;
                _failedCode = null;
                _behind = true;
            }
        }

        if (_behind)
            await ReplayLocked(ct).ConfigureAwait(false);
        PublishLocked();
    }

    // Item 3: the replay. It copies the log of the person inside a read, opens a new fork on a new backend, and applies the commands
    // of the agent again in their order. A copy that does not replay closes the fork with the code E-API-FORK-FAILED.
    private async Task ReplayLocked(CancellationToken ct)
    {
        try
        {
            await ReplayOnceLocked(ct).ConfigureAwait(false);
        }
        catch
        {
            // A request that stops, or the stop of the host, leaves the fork as it was, and the next request replays it. E269
            // (TASK-0596): each other exception does the same; until TASK-0596 it left the fork marked current on the old base.
            _behind = true;
            throw;
        }
    }

    private async Task ReplayOnceLocked(CancellationToken ct)
    {
        var clock = Stopwatch.StartNew();
        _behind = false;
        var source = await _person.Read((document, _) => ForkSource.Of(document), ct).ConfigureAwait(false);
        var backend = _forks();
        DocumentSession session;
        try
        {
            session = await DocumentFork.Open(source, backend, _assets, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            (backend as IDisposable)?.Dispose();
            ResetLocked();
            _error = new ErrorDetail(DiagnosticCodes.ApiForkFailed, $"The fork could not replay the log of the Document at version {source.Version}: {ex.Message}");
            PublishLocked();
            return;
        }
        catch
        {
            (backend as IDisposable)?.Dispose();
            throw;
        }

        var kept = new List<(ProposedCommand Text, Command Command)>(_commands.Count);
        var dropped = new List<ProposedCommand>();
        int? failedIndex = null;
        string? failedCode = null;
        var version = source.Version;
        try
        {
            for (var index = 0; index < _commands.Count; index++)
            {
                if (failedIndex is null)
                {
                    var result = await session.Apply(_commands[index].Command, ct).ConfigureAwait(false);
                    if (result.Status == CommandStatus.Cancelled && ct.IsCancellationRequested)
                        throw new OperationCanceledException(ct);
                    if (result.Status == CommandStatus.Applied && result.DocumentVersion == version + 1)
                    {
                        kept.Add(_commands[index]);
                        version++;
                        continue;
                    }

                    failedIndex = index;
                    failedCode = result.Error?.Code ?? (result.Status == CommandStatus.Applied ? DiagnosticCodes.ApiProposalCommandKnown : null);
                }

                dropped.Add(_commands[index].Text);
            }
        }
        catch
        {
            DocumentFork.Close(session);
            (backend as IDisposable)?.Dispose();
            throw;
        }

        CloseSessionLocked();
        _session = session;
        _backend = backend;
        _base = source.Version;
        _version = version;
        _commands = kept;
        if (failedIndex is not null)
        {
            _failedIndex = failedIndex;
            _failedCode = failedCode;
            _dropped = dropped;
        }

        Interlocked.Exchange(ref _lastReplayTicks, clock.Elapsed.Ticks);
        Interlocked.Increment(ref _replays);
        PublishLocked();
    }

    // ADR-0223 item 1: opens the fork at the version of the Document of the person when no fork is open, as POST /fork does. A
    // fork that failed stays failed until the agent closes it.
    private async Task OpenLocked(CancellationToken ct)
    {
        if (_session is not null || _error is not null)
            return;
        ResetLocked();
        _behind = true;
        await ReplayLocked(ct).ConfigureAwait(false);
    }

    private string? RefusalLocked()
        => _error is not null ? DiagnosticCodes.ApiForkFailed
            : _session is null ? DiagnosticCodes.ApiForkNotFound
            : null;

    private AgentForkState StateLocked()
        => new(
            _error is not null ? Failed : _review is not null ? Review : Working,
            _base,
            _version,
            _review,
            [.. _commands.Select(command => command.Text)],
            _failedIndex,
            _failedCode,
            [.. _dropped],
            _error);

    private void PublishLocked()
        => Volatile.Write(ref _shown, _session is not null && _review is null && _error is null ? _commands.Count : -1);

    private void ResetLocked()
    {
        CloseSessionLocked();
        _commands = new();
        _dropped = new();
        _failedIndex = null;
        _failedCode = null;
        _review = null;
        _error = null;
        _base = 0;
        _version = 0;
        PublishLocked();
    }

    private void CloseSessionLocked()
    {
        var session = _session;
        var backend = _backend;
        _session = null;
        _backend = null;
        if (session is null)
            return;
        try
        {
            DocumentFork.Close(session);
        }
        finally
        {
            (backend as IDisposable)?.Dispose();
        }
    }
}

// Item 1: the fork of the agent as GET /fork gives it. State is working, review or failed. BaseVersion is the version of the
// Document of the person that the fork copied, and Version the version of the fork. ProposalId is the proposal of the review, or
// null. Commands holds the commands of the agent that the fork applied, in their order. FailedIndex, FailedCode and Dropped give
// the last replay that cut the list (item 3): the index of the first command that no longer applied, its code, and that command
// with each later one. Error is the cause of a failed fork.
public sealed record AgentForkState(
    string State,
    long BaseVersion,
    long Version,
    Guid? ProposalId,
    IReadOnlyList<ProposedCommand> Commands,
    int? FailedIndex,
    string? FailedCode,
    IReadOnlyList<ProposedCommand> Dropped,
    ErrorDetail? Error);
