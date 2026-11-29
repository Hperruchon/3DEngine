---
id: 0498
title: The medium and low findings of the third codebase review of 2026-11-28
status: Done
phase: P0.203
opened: 2026-11-28
depends-on: [0495]
governed-by: ['0004', '0015', '0016', '0018', '0028', '0033', '0037', '0048', '0060', '0188', '0190', '0191', '0195', '0196', '0197']
writes:
  create:
    - tasks/TASK-0498-the-findings-of-the-review-of-2026-11-28-c.md
  modify:
    - tasks/TASK-0498-the-findings-of-the-review-of-2026-11-28-c.md
    - Engine.Core/Export/StlExport.cs
    - Engine.Core/DocumentSession.cs
    - Engine.Core/Queries/CheckTravelQueryHandler.cs
    - Engine.Tests/Export/PrintExportTests.cs
    - Engine.Tests/History/GroupHistoryTests.cs
    - Engine.Tests/Queries/CheckSlideTests.cs
    - Engine.Tests/Queries/CheckTravelTests.cs
    - docs/adr/0195-the-travel-of-a-pivot.md
    - docs/adr/0196-the-exact-sweep-of-a-slider.md
    - docs/adr/0197-the-role-of-a-body-and-the-print-export.md
    - docs/diagnostics.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
---

# TASK-0498 — The medium and low findings of the third codebase review of 2026-11-28

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The third codebase review of 2026-11-28 (`docs/reviews/2026-11-28-c-codebase-review.md`) found two medium and four low findings,
and kept T207 open. By the order of the review they come after the next product phase.

## Goal

Each finding of the list below is corrected with a test, or recorded with its reason.

## Scope (in)

1. E256: `MeshFault` refuses a float that is not finite with `E-EXPORT-RANGE`, so the other parts are written; a test of `Part`
   and of `Print`.
2. E257: the slider of `CheckTravel` takes a touch at the lower limit as a contact at the lower limit; a History line of ADR-0196
   and the probe of the review as a test.
3. E258: the reversal of a group after a refused command sets the two keys on a throw; the test of E255 with a refused command.
4. E259: the rest of the travel of a pivot is decided in exact numbers; the probe of the review as a test.
5. E260: the print export refuses the reserved names of Windows and holds the names of the identifiers in its set of names.
6. T208: a travel across a half turn, and the role through `Rotate`, `Union` and `Intersect`.
7. T207: the hosts of the tests set no time limit of the subscribe frame, or a reason in the ledger.
8. Q1: the answer of the owner, in a History line of ADR-0197.

The write set grows when the task starts.

## Scope (out)

- Each other open finding.

## Acceptance criteria

- [x] Each finding of the scope has a test that fails with the old code, or a reason in the ledger.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · commit (the merge of the branch p0203-review-findings) · v0.480

## Method

Mechanical: the probes of the review, as tests; three injections of the old code of each source file.
Judgement:  the correction of each finding, and the reason for T207.
Weakest:    T207 is not corrected; no test has a write of the command line that fails part of the way, or a mesh that is
            inside out; the behaviour of Windows 10 for a reserved name is not verified.

## Progress

- 2026-11-28: opened by TASK-0495, the third codebase review of 2026-11-28.
- 2026-11-29: E256, E257, E258, E259 and E260 corrected, each with a test that fails with the old code; T208 in part; T207 stays
  open; Q1 A by the standing order of 2026-11-28, in a History line of ADR-0197. Ledger v0.480.
- 2026-11-29: merge of main after K23 (v0.479); the list "Shipped" of the roadmap had no line for K23, and now has one.
- 2026-11-29: run 46202517759 of `69de9796` passed on each job. Closed at v0.480.
