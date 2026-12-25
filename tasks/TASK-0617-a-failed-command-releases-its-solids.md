---
id: 0617
title: A command that does not commit releases each solid that its handler made
status: Done
phase: P0.249
opened: 2026-12-20
depends-on: [0616]
governed-by: [0001, 0004, 0006, 0008, 0012, 0014, 0015, 0018, 0020, 0021, 0028, 0031, 0033, 0036, 0037, 0045, 0083, 0089, 0112, 0153, 0155, 0158, 0179, 0181, 0185, 0187, 0188, 0190, 0191, 0193, 0194, 0197, 0198, 0204, 0220, 0226, 0227, 0228, 0231, 0232, 0235, 0245, 0247, 0248, 0249, 0254, 0255, 0262, 0263, 0265, 0274, 0275, 0277]
writes:
  create:
    - tasks/TASK-0617-a-failed-command-releases-its-solids.md
    - docs/adr/0277-a-failed-command-releases-its-solids.md
    - Design.Core/Geometry/RecordingBackend.cs
    - Design.Tests/Commands/ReleaseOnFailureTests.cs
  modify:
    - tasks/TASK-0617-a-failed-command-releases-its-solids.md
    - tasks/TASK-0616-long-checks-after-the-serial-section.md
    - docs/adr/README.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Design.Contracts/Geometry/IGeometryBackend.cs
    - Design.Core/CommandBus.cs
    - Design.Core/Geometry/InProcessMeshBackend.cs
    - Design.Core/Geometry/NullGeometryBackend.cs
    - Design.Geometry.Manifold/ManifoldGeometryBackend.cs
    - Design.Tests/Commands/BodyNameAndVisibilityTests.cs
    - Design.Tests/Commands/DesignDebtTests.cs
    - Design.Tests/Commands/OperandConsumptionTests.cs
    - Design.Tests/Commands/PrimitiveSizeTests.cs
    - Design.Tests/Commands/UndoRedoTests.cs
    - Design.Tests/CommandBusBackendFailureTests.cs
    - Design.Tests/Export/StlExportTests.cs
    - Design.Tests/Features/RegenerationTests.cs
    - Design.Tests/History/GroupHistoryTests.cs
    - Design.Tests/Http/AgentForkTests.cs
    - Design.Tests/Http/DesignHostStopTests.cs
    - Design.Tests/Http/ProposalPreviewTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Design.Tests/Queries/GetTessellationQueryTests.cs
    - Design.Tests/Sketch/DatumTests.cs
  forbid: []
---

# TASK-0617 — A command that does not commit releases each solid that its handler made

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E21 of the codebase review of 2026-10-04 (R-0033): a handler that makes a solid and then fails leaves the solid in the
backend, and the same command is then refused. The owner chose on 2026-12-20 (answer Q3 A) a release method on
`IGeometryBackend`, with an ADR, and a release by the session of each solid of a handler that fails. The answer approves the
change of the public shape of `Design.Contracts`.

## Goal

After a command that does not commit, the backend holds the solids of the Document only.

## Scope (in)

1. `IGeometryBackend.Release`, and its implementation in the three backends of the engine and in each test backend.
2. `RecordingBackend`, the view of the backend that the bus gives to a handler, and the release in `CommandBus.Apply`.
3. `ReleaseOnFailureTests`, and ADR-0277.

## Scope (out)

- A release of the solids of a body that a later command consumes: the history keeps them for an Undo (ADR-0031).

## Acceptance criteria

- [x] A rejected command and a handler that throws leave no solid in the backend; a command that commits keeps its solid.
- [x] The native backend frees a solid and takes its handle again.
- [x] The view records each interface of the backend with an operation that makes a solid.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes on the
      branch.

## Outcome

Status: Done · v0.601

## Method

Mechanical: `Release` in each backend; the body of `CommandBus.Apply` after the checks, in a `try` with a `finally`.
Judgement:  a view of the backend for each command, not a journal in each backend (ADR-0277, "Alternatives considered"); the
            solids stay from the call of the commit on.
Weakest:    the test of the native backend frees a solid that it made itself; no test runs a native boolean that fails after
            it made its placed operands.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-20: the release, the view, five tests, three injections (the handler given the backend of the bus: both tests of a
  failure failed; one interface out of the list of the view: the test of the list failed; a native release that frees
  nothing: the test of the native backend failed), ADR-0277, entry v0.601. Records the green run of TASK-0616. Closed at
  v0.601.
- 2026-12-20: run 50562359593 of the branch (`01b9019e`) passed at attempt 1; merged to `main` at `4e8d1a3e` (TASK-0618).
