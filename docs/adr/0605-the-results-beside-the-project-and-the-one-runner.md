---
id: 0605
title: The results are beside the project, and one runner has the long calculations
status: Accepted
topic: Calculation, persistence
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0205']
amended-by: []
affects:
  - Design.Core/Analysis/**
  - Design.Core/DocumentSession.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Mechanics/MotionInputs.cs
  - Design.Core/Persistence/CalculationResult.cs
  - Design.Core/Queries/CheckMotionQueryHandler.cs
  - Design.Core/Persistence/ResultStore.cs
  - Design.Api.Http/AgentFork.cs
  - Design.Api.Http/DesignSurface.cs
  - Design.Api.Http/Endpoints/RunsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Client.Android/PhoneHost.cs
  - Client.App/PhoneFiles.cs
  - Design.Tests/Analysis/*.cs
enforced-by: Design.Tests/Analysis/CalculationRunnerTests.cs
notes: Row B2.2, TASK-1206. ResultStoreTests holds items 2 to 5, PhoneFilesTests item 6 and RunsEndpointTests item 8. No change of Design.Contracts and of the project file.
---

# ADR-0605 — The results are beside the project, and one runner has the long calculations

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A calculation of a motion or of a strength takes from one second to some minutes. The person must see its progress, stop it, and find its answer
after an open. An answer must say when the design changed after it. A result must not enter the log (`docs/limits.md`, "The rules of
construction"). The plan has six blocks that need this, and it wants one runner and one store (`docs/design/registry.md`, section 7).

## Decision

1. **The long form of a query.** A query handler that also implements `ICalculationHandler` has a long form. Its method `Begin` runs in the serial
   section, as the first part of ADR-0276. It copies what the calculation needs, and it gives a plan: the inputs, the name of the file, and
   the work. The work reads only that copy. So no command waits, and the answer is for the design of the moment of the start.
2. **The key.** `CalculationInputs` makes the SHA-256 of each number that the calculation reads, of the name of the query and of the number of
   the method. A handler gives only what the calculation reads, and the count of each list before its values. So a new name keeps the key, and a new size changes it. An Undo gives the
   first key again. A missing value is not 0. A result whose key is not the key of the design of now is out of date (`stale`, "périmé"). A design
   that cannot answer the question any more makes it out of date too.
3. **The result.** `CalculationResult` has the members of the register: `format`, `query`, `method`, `app`, `inputs`, `date`, `verdict`, `lines`,
   `notCounted`, `selfChecks`, `pointsPerSecond` and `curves`. A calculation cannot give the word of the whole. The word comes from the worst line,
   and a self check that fails gives `not-verified`. A partial answer always has the word `not-verified`, also for a client that calls the class. A number that is not finite is a fault of the
   calculation.
4. **The store.** `ResultStore` keeps each result as one JSON file in the folder `<project file name>-results`, for example `box.3de-results`. A
   write goes to a temporary file, then to the disk, and then takes the name. So a cut in the middle of a write leaves the old file. A file that is
   not whole, or that has another format, is no result. A save to a new name takes the results with the project, and it leaves such a file.
5. **What has a file.** The plan gives the name of its file, or none. The last result replaces the one before it. If a file is not possible, the
   result stays in the session, and the run says why. A file has 64 MiB at most, so a larger result also stays in the session and the old file
   stays. "Save as..." tries again.
6. **The phone (amends ADR-0205 item 4).** A working file leaves the phone when its origin holds it completely. So the results of a document with an
   origin are in another private folder, `results`, under the SHA-256 of the content address. "Save as..." to another address copies them.
   The results of a document with no origin are beside its working file, and they stay with it.
7. **The runner.** `CalculationRunner` runs one calculation at a time, on its own thread, in the order of the starts. At most 16 wait, and the last
   32 that ended can be read. A run is `waiting`, `running`, `done`, `stopped` or `failed`. After a stop, the kept result does not change, also if the
   calculation gives a late answer. A stop that comes while the store writes a complete answer is too late, and the run is `done`. A calculation must see a stop in 0.5 s: each report of its progress ends it. A fault gives
   `E-RUN-FAILED` and no answer. `DocumentSession` holds the runner and the store, so the desktop and the phone have the same ones. The end of
   the session stops each run, and no file changes after it.
8. **HTTP.** `POST /runs` takes `query`, `schemaVersion` and `parameters`, and gives the run with its `id`. `GET /runs/{id}` gives the state, the
   percent, `partial`, `result`, `stale` and `saved`. `DELETE /runs/{id}` stops it. A result has the members of its file. The routes are
   on the surface of ADR-0019, on 127.0.0.1 only. On the desktop a run of an agent reads its fork while one is open, as `POST /queries`
   does (ADR-0223), and no file keeps this result. No route lists the runs of others. A start that is not
   possible gives 400 for a wrong body or a query with no long form, 409 for a refusal of the calculation or for 16 that wait, and 500 for a fault.
   An identifier that no run has gives 404.

`CheckMotion` is the first query with a long form (ADR-0815). Its plan can give the code that starts `NotSaved`.

## Alternatives considered

- **The version of the Document as the key.** Each new name then makes each result out of date, and an Undo does not bring it back.
- **The key from the whole Document.** The same fault, and a change of another part of the design also makes the result out of date.
- **The start of the copy when the run leaves the queue.** The answer is then for a design that the person did not ask about.
- **The results in the project file.** A result is not a step of the design, and an old answer then goes to each person who gets the file.
- **Several calculations at the same time.** The phone has no memory for it, and the runs are then slower for the person who waits.

## Consequences

**Good:** each later calculation gets the progress, the stop, the file and "périmé" with one method.

**Bad:** a handler that forgets an input gives a result that is not marked out of date. The row of each calculation must prove its key with one
changed value of each kind. A person who copies only the project file does not copy its results. A result of the phone stays there when the
person deletes the document, until the person removes the app or its data. A folder of results that stays after its project goes to the next project
with the same name, and its results are then out of date. The file has no check of its bytes, so a changed digit is not found. The person and the
agent have one queue, so an agent that starts many runs makes the person wait; the row B16.15 gives the runs of the connector their rule. Each look
at an ended run makes the copy of item 1 again, for its key only. The last 32 results stay in the memory. The first real calculation must
measure the two. A "Save as..." writes each result again while the commands wait, and an ended run does not say that this save wrote its file.

## History

- 2026-12-25 · TASK-1206 · Written.
- 2026-12-25 · TASK-0665 · Item 6: the start does not empty the folder of the working files any more (ADR-0205 item 4).
- 2026-12-26 · TASK-1631 · No decision changes. The affects field names the key of the motion.
- 2026-12-26 · TASK-1640 · No decision changes. The first query with a long form exists, and `GET /runs/{id}` gives the word of its answer.
- 2026-12-26 · TASK-0823 · No decision changes. `GET /runs/{id}?against={other}` also gives what changed between two runs (ADR-0408).
