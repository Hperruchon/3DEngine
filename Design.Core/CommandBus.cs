using System.Collections.ObjectModel;
using System.Diagnostics;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Geometry;
using Design.Core.HistoryKinds;

namespace Design.Core;

// Per ADR-0006: serial execution per Document, atomic commit-at-end.
// Per ADR-0006 §7: duplicate CommandId returns the cached CommandResult.
// Per ADR-0008 §2: every Apply returns a structured CommandResult.
// Per ADR-0005: events have monotonic Seq. Per ADR-0020: Document.Version counts applied
// commands. The bus keeps Seq; the Document keeps the version; neither is computed
// from the other.
// Per ADR-0012 §2: bus owns the active backend and passes it to every Handle call.
//
// DocumentSession puts commands, queries and reads of one Document in one serial
// section (TASK-0034). The semaphore here stays for the callers with no session,
// Replay and the tests; inside a session it is always free.
public sealed class CommandBus
{
    private readonly Document _document;
    private readonly CommandRegistry _registry;
    private readonly IEventSink _events;
    private readonly IdempotencyCache? _idempotency;
    private readonly IGeometryBackend _backend;

    // ADR-0296: the version of the app that each line of the document file records, or null for a bus with no host.
    private readonly string? _app;
    private readonly SemaphoreSlim _serial = new(1, 1);
    private long _nextSeq = 1;

    // ADR-0297: the description of each kind of record. The bus reads it and names no kind.
    private readonly RecordKinds _kinds;

    // Each record that a commit of this bus created, live or not. One bus serves one Document from its first command, so the
    // set is complete (TASK-0058). An identifier is given one time in its kind.
    private readonly HashSet<(Type Kind, Guid Id)> _created = [];

    // ADR-0031 item 3: the steps of the Document, for Undo and Redo. One bus serves
    // one Document from its first command, so the history is complete, as the set
    // above is.
    private readonly StepHistory _history = new();

    // ADR-0190 item 2 (TASK-0473): the group whose reversal the session applies now (Reverse), or null.
    private Guid? _reversal;

    // ADR-0297 item 7: what follows in a step, and the tables of the steps for the feature list.
    internal StepFollow Follow { get; }

    // Finding E24 part 2 (TASK-0628, ADR-0281): only the engine makes a bus; a host gets one from its DocumentSession.
    internal CommandBus(
        Document document,
        CommandRegistry registry,
        IEventSink events,
        IGeometryBackend? backend = null,
        IdempotencyCache? idempotency = null,
        string? app = null,
        RecordKinds? kinds = null)
        : this(document, registry, events, backend, idempotency ?? new IdempotencyCache(), deduplicate: true, kinds ?? RecordKinds.All)
    {
        _app = app;
    }

    // A replay applies each entry of a log one time. The cache protects against a
    // transport that sends a command again (ADR-0006 §7); a log is not a
    // transport, and a live cache of 1,024 results can let one CommandId enter
    // the log two times (finding E17 of the codebase review of 2026-10-04).
    internal static CommandBus ForReplay(
        Document document,
        CommandRegistry registry,
        IEventSink events,
        IGeometryBackend? backend)
        => new(document, registry, events, backend, idempotency: null, deduplicate: false, RecordKinds.All);

    private CommandBus(
        Document document,
        CommandRegistry registry,
        IEventSink events,
        IGeometryBackend? backend,
        IdempotencyCache? idempotency,
        bool deduplicate,
        RecordKinds kinds)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _backend = backend ?? NullGeometryBackend.Instance;
        _idempotency = deduplicate ? idempotency : null;
        _kinds = kinds;
        Follow = new StepFollow(document, kinds, _backend);

        // One bus for each Document (finding E10). The sequence counter belongs to the bus, therefore a second bus on the same
        // Document would start the sequence at 1 again. The Document holds its bus (ADR-0281).
        if (!_document.Claim(this))
            throw new InvalidOperationException(
                "The Document already has a command bus. Use the DocumentSession of the Document.");
    }

    public Document Document => _document;

    // ADR-0015 item 4: the file that each applied command goes into before its
    // result, or null for a bus with no file (a replay, the command line with no --file, a test).
    // The session sets it, in its serial section or before its first command.
    internal Persistence.DocumentJournal? Journal { get; set; }

    public Task<CommandResult> Apply(Command command, CancellationToken ct = default)
        => Apply(command, lookUp: true, ct);

    // ADR-0204 item 5 (phase P0.206, TASK-0507, finding E6 (c) of the codebase review of 2026-09-23): a command name that no
    // handler holds goes through the bus, so its refusal takes the next Seq and gives the event command.rejected with
    // E-CMD-UNKNOWN, as each other refusal does. No Command exists for such a name, and TASK-0002 refused a sentinel type of
    // Command, so the bus takes the name. Until TASK-0507 the command line and POST /commands made the refusal outside the bus,
    // with no event and no Seq. The refusal does not go into the idempotency cache, and the journal writes nothing (ADR-0015
    // item 1 stores applied commands only). A name that a handler holds is an error of the caller.
    internal async Task<CommandResult> RefuseUnknown(string name, int schemaVersion, Guid commandId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (_registry.TryFind(name, schemaVersion, out _))
            throw new ArgumentException($"A handler holds the command '{name}'@{schemaVersion}.", nameof(name));

        var stopwatch = Stopwatch.StartNew();
        await _serial.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var (result, record) = Rejection(commandId, name, schemaVersion, UnknownError(name, schemaVersion), stopwatch, diagnostics: null);
            await _events.Append(record, CancellationToken.None).ConfigureAwait(false);
            return result;
        }
        finally
        {
            _serial.Release();
        }
    }

    private static ErrorDetail UnknownError(string name, int schemaVersion) => new(
        DiagnosticCodes.CommandUnknown,
        $"No handler registered for '{name}'@{schemaVersion}.");

    // ADR-0015 item 8: an open applies each entry of the file one time. The file can
    // hold one CommandId two times (E17), and a look-up in the cache skipped the
    // second entry with no error (finding E75 of the second codebase review of
    // 2026-10-28). The result still goes into the cache, as in a live session.
    internal Task<CommandResult> ApplyEntry(Command command, CancellationToken ct = default)
        => Apply(command, lookUp: false, ct);

    // ADR-0190 item 2 (TASK-0473, finding E242): the Undo of the steps of a failed group, with the group of the proposal, so the
    // log marks it. The session calls it in its serial section, with no cancellation (ADR-0188 item 5).
    internal async Task<CommandResult> Reverse(Guid group)
    {
        _reversal = group;
        try
        {
            return await Apply(new Commands.UndoCommand { GroupId = group }, CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            _reversal = null;
        }
    }

    private async Task<CommandResult> Apply(Command command, bool lookUp, CancellationToken ct)
    {
        if (command is null) throw new ArgumentNullException(nameof(command));

        var stopwatch = Stopwatch.StartNew();
        await _serial.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (lookUp && _idempotency is not null && _idempotency.TryGet(command.CommandId, out var cached))
                return cached;

            // Change, then publish (TASK-0034, scope item 7; the owner accepted it on
            // 2026-09-30). Decide changes the Document, and the result goes into the
            // cache. Only then do the events go to the sink, with
            // CancellationToken.None: the commit is done, and a cancellation must not
            // stop it in the middle (finding E4). A sink must not throw (IEventSink,
            // finding E18): until TASK-0140 this comment said that a subscriber
            // recovers a lost event with a reset, and no code sends one for it.
            // A retry with the same CommandId gets the cached result while the cache
            // holds it: the cache keeps the last results up to its capacity, 1,024 by default
            // (ADR-0006 §7, finding E31).
            // E100 (TASK-0123): an open (ApplyEntry) and a replay (a bus with no cache) apply an
            // entry of a log, which the guard of a repeated identifier does not refuse.
            var (result, events) = await Decide(command, entry: !lookUp || _idempotency is null, stopwatch, ct).ConfigureAwait(false);

            // Finding E22 of the codebase review of 2026-10-04 (R-0033, TASK-0321): a cancelled result does not go
            // into the cache, so a retry with the same CommandId runs the handler again. Until TASK-0321 the retry got
            // Cancelled with no call of the handler until 1,024 other results took the place of the cancellation.
            if (result.Status != CommandStatus.Cancelled)
                _idempotency?.Store(command.CommandId, result);

            foreach (var record in events)
                await _events.Append(record, CancellationToken.None).ConfigureAwait(false);

            return result;
        }
        finally
        {
            _serial.Release();
        }
    }

    private static ErrorDetail? OutOfBound(Command command, IReadOnlyDictionary<string, FieldSchema> fields, IReadOnlyDictionary<string, object?> values)
    {
        foreach (var (name, field) in fields)
        {
            if (field is { Above: null, AtLeast: null } || values.GetValueOrDefault(name) is not double value)
                continue;
            if (double.IsFinite(value) && !(value <= field.Above) && !(value < field.AtLeast))
                continue;
            var bound = field.Above is { } above ? FormattableString.Invariant($"above {above}") : FormattableString.Invariant($"at least {field.AtLeast}");
            return new ErrorDetail(DiagnosticCodes.GeomInvalidParam, FormattableString.Invariant($"{command.Name} requires a finite number {bound} for '{name}', and it has {value}."));
        }

        return null;
    }

    private async Task<(CommandResult Result, IReadOnlyList<EventRecord> Events)> Decide(
        Command command,
        bool entry,
        Stopwatch stopwatch,
        CancellationToken ct)
    {
        // The value flows into the handler and goes back at the end of this method.
        Sketch.SketchResults.ApplyingEntry.Value = entry;

        // 1. Lookup
        if (!_registry.TryFind(command.Name, command.SchemaVersion, out var handler))
            return Reject(command, UnknownError(command.Name, command.SchemaVersion), stopwatch);

        // ADR-0015 item 4: after a failed write the file is not the log, so the
        // session refuses each later command before its handler runs.
        if (Journal is { Broken: true } broken)
            return Reject(command, new ErrorDetail(
                DiagnosticCodes.IoWriteFailed,
                $"An earlier write of the document file {broken.FilePath} failed, so the session refuses each command."), stopwatch);

        // ADR-0071 item 2: a command applies only in a kind of document that its handler permits, so an assembly
        // holds no body and a part holds no reference. The refusal comes before the handler runs.
        if (!Commands.DocumentKinds.Permits(handler, _document.Kind))
            return Reject(command, new ErrorDetail(
                DiagnosticCodes.CommandKindRefused,
                $"The command '{command.Name}' does not apply in a document of the kind '{_document.Kind}' (ADR-0071 item 2)."), stopwatch);

        // Finding E163 of the codebase review of 2026-11-06 (d) (TASK-0242): a caller in the process can give a null value
        // to a required field, and the file then held an entry that an open refuses. The refusal comes before the handler,
        // so the backend and the Document do not change.
        if (handler is Persistence.ICommandEncoder fields
            && handler.Parameters.FirstOrDefault(field => field.Value.Required && fields.Encode(command).GetValueOrDefault(field.Key) is null) is { Key: { } missing })
            return Reject(command, new ErrorDetail(
                DiagnosticCodes.CommandFieldMissing,
                $"The command '{command.Name}' has no value for its required field '{missing}'."), stopwatch);

        // ADR-0878 item 3 (row B17.4, TASK-1739): a number that a formula gives has no other source. An entry of a log is not tested.
        if (handler is Persistence.ICommandEncoder encoder && Sizes.SizeTable.Linked(command, encoder, _document) is { } linked)
            return Reject(command, linked, stopwatch);

        // 2. Optimistic version check
        if (command.ExpectedDocumentVersion is { } expected && expected != _document.Version)
        {
            var error = new ErrorDetail(
                DiagnosticCodes.CommandVersionStale,
                $"Expected document version {expected} but document is at {_document.Version}.");
            return Reject(command, error, stopwatch);
        }

        // ADR-0885: the bounds that the parameters declare, at the place where each handler had its own check.
        if (handler is Persistence.ICommandEncoder bounded && OutOfBound(command, handler.Parameters, bounded.Encode(command)) is { } outside)
            return Reject(command, outside, stopwatch);

        // ADR-0277 item 3 (P0.249, TASK-0617; finding E21 of the codebase review of 2026-10-04, answer Q3 A of the owner of
        // 2026-12-20): the handler gets a view of the backend that records each solid that it makes. When the command does not
        // commit (a rejection, a cancellation, a refusal of the bus or an exception), the bus frees each of them, so the backend
        // holds the solids of the Document only, and the same command can come again. From the commit on, the solids stay.
        var made = new Geometry.RecordingBackend(_backend);
        var kept = false;
        try
        {
            // 3. Run handler. No mutation of Document until commit-at-end. The handler
            // is the last step that observes the token.
            CommandHandlerResult handlerResult;
            try
            {
                handlerResult = await handler.Handle(command, _document, made, ct).ConfigureAwait(false);
            }
            // Finding E22 of the codebase review of 2026-10-04 (R-0033, TASK-0321): only a cancellation of the caller is
            // Cancelled. An OperationCanceledException with a live token of the caller leaves the bus, as each other
            // exception of a handler does. Until TASK-0321 the bus turned each such exception into Cancelled.
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return Cancel(command, stopwatch);
            }

            if (!handlerResult.IsSuccess)
                return Reject(command, handlerResult.Error!, stopwatch, handlerResult.Diagnostics);

            if (handlerResult.History != HistoryMove.None)
            {
                kept = true;
                return Move(command, handler, handlerResult, stopwatch, entry);
            }

            // A step that the engine refuses for what it does to a record, before the log holds it (ADR-0262 item 3).
            if (Follow.Refusal(command, handlerResult.Changes) is { } unfit)
                return Reject(command, unfit, stopwatch);

            var edits = Edits(command, handlerResult.Changes);

            if (Journal is { } journal && Write(journal, command, handler, handlerResult, stopwatch) is { } refused)
                return refused;

            edits = Follow.WithSizeLinks(command, Follow.WithMechanics(Follow.WithWirePaths(command, Follow.WithContactShapes(command, Follow.WithMakings(command, StepFollow.WithFaults(StepFollow.WithOrigins(edits)))))));
            edits = Follow.WithLooks(command, edits, out var dropped);
            Follow.Remember(command, edits);
            kept = true;
            var (result, events) = Commit(command, [edits], reversal: false, handlerResult.Outputs, dropped is null ? handlerResult.Diagnostics : [.. handlerResult.Diagnostics, dropped], stopwatch);

            // ADR-0227 items 1 to 4: what follows is a part of the step, and its events come after the events of the handler.
            var step = Follow.After(edits, follow => Apply(command, follow, reversal: false, events, TakeSeqs(follow.Count)));
            _history.Record(new Step(command.CommandId, command.GroupId, step));
            return (result, events);
        }
        finally
        {
            if (!kept)
                made.ReleaseMade();
        }
    }

    // ADR-0297 item 3: the changes of a handler with the record before each one. A handler gives a record one time. It creates a record
    // with an identifier that this bus never gave to a record of the kind (ADR-0021 item 1: a consumed body never becomes live again),
    // and it removes or changes only a live record, as the description of the kind permits. A list that breaks a rule is a defect
    // in the handler or the backend, not a rejection of the command, so the bus throws. It throws before the commit, so the
    // Document does not change (findings E44 and E53 of the reviews of 2026-10-09 and 2026-10-11).
    private IReadOnlyList<RecordEdit> Edits(Command command, IReadOnlyList<RecordChange> changes)
    {
        if (changes.Count == 0)
            return [];

        var edits = new List<RecordEdit>(changes.Count);
        var seen = new HashSet<(Type, Guid)>();
        foreach (var change in changes)
        {
            var kind = _kinds.Of(change.Kind);
            var live = change.Action == RecordAction.Created ? null : _document.FindRecord(change.Kind, change.Id);
            var fault = change.Action switch
            {
                _ when !seen.Add((change.Kind, change.Id)) => "which is in its changes two times",
                RecordAction.Created when kind.OneForEachThing => _document.FindRecord(change.Kind, change.Id) is null ? null : "which is live",
                RecordAction.Created => _created.Contains((change.Kind, change.Id)) ? "which this bus created before" : null,
                _ when live is null => "which is not live",
                RecordAction.Removed => kind.CommandRemoves ? null : "and only an Undo removes a record of this kind",
                _ when !kind.CommandChanges => "and a record of this kind never changes",
                _ => kind.Keeps(live, change.Record!) ? null : "and it changes a part that the record must keep",
            };
            if (fault is not null)
                throw new InvalidOperationException(
                    $"The handler of '{command.Name}'@{command.SchemaVersion} gives the change {change.Action} of the {kind.Name} {change.Id}, "
                    + $"{fault}. The rules are in {kind.Decisions}.");

            edits.Add(new RecordEdit(kind, change.Id, live, change.Record));
        }

        return edits;
    }

    // ADR-0031 items 4, 7 and 8: an Undo or a Redo. The bus makes the lists from the
    // step, so Edits does not judge them: a reversal makes a consumed body
    // live again, which ADR-0021 item 1, as amended, permits only here. No call of the
    // backend: each body that a reversal makes live again is still in the backend.
    private (CommandResult, IReadOnlyList<EventRecord>) Move(
        Command command,
        ICommandHandler handler,
        CommandHandlerResult handlerResult,
        Stopwatch stopwatch,
        bool entry)
    {
        if (handlerResult.History is not (HistoryMove.Undo or HistoryMove.Redo)
            || handlerResult.Changes.Count > 0)
            throw new InvalidOperationException(
                $"The handler of '{command.Name}'@{command.SchemaVersion} gives the move {handlerResult.History} and a list of "
                + "changes, or a move that does not exist. ADR-0031 item 7: the bus computes the changes of a move.");

        // ADR-0188 item 4 (phase P16, TASK-0463): a group holds steps only. An Undo or a Redo in a group would move a unit that
        // the group itself builds, and a failed accept could then reverse a step of the person, so the bus refuses it before the
        // history and the file. ADR-0190 items 1 and 2 (TASK-0473, finding E242): the one exception is the reversal of a failed
        // group, an Undo with the group of the proposal. The session applies it (Reverse), and an open or a replay applies it as
        // an entry of the log: the bus refused each other Undo with a group before the file, so each such entry is a reversal.
        var undo = handlerResult.History == HistoryMove.Undo;
        var reversal = undo && command.GroupId is { } marked && (entry || _reversal == marked);
        if (command.GroupId is { } group && !reversal)
            return Reject(command, new ErrorDetail(
                DiagnosticCodes.CommandGroupMove,
                $"The command '{command.Name}' has the group {group}. A group holds steps only, so an Undo or a Redo has no group (ADR-0188 item 4)."),
                stopwatch, handlerResult.Diagnostics);

        if ((undo ? _history.NextUndo : _history.NextRedo) is not { } unit)
            return Reject(command, undo
                ? new ErrorDetail(DiagnosticCodes.CommandNothingToUndo, "The document has no step to undo.")
                : new ErrorDetail(DiagnosticCodes.CommandNothingToRedo, "The document has no undone step to redo."),
                stopwatch, handlerResult.Diagnostics);

        // ADR-0190 item 2: a reversal reverses the steps of its own group only.
        if (reversal && unit[^1].GroupId != command.GroupId)
            return Reject(command, new ErrorDetail(
                DiagnosticCodes.CommandGroupMove,
                $"The Undo of the group {command.GroupId} reverses the steps of that group only, and the last unit of the history has another group (ADR-0190 item 2)."),
                stopwatch, handlerResult.Diagnostics);

        if (Journal is { } journal && Write(journal, command, handler, handlerResult, stopwatch) is { } refused)
            return refused;

        // ADR-0188 item 3: a unit of a group has several steps. The output commandId gives the last step of the unit, which is the
        // step of ADR-0031 item 1 for a unit of one step. An Undo reverses the steps from the last to the first, and a Redo
        // applies them again from the first to the last, each with its changes of ADR-0031 item 4, in one commit.
        var outputs = new Outputs(new Dictionary<string, object?> { ["commandId"] = unit[^1].CommandId });
        if (undo)
        {
            var reversed = Commit(command, [.. unit.Reverse().Select(step => step.Edits.Select(edit => edit.Reversed).ToList())], reversal: true, outputs, handlerResult.Diagnostics, stopwatch);
            // ADR-0190 item 3: the reversal of a failed group puts nothing on the redo list.
            if (reversal)
                _history.Reversed();
            else
                _history.Undone();
            return reversed;
        }

        var applied = Commit(command, [.. unit.Select(step => step.Edits)], reversal: false, outputs, handlerResult.Diagnostics, stopwatch);
        _history.Redone();
        return applied;
    }

    // ADR-0015 item 4: the entry goes into the file before the commit, so each
    // applied command is in the file before its result. A command that the file
    // cannot hold, or a failed write, is a rejection, and the Document does not
    // change. The body that the handler made stays in the backend: a leak, not a
    // wrong Document.
    private (CommandResult, IReadOnlyList<EventRecord>)? Write(
        Persistence.DocumentJournal journal,
        Command command,
        ICommandHandler handler,
        CommandHandlerResult handlerResult,
        Stopwatch stopwatch)
    {
        if (handler is not Persistence.ICommandEncoder encoder)
            throw new InvalidOperationException(
                $"The handler of '{command.Name}'@{command.SchemaVersion} has no encoder, so a document file cannot hold its "
                + "command. ADR-0015 item 11: each handler of HandlerCatalog implements ICommandEncoder.");

        var line = Persistence.EntryCodec.Entry(_document.Version + 1, _backend.Identity, command, encoder.Encode(command), _app, out var refusal);
        if (line is null)
            return Reject(command, new ErrorDetail(DiagnosticCodes.IoNotEncodable, refusal!), stopwatch, handlerResult.Diagnostics);

        try
        {
            journal.Append(line);
            return null;
        }
        catch (IOException ex)
        {
            return Reject(command, new ErrorDetail(DiagnosticCodes.IoWriteFailed, ex.Message), stopwatch, handlerResult.Diagnostics);
        }
    }

    // 4. Commit: compute each Seq, append the log, then add, remove and replace the records. The
    // log append adds one to the version (ADR-0020). All events of one commit share
    // consecutive Seqs, in the order of ADR-0031 item 5: command.applied, then for each kind in
    // the order of RecordKinds its created, its removed and its changed records.
    // A subscriber that draws between two events therefore never sees fewer
    // bodies than the result has. Nothing here awaits, therefore nothing here
    // stops in the middle.
    //
    // ADR-0188 item 3 (phase P16, TASK-0463): an Undo or a Redo of a unit of several steps gives one list of edits for each step. The
    // commit gives command.applied once, then the events of each list in the order of ADR-0031 item 5, one list after the
    // other. A unit of one step gives the events of ADR-0031 item 5, as before.
    private (CommandResult Result, List<EventRecord> Events) Commit(
        Command command,
        IReadOnlyList<IReadOnlyList<RecordEdit>> steps,
        bool reversal,
        Outputs outputs,
        IReadOnlyList<Diagnostic> diagnostics,
        Stopwatch stopwatch)
    {
        var count = 1 + steps.Sum(edits => edits.Count);
        var appliedSeq = TakeSeqs(count);
        var events = new List<EventRecord>(count)
        {
            Event(appliedSeq, command, "command.applied", new Dictionary<string, object?>
            {
                ["name"] = command.Name,
                ["schemaVersion"] = command.SchemaVersion,
            }),
        };

        _document.AppendCommand(new LogEntry(command, _backend.Identity));

        var seq = appliedSeq + 1;
        foreach (var edits in steps)
        {
            Apply(command, edits, reversal, events, seq);
            seq += edits.Count;
        }

        var result = new CommandResult(
            CommandId: command.CommandId,
            CommandName: command.Name,
            Status: CommandStatus.Applied,
            AppliedAtSeq: appliedSeq,
            DocumentVersion: _document.Version,
            Outputs: outputs,
            Diagnostics: diagnostics,
            Error: null,
            DurationMs: stopwatch.ElapsedMilliseconds);
        return (result, events);
    }

    // The edits of one step to the Document and their events, from the sequence seq. ADR-0031 item 6: a removal by an Undo gives the event
    // <Name>.removed, and a removal by a command or a Redo gives the event of the description of the kind.
    private void Apply(Command command, IReadOnlyList<RecordEdit> edits, bool reversal, List<EventRecord> events, long seq)
    {
        foreach (var (kind, id, before, after) in _kinds.InOrder(edits))
        {
            if (after is null)
            {
                _document.RemoveRecord(kind.Record, id);
                events.Add(Event(seq++, command, reversal ? kind.Name + ".removed" : kind.RemovedByCommand, new Dictionary<string, object?> { [kind.IdField] = id }));
            }
            else if (before is null)
            {
                _document.AddRecord(after);
                _created.Add((kind.Record, id));
                events.Add(Event(seq++, command, kind.CreatedEvent, kind.Fields(RecordAction.Created, after)));
            }
            else
            {
                _document.ReplaceRecord(after);
                events.Add(Event(seq++, command, kind.Name + ".changed", kind.Fields(RecordAction.Changed, after)));
            }
        }
    }

    private (CommandResult, IReadOnlyList<EventRecord>) Reject(
        Command command,
        ErrorDetail error,
        Stopwatch stopwatch,
        IReadOnlyList<Diagnostic>? diagnostics = null)
    {
        var (result, record) = Rejection(command.CommandId, command.Name, command.SchemaVersion, error, stopwatch, diagnostics);
        return (result, [record]);
    }

    // The one shape of a refusal, for a command and for a name that no handler holds (RefuseUnknown).
    private (CommandResult, EventRecord) Rejection(
        Guid commandId,
        string name,
        int schemaVersion,
        ErrorDetail error,
        Stopwatch stopwatch,
        IReadOnlyList<Diagnostic>? diagnostics)
    {
        // A rejection does not change the version (ADR-0020) and takes the next Seq.
        var seq = TakeSeqs(1);

        var record = Event(seq, commandId, "command.rejected", new Dictionary<string, object?>
        {
            ["name"] = name,
            ["schemaVersion"] = schemaVersion,
            ["errorCode"] = error.Code,
        });

        var result = new CommandResult(
            CommandId: commandId,
            CommandName: name,
            Status: CommandStatus.Rejected,
            AppliedAtSeq: null,
            DocumentVersion: _document.Version,
            Outputs: Outputs.Empty,
            Diagnostics: diagnostics ?? Array.Empty<Diagnostic>(),
            Error: error,
            DurationMs: stopwatch.ElapsedMilliseconds);
        return (result, record);
    }

    private (CommandResult, IReadOnlyList<EventRecord>) Cancel(Command command, Stopwatch stopwatch)
    {
        var seq = TakeSeqs(1);

        var record = Event(seq, command, "command.cancelled", new Dictionary<string, object?>
        {
            ["name"] = command.Name,
            ["schemaVersion"] = command.SchemaVersion,
        });

        var result = new CommandResult(
            CommandId: command.CommandId,
            CommandName: command.Name,
            Status: CommandStatus.Cancelled,
            AppliedAtSeq: null,
            DocumentVersion: _document.Version,
            Outputs: Outputs.Empty,
            Diagnostics: Array.Empty<Diagnostic>(),
            Error: null,
            DurationMs: stopwatch.ElapsedMilliseconds);
        return (result, [record]);
    }

    // Takes count consecutive Seqs and gives the first. Until TASK-0035 this
    // method also refused a Seq at or below the version, which coupled the two
    // counters; ADR-0020 §2 separates them, and the version can no longer go back.
    private long TakeSeqs(int count)
    {
        var first = _nextSeq;
        _nextSeq += count;
        return first;
    }

    // The payload is read-only. The broadcaster gives one record to each subscriber, to
    // each action of the host and to the ring of /events; until TASK-0074 an action could
    // change the value that the ring kept (finding E63 of the codebase review of
    // 2026-10-13).
    private EventRecord Event(long seq, Command command, string kind, Dictionary<string, object?> payload)
        => Event(seq, command.CommandId, kind, payload);

    private EventRecord Event(long seq, Guid commandId, string kind, Dictionary<string, object?> payload) => new(
        Seq: seq,
        Timestamp: DateTime.UtcNow,
        DocumentId: _document.DocumentId,
        CauseCommandId: commandId,
        Kind: kind,
        Payload: new ReadOnlyDictionary<string, object?>(payload));
}
