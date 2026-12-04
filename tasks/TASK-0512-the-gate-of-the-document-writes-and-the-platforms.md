---
id: 0512
title: A gate keeps each write of the Document in the CommandBus, and the charter names the four platforms that the pipeline and the phone prove
status: Done
phase: P0.211
opened: 2026-12-04
depends-on: [0511]
governed-by: [0008, 0013, 0016, 0055, 0118, 0126, 0207]
writes:
  create:
    - tasks/TASK-0512-the-gate-of-the-document-writes-and-the-platforms.md
    - docs/adr/0208-the-four-supported-platforms-of-a-replay.md
    - Engine.Tests/Hosting/DocumentWriteGateTests.cs
    - Engine.Tests/Governance/SupportedPlatformsGateTests.cs
  modify:
    - tasks/TASK-0512-the-gate-of-the-document-writes-and-the-platforms.md
    - Engine.Tests/Governance/WriteSetJudgeTests.cs
    - eng/write-set-check/Judge.cs
    - eng/test-floor.txt
    - Engine.Contracts/Handlers/IQueryHandler.cs
    - CLAUDE.md
    - docs/CHARTER.md
    - docs/adr/0004-engine-runtime-is-authority.md
    - docs/adr/0008-command-query-event-triad.md
    - docs/adr/0035-sketch-solver.md
    - docs/adr/0040-extrude-of-curves.md
    - docs/adr/0061-android-platform.md
    - docs/adr/README.md
    - docs/templates.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Core/**
    - Engine.Kernel/**
    - 3DEngine/**
    - 3DEngine.App/**
    - 3DEngine.Android/**
    - .github/workflows/**
---

# TASK-0512 — A gate keeps each write of the Document in the CommandBus, and the charter names the four platforms that the pipeline and the phone prove

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The council of 2026-12-04 (`docs/proposals/2026-12-04-architecture-council.md`) found two high findings. By
`docs/templates.md`, section 7, they go into a task before the next product phase. On 2026-12-04 the owner answered "C1 A,
C2 A".

- **C1.** ADR-0008, validation rule 5, asks for a check that a query handler does not use a mutating API. No check existed.
  `Engine.Contracts` gives `Engine.Core` its internals, so each file of `Engine.Core` can call a write method of the Document.
  No test kept the write methods `internal`. Option A: a gate, a reflection test and a behaviour test.
- **C2.** Anti-objective 16 named seven platforms. The pipeline builds four and hashes three, and the emulator. No job hashes
  android-arm64, the ABI of the phone. Option A: narrow the charter to the built and hashed platforms, and name the phone as
  a manual proof with a date.

## Goal

A gate fails when a file other than `Engine.Core/CommandBus.cs` writes the Document or when a query changes it, and a gate
fails when the charter and the pipeline disagree about the supported platforms.

## Scope (in)

- `DocumentWriteGateTests`: the scan, the reflection tests and the run of each query of the catalog.
- `SupportedPlatformsGateTests`, ADR-0208 (which amends ADR-0061 item 1), the charter words of objective 8 and anti-objective
  16, the line of `CLAUDE.md`, and R-0090 for the proof of the phone.
- `eng/compare-determinism.js` and `eng/android/smoke-emulator.sh` become gate files of the write-set check.
- The false statements of ADR-0035 item 9 and ADR-0040 item 3 ("on x64 and arm64").

## Scope (out)

- The caches of the backend, the second half of ADR-0008 rule 5: no gate reads them.
- A change of `.github/workflows/ci.yml`. A missing hash of the emulator already fails the run (ADR-0208 item 6).
- The optional parameters of each query, in the behaviour test.

## Acceptance criteria

- [x] An injection of a write in a query handler, of a public write method and of a third friend assembly each fails a named
  test of `DocumentWriteGateTests`.
- [x] An injection in the charter, in `CLAUDE.md` and in `eng/compare-determinism.js` each fails
  `SupportedPlatformsGateTests`.
- [x] The two scripts of the proof are gate files, and the two new rows of `WriteSetJudgeTests` failed before the change.
- [x] A review agent that did not write the change reviewed the diff, and the block "Method" of this task has its line
  "Self-review:".

## Outcome

Status: Done · v0.496

## Method

Mechanical: the rows of the gate table; the index of the ADRs; the charter sentences that the owner chose (C2 A).
Judgement:  which members of the Document are writes (each internal or public method, less `HasBody` and `HasSketch`);
            the scene and the parameters of the behaviour test; that ADR-0208 amends ADR-0061 item 1; that the
            emulator gate needs no change of the pipeline.
Weakest:    the behaviour test gives each query its required parameters only; no gate holds the caches of the backend;
            the scan matches by name, so it cannot see a write through reflection.
Self-review: a review agent that did not write the change read the diff before the commit. It found that a method group,
            a non-private setter and a change inside a list of a record escaped the gate, that ADR-0208 item 6 and R-0090
            said a failed emulator job gives a warning only, and that ADR-0061 needed the amendment. This task
            corrects each finding, and an injection proves each new check.

## Progress

- 2026-12-04: the owner answered "C1 A, C2 A" in the planning session. The branch starts from `p0210-motion-record`, because
  both tasks change the charter.
- 2026-12-04: the session of the queue merged `main` at v0.495 (P0.212 at v0.494 and P0.210 at v0.495) into this task on
  the branch `p0211-renumber`, with the approval of the owner in that session; this task takes v0.496.
- 2026-12-04: run 47320959756 of `e63e08f5` passed on each job. Closed at v0.496.
