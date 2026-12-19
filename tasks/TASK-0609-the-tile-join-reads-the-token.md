---
id: 0609
title: The join of the tiles reads the token of its query
status: Done
phase: P0.242
opened: 2026-12-19
depends-on: [0608]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0057, 0060, 0076, 0089, 0112, 0182, 0188, 0191, 0192, 0194, 0195, 0196, 0198, 0200, 0206, 0210, 0215, 0225, 0231, 0237, 0239, 0250, 0252, 0253, 0254, 0264]
writes:
  create:
    - tasks/TASK-0609-the-tile-join-reads-the-token.md
  modify:
    - tasks/TASK-0609-the-tile-join-reads-the-token.md
    - tasks/TASK-0608-the-tile-join-reads-two-turns.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - Engine.Kernel/KernelSolid.cs
    - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
    - Engine.Core/Queries/CheckPosesQueryHandler.cs
    - Engine.Core/Queries/CheckPrintMeasuresQueryHandler.cs
    - Engine.Core/Queries/CheckTravelQueryHandler.cs
    - Engine.Tests/Queries/JoinedTilesTurnTests.cs
  forbid:
    - Engine.Contracts/**
    - 3DEngine.App/**
---

# TASK-0609 — The join of the tiles reads the token of its query

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E268 (medium) of the codebase review of 2026-12-06. TASK-0608 made the join faster. The other part of the correction:
"Count the join in the work, or give it the token". The join read no token, so a cancelled check waited for the join.

## Goal

A cancelled check ends in the join of the tiles too.

## Scope (in)

1. `KernelSolid.JoinedTiles` takes an optional token and reads it at each step of its walk.
2. `CheckInterference`, `CheckPoses`, `CheckPrintMeasures` and `CheckTravel` give it their token.
3. A test.

## Scope (out)

- A count of the join in the work of ADR-0206 item 3: the token is the shorter of the two corrections.

## Acceptance criteria

- [x] A cancelled token ends the join with `OperationCanceledException`, and with no token the join gives its polygons.
- [x] With the read of the token removed, the test fails.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.593

## Method

Mechanical: the test cancels the token before the join.
Judgement:  the token, not a count; a count changes the bound of work of ADR-0206, which the owner chose.
Weakest:    no test cancels a query during its join; the four callers pass their token, which the compiler does not force.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-19: opened after P0.241 for the rest of finding E268. The change, the test, one injection and ledger entry v0.593.
  Records the green run of TASK-0608. Closed at v0.593.
- 2026-12-19: run 50514341730 of the branch (`97897b40`) passed on each job at attempt 1. Entry v0.594 records it, and run
  50515212909 of the merge `cf230ae8` on `main`.
