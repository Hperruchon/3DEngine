---
id: 0006
title: Command execution model
status: Amended
topic: Contracts, runtime
date: 2026-04-28
supersedes: []
superseded-by: []
amends: []
amended-by: ['0008', '0020', '0031']
affects:
  - Design.Core/CommandBus.cs
enforced-by: Design.Tests/CommandBusTests.cs
notes: ADR-0008 extended the CommandResult shape. ADR-0020 changed the meaning of the version.
---

# ADR 0006 — Command Execution Model

## Status

Accepted — 2026-04-28

## Context

The CommandBus is the only mutator (ADR 0004). To remain that *and* support real-world operations, the execution model must answer:

- Are commands synchronous or asynchronous?
- How do long-running operations report progress?
- How are they cancelled?
- What happens when commands arrive faster than the engine can apply them (back-pressure)?
- What happens if two clients submit conflicting commands at once?

Choosing the *simplest correct answer* for V1 matters more than choosing the most flexible one. Concurrency, in particular, is the wrong place to be clever early.

## Decision

### 1. Commands apply atomically; results are exactly one of three states

```
CommandResult.Status ∈ { Applied, Rejected, Cancelled }
```

- **Applied** — the Document moved forward by exactly one log entry; events were emitted.
- **Rejected** — the Document is unchanged; a structured error is returned; an event `command.rejected` is emitted.
- **Cancelled** — the Document is unchanged; the command was abandoned mid-execution; `command.cancelled` is emitted.

There is no partial application. A command either lands or does not. This is the strongest invariant in the system and is non-negotiable.

A handler that throws an exception other than a cancellation of the caller has a defect. The exception leaves the bus before
the commit, so the Document does not change, and the bus gives no fourth state and no event (added 2026-11-30, finding E17,
see History).

### 2. The bus is async on the surface, serial in execution

```
Task<CommandResult> Apply(Command, CancellationToken)
```

- **Async surface.** Submitters get a `Task` and may await. CLI, HTTP, AI agents, desktop UI all use the same shape.
- **Serial execution per Document.** The engine applies one command at a time. A second submission queues behind the first. This is V1's concurrency model — period.
- Serial execution removes an entire class of races (interleaved kernel calls, partial event interleaving, conflicting transforms) at the cost of throughput. V1 is not throughput-bound; it is correctness-bound.

### 3. Long-running commands report progress on the event stream

- Long-running commands (boolean of large meshes, future imports) emit `command.progress` events while executing, with the same `CauseCommandId` as the eventual `command.applied`.
- Progress events carry: `fraction ∈ [0,1]?`, `phase: string?`, `message: string?`. All optional; absence means "still working."
- Progress events flow through the same stream and the same back-pressure rules (ADR 0005). A slow subscriber may miss intermediate progress events but will still receive the final `command.applied` (subject to ring retention).
- Progress is advisory. It is not a guarantee that the command will succeed.

### 4. Cancellation

- Every `Apply` accepts a `CancellationToken`.
- A command handler **may** observe the token. Handlers that don't observe it are non-cancellable; that's a property of the command, not a bug.
- No command declares a `Cancellable` flag. A client that offers a cancel sends the token, and a handler that does not observe
  it finishes its work (changed 2026-11-30, finding E6 (b), see History).
- On cancel: the engine rolls back any in-progress kernel work that hasn't already mutated the Document. Because Document mutation is the *last* step of a successful apply (commit-at-end), cancellation before commit is clean. Cancellation after commit is impossible — once committed, the only path back is a compensating command.

### 5. Back-pressure on submission

- The bus has no bounded inbound queue and no reason `bus.busy`. A submission waits for its turn on the serial execution of
  section 2 (changed 2026-11-30, finding E6 (b), see History).
- This applies symmetrically to all clients. There is no priority lane for the desktop UI in V1.

### 6. Conflicting submissions

- Because execution is serial, "conflicting" reduces to "out of order." Commands that depended on prior state observed by the client may arrive after that state has changed.
- Each command may carry an optional `expectedDocumentVersion` (the `Seq` of the last event the client observed before submitting).
- If `expectedDocumentVersion` is set and does not match the engine's current version at apply time, the command is `Rejected` with reason `version.stale`.
- If unset, the engine applies optimistically. This is fine for fire-and-forget commands (e.g., `CreateBox` at given coords). It is dangerous for stateful edits (e.g., "modify entity X"). Clients are responsible for choosing.

### 7. Idempotency

- Commands carry a `CommandId : Guid`.
- The engine deduplicates within a short window: the results of the last 1,024 `CommandId`s, first in, first out
  (`IdempotencyCache.DefaultCapacity`). A result of each status goes in the window, except `Cancelled` (finding E22), so a
  retry of a rejected command gets the same rejection. A duplicate `CommandId` returns the cached `CommandResult` of the prior
  application without re-executing. An open of a file and a replay apply the entries of a log with no window (finding E100).
  (Changed 2026-12-20, finding E6 (b), see History.)
- This protects against transport retry storms (HTTP/WS reconnects), not against intentional repeats — a client that wants to apply the same logical command twice generates two `CommandId`s.

## Consequences

- The desktop UI's drag/gizmo flow commits a single command on release, not many during the gesture (ADR 0007).
- Importing a large model is a single command that may take seconds; the UI shows progress via the event stream; cancellation works only if the import handler observes the token.
- AI agents can submit a batch by awaiting each command in sequence. Concurrent multi-agent edits to one Document are not supported in V1; they must serialize externally.
- The HTTP API exposes one command at a time per connection. WebSocket multiplexing of in-flight commands is not modeled.

## Non-goals

- Parallel command execution within a Document. Rejected for V1.
- Multi-Document parallelism. Out of scope for V1 (single Document per runtime).
- Distributed transactions across commands.
- Compensating-command auto-generation for cancellation-after-commit. A client sends an `Undo` (ADR-0031).
- Speculative execution / preview-as-command. Previews are client-side state (ADR 0007).
- Priority queues, fairness policies, deadlines.

## Validation rules

1. The Document changes only as the *last* step of a successful apply. Any kernel-side mutation visible before commit is a bug.
2. CI: a "cancel before commit" test confirms a long-running command observing the token leaves the Document untouched.
3. Removed on 2026-11-30 (finding E6 (b)): the bus has no bounded queue, so no test of an overflow exists.
4. CI: a "stale version" test confirms a command with a mismatched `expectedDocumentVersion` is rejected.
5. CI: an "idempotency" test submits the same `CommandId` twice and asserts one application + cached result on the second call.
6. Removed on 2026-11-30 (finding E6 (b)): no command type declares a `Cancellable` flag.

## Open challenges

- **Undo and redo** are closed by ADR-0031. An undo appends the command `Undo` to the log, and the bus reverses the recorded body changes of the last step. Nothing cuts the log, and no command type needs an inverse.
- **Long-running commands holding the serial slot** stall every other client. If this hurts UX in practice, the answer is *not* parallelism — it is breaking the long command into smaller steps. Architectural pressure points the right direction.
- **Back-pressure.** With no bounded queue, one noisy client can make the submissions of each other client wait. Mitigation if
  observed: a bounded queue with `bus.busy`, or quotas for each client; deferred until needed.

## History

- 2026-10-28 · TASK-0093 · ADR-0031 closes the open challenge of undo: an undo appends a command, and nothing
  cuts the log.
- 2026-11-30 · TASK-0506 · Finding E6 (b) of the codebase review of 2026-09-23 (register entry R-0027): sections 4 and 5
  promised a `Cancellable` flag on each command and a bounded queue of 64 with the reason `bus.busy`, and the code never had
  them. The owner answered "Change the ADR": a submission waits for its turn, and a handler that does not observe the token
  finishes. One person and one agent use the bus, and no client reads a flag. Section 4, section 5, the open challenge of
  back-pressure and validation rules 3 and 6 now say so. The code `E-CMD-BUS-BUSY` stays registered and is not raised, as
  `docs/diagnostics.md` says. The part of E6 (b) on the cache of the results of section 7 was not
  checked in this task. Finding E17 of the codebase review of 2026-09-30 (register entry R-0028): an exception of a handler,
  other than a cancellation of the caller, leaves the bus. The owner answered "Accept, keep it loud": a crash is a defect to
  correct, and the commit is the last step, so the Document stays correct. Section 1 now says so.
- 2026-12-20 · TASK-0613 · The last part of finding E6 (b) (register entry R-0027): section 7 said "most recent 1024 applied
  command IDs". The code of `IdempotencyCache` and `CommandBus` keeps the results of each status except `Cancelled`, first in,
  first out, and an open and a replay use no window; `CommandBusIdempotencyTests` holds the cached rejection. Section 7 now
  says so. No decision changes.
