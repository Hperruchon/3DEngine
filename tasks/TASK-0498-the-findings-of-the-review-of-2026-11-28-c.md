---
id: 0498
title: The medium and low findings of the third codebase review of 2026-11-28
status: Ready
phase: P0.203
opened: 2026-11-28
depends-on: [0495]
governed-by: []
writes:
  create:
    - tasks/TASK-0498-the-findings-of-the-review-of-2026-11-28-c.md
  modify:
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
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

- [ ] Each finding of the scope has a test that fails with the old code, or a reason in the ledger.
- [ ] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Ready · no commit yet

## Method

Mechanical: the probes of the review.
Judgement:  the correction of each finding.
Weakest:    not started.

## Progress

- 2026-11-28: opened by TASK-0495, the third codebase review of 2026-11-28.
