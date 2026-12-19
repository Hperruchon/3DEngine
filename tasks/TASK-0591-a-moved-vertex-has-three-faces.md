---
id: 0591
title: A vertex that the STEP file moves to the circle is the corner of three faces only
status: Done
phase: P0.225
opened: 2026-12-19
depends-on: [0590]
governed-by: [0004, 0048, 0270, 0271, 0272]
writes:
  create:
    - tasks/TASK-0591-a-moved-vertex-has-three-faces.md
  modify:
    - tasks/TASK-0591-a-moved-vertex-has-three-faces.md
    - tasks/TASK-0590-codebase-review-2026-12-19.md
    - docs/adr/0272-open-bands-in-the-step-file.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Core/Export/StepRings.cs
    - Engine.Tests/Export/StepOpenBandTests.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - 3DEngine.App/**
---

# TASK-0591 — A vertex that the STEP file moves to the circle is the corner of three faces only

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E276 (medium) of the codebase review of 2026-12-19: ADR-0272 moves the end of an arc to the circle, but `Part` does
not check that no fourth face has that vertex as a corner. A line of such a face would start at the moved point and miss its
other end. A medium finding gets a task before the next product row.

## Goal

The STEP file never writes a moved vertex that a fourth face shares.

## Scope (in)

1. The check `StepRings.Corner` in `Part`, before each move (ADR-0272 item 2).

## Scope (out)

- A shape of the engine that has such a corner. The session found none that keeps the four sides of a band.

## Acceptance criteria

- [x] Each moved vertex of a cylinder with a flat is the corner of its band, its arc face and its line face only, and the
      same vertex with one of them left out is the corner of another face (`StepOpenBandTests`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.575

## Method

Mechanical: one more condition before the move.
Judgement:  the test drives `Corner` directly, because no shape of the engine reaches a band with a fourth face at a moved end.
Weakest:    the injection that removes the call of `Corner` from `Part` survives, for the same reason.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after the review of 2026-12-19. The check, one new test, three injections, an amendment of ADR-0272 item 2
  and ledger entry v0.575. Records the green run of TASK-0590. Closed at v0.575.
- 2026-12-19: run 50420637718 of the branch (`e79659e3`) passed on each job at attempt 1, and run 50421697011 of the merge
  `8a35c5c1` on `main`. Entry v0.576 records them.
