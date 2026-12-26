using Design.Contracts;
using Design.Core.Persistence;
using Design.Values;

namespace Design.Core.Analysis;

public enum RunState
{
    Waiting,
    Running,
    Done,
    Stopped,
    Failed,
}

// One look at a run. Percent goes from 0 to 100 and never goes back. Version is the version of the Document that the calculation read.
// Stale is null before the end. Saved is true when a file holds the result, false when only the session holds it, with the reason in
// NotSaved, and null when nobody asked for a file or before the end.
public sealed record CalculationRun(
    Guid Id,
    string Query,
    RunState State,
    double Percent,
    long Version,
    CalculationAnswer? Partial,
    CalculationResult? Result,
    bool? Saved,
    string? NotSaved,
    ErrorDetail? Error)
{
    public bool? Stale { get; init; }

    // The word to show, or null before the end. The word inside Result can be the one of a design that changed after it.
    public string? Word => Result is null ? null : Verdicts.Token(new KeptResult(Result, Stale != false).Verdict);
}

// The last kept result of a question, and if the design changed after it.
public sealed record KeptResult(CalculationResult Result, bool Stale)
{
    // The word to show. A result that is out of date proves nothing about the design of now, so its old word does not come back.
    public Verdict Verdict => Stale ? Verdict.NotVerified : Result.Answer.Verdict;
}

// ADR-0605 items 1 and 7 (row B2.2, TASK-1206): the one runner of the long calculations of a session. The window calls it directly, also
// on the phone, and the surface gives it to an agent as POST, GET and DELETE /runs.
//
// One calculation runs at a time, on its own thread, and the others wait in their order. A calculation answers for the design of the
// moment of its start by a client, and no command waits for it.
public sealed class CalculationRunner
{
    // A run that waits holds a copy of a part of the design, so their count has a limit.
    public const int MostWaiting = 16;

    // The ended runs that a client can still read.
    public const int MostEnded = 32;

    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Run> _runs = [];
    private readonly List<Run> _waiting = [];
    private readonly Queue<Guid> _ended = [];
    private readonly string? _app;
    private bool _working;
    private bool _closed;

    internal CalculationRunner(string? app) => _app = app;

    private sealed class Run(Guid id, Query query, CalculationSource source, ResultStore? store, long version, CalculationPlan plan)
    {
        public Guid Id { get; } = id;
        public Query Query { get; } = query;
        public CalculationSource Source { get; } = source;
        public ResultStore? Store { get; } = store;
        public long Version { get; } = version;

        // Null after the end, so the copy of the design leaves the memory.
        public CalculationPlan? Plan { get; set; } = plan;
        public CancellationTokenSource Stop { get; } = new();

        // A client asked for the stop. The lock holds it, so a late answer never wins against a stop.
        public bool Stopped { get; set; }
        public RunState State { get; set; }
        public double Percent { get; set; }
        public CalculationAnswer? Partial { get; set; }
        public CalculationResult? Result { get; set; }
        public bool? Saved { get; set; }
        public string? NotSaved { get; set; }
        public ErrorDetail? Error { get; set; }

        public CalculationRun Look() => new(Id, Query.Name, State, Percent, Version, Partial, Result, Saved, NotSaved, Error);
    }

    // Starts a calculation on the design of the session, and keeps its result in the store of the session.
    public Task<(CalculationRun? Run, ErrorDetail? Refusal)> Start(DocumentSession session, Query query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        return Start(session.StartOf, session.Results, query, ct);
    }

    // store is null for a design that is not the one of the project, for example the fork of an agent: no file keeps its result.
    public async Task<(CalculationRun? Run, ErrorDetail? Refusal)> Start(CalculationSource source, ResultStore? store, Query query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(query);
        lock (_lock)
        {
            if (Full() is { } full)
                return (null, full);
        }

        CalculationStart start;
        try
        {
            start = await source(query, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return (null, Failure(ex));
        }

        if (start.Plan is not { } plan)
            return (null, start.Refusal);

        var run = new Run(Guid.NewGuid(), query, source, store, start.Version, plan);
        lock (_lock)
        {
            if (Full() is { } full)
                return (null, full);
            _runs[run.Id] = run;
            _waiting.Add(run);
            if (!_working)
            {
                _working = true;
                // The thread takes no flow of the caller, so a start inside the section of a session is no call back into it
                // (DocumentSession, findings E42 and E43).
                new Thread(Work) { IsBackground = true, Name = "calculation" }.UnsafeStart();
            }

            return (run.Look(), null);
        }
    }

    // The state of a run, or null for an identifier that no run has. Each look at a finished run compares its key with the design of now.
    public async Task<CalculationRun?> Get(Guid id, CancellationToken ct = default)
    {
        Run? run;
        CalculationRun look;
        lock (_lock)
        {
            if (!_runs.TryGetValue(id, out run))
                return null;
            look = run.Look();
        }

        return look.Result is { } result ? look with { Stale = await IsStale(run.Source, run.Query, result, ct).ConfigureAwait(false) } : look;
    }

    // Stops a run, and gives its state at once, or null for an identifier that no run has. A run that waits is stopped now. A run in
    // progress is stopped when its calculation sees it. A run that ended does not change.
    public CalculationRun? Stop(Guid id)
    {
        Run? run;
        CalculationRun look;
        lock (_lock)
        {
            if (!_runs.TryGetValue(id, out run))
                return null;
            StopLocked(run);
            look = run.Look();
        }

        Cancel(run);
        return look;
    }

    // The result that the store has for the question of a query, also after an open of the project, or null.
    public async Task<KeptResult?> Kept(DocumentSession session, Query query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(query);
        var start = await session.StartOf(query, ct).ConfigureAwait(false);
        return start.Plan is { KeepAs: { } name } plan && session.Results.Read(name) is { } result && result.Query == query.Name
            ? new KeptResult(result, result.Inputs != plan.Inputs.Key())
            : null;
    }

    // The session ends: each run stops, and none starts.
    internal void Close()
    {
        List<Run> runs;
        lock (_lock)
        {
            _closed = true;
            runs = [.. _runs.Values];
            runs.ForEach(StopLocked);
        }

        runs.ForEach(Cancel);
    }

    // A design that cannot answer the question any more, for example with its body gone, is another design.
    private static async Task<bool> IsStale(CalculationSource source, Query query, CalculationResult result, CancellationToken ct)
    {
        try
        {
            return (await source(query, ct).ConfigureAwait(false)).Plan?.Inputs.Key() != result.Inputs;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return true;
        }
    }

    private void StopLocked(Run run)
    {
        if (run.State is not (RunState.Waiting or RunState.Running))
            return;
        run.Stopped = true;
        if (_waiting.Remove(run))
            EndLocked(run, RunState.Stopped);
    }

    // Outside the lock: a cancel runs the callbacks of the calculation on this thread. A fault of one of them stops neither the other runs
    // nor the end of the session.
    private static void Cancel(Run run)
    {
        if (!run.Stopped)
            return;
        try
        {
            run.Stop.Cancel();
        }
        catch (AggregateException)
        {
            // The run is marked as stopped, so its answer is lost in each case.
        }
    }

    private ErrorDetail? Full()
        => _closed ? new ErrorDetail(DiagnosticCodes.RunFailed, "The project is closed, so no calculation starts.")
            : _waiting.Count >= MostWaiting ? new ErrorDetail(DiagnosticCodes.RunBusy, $"{MostWaiting} calculations wait already. Wait for one, or stop one.")
            : null;

    private void Work()
    {
        while (true)
        {
            Run run;
            lock (_lock)
            {
                if (_waiting.Count == 0)
                {
                    _working = false;
                    return;
                }

                run = _waiting[0];
                _waiting.RemoveAt(0);
                run.State = RunState.Running;
            }

            Calculate(run, run.Plan!);
        }
    }

    private void Calculate(Run run, CalculationPlan plan)
    {
        CalculationResult result;
        try
        {
            var answer = plan.Work((percent, partial) => Report(run, percent, partial), run.Stop.Token);
            result = new CalculationResult(plan.Inputs.Query, plan.Inputs.Method, _app, plan.Inputs.Key(), DateTime.UtcNow, answer);
        }
        catch (Exception ex)
        {
            lock (_lock)
            {
                if (!run.Stopped)
                    run.Error = Failure(ex);
                EndLocked(run, run.Error is null ? RunState.Stopped : RunState.Failed);
            }

            return;
        }

        // A stop that comes before this point leaves the last kept result. A stop that comes later finds a calculation that is complete.
        lock (_lock)
        {
            if (run.Stopped)
            {
                EndLocked(run, RunState.Stopped);
                return;
            }
        }

        bool? saved = null;
        string? notSaved = null;
        ErrorDetail? error = null;
        try
        {
            if (plan.KeepAs is { } name && run.Store is { } store)
            {
                notSaved = store.Write(name, result);
                saved = notSaved is null;
            }
        }
        catch (Exception ex)
        {
            error = Failure(ex);
        }

        lock (_lock)
        {
            (run.Saved, run.NotSaved) = (saved, notSaved is not null && plan.NotSavedCode is { } code ? $"{code}: {notSaved}" : notSaved);
            run.Error = error;
            run.Result = error is null ? result : null;
            run.Percent = error is null ? 100 : run.Percent;
            EndLocked(run, error is null ? RunState.Done : RunState.Failed);
        }
    }

    private void Report(Run run, double percent, CalculationAnswer? partial)
    {
        lock (_lock)
        {
            if (run.Stopped)
                throw new OperationCanceledException("A client stopped the calculation.");
            if (percent > run.Percent)
                run.Percent = Math.Min(percent, 100);
            run.Partial = partial is null ? run.Partial : partial with { IsPartial = true };
        }
    }

    private void EndLocked(Run run, RunState state)
    {
        run.State = state;
        run.Plan = null;
        run.Partial = null;
        _ended.Enqueue(run.Id);
        while (_ended.Count > MostEnded)
            _runs.Remove(_ended.Dequeue());
    }

    private static ErrorDetail Failure(Exception ex)
        => (ex as CalculationRefused)?.Error ?? new(DiagnosticCodes.RunFailed, $"The calculation ended with a fault, and it has no answer. The design did not change. {ex.GetType().Name}: {ex.Message}");
}
