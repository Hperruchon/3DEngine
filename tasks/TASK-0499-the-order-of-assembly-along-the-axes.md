---
id: 0499
title: The order of assembly along the six axis directions, CheckAssemblyOrder, with the groups and the rule of a touch
status: Done
phase: K19
opened: 2026-11-29
depends-on: [0491, 0498]
governed-by: [0004, 0013, 0016, 0018, 0019, 0028, 0033, 0037, 0060, 0083, 0089, 0112, 0114, 0153, 0155, 0158, 0166, 0167, 0168, 0169, 0179, 0182, 0188, 0191, 0192, 0193, 0194, 0195, 0196, 0197, 0198, 0200, 0201]
writes:
  create:
    - tasks/TASK-0499-the-order-of-assembly-along-the-axes.md
    - docs/adr/0200-the-order-of-assembly-along-the-axes.md
    - Engine.Core/Queries/CheckAssemblyOrderQuery.cs
    - Engine.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Engine.Core/Queries/ExactSweep.cs
    - Engine.Tests/Queries/CheckAssemblyOrderTests.cs
  modify:
    - tasks/TASK-0499-the-order-of-assembly-along-the-axes.md
    - docs/adr/0200-the-order-of-assembly-along-the-axes.md
    - docs/adr/0196-the-exact-sweep-of-a-slider.md
    - Engine.Core/Queries/CheckTravelQueryHandler.cs
    - Engine.Core/Queries/CheckInterferenceQueryHandler.cs
    - Engine.Core/Hosting/HandlerCatalog.cs
    - Engine.Core/DiagnosticCodes.cs
    - Engine.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
    - docs/adr/README.md
    - docs/diagnostics.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
---

# TASK-0499 — The order of assembly along the six axis directions, CheckAssemblyOrder, with the groups and the rule of a touch

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K19 (ADR-0157 item 14). The coordinating session of 2026-11-29 gave the numbers TASK-0499, ADR-0200 and R-0086, and the
version v0.482 until the merge (P0.203 is v0.480 and R23 v0.481). K19 starts after P0.203, because the order reads the exact sweep
of the slider in `CheckTravelQueryHandler.cs`, which P0.203 changed. The coordinating session asked that a touch at the start stop
a move only when the move goes into the other body, with a test of each case. A query is a part of `Engine.Core`, so
`Engine.Contracts` does not change, and the standing order of 2026-11-28 answers each open choice with the recommended option.

## Goal

One query gives an order in which each part of an assembly leaves along an axis direction, or the parts that block each other,
with an ADR and a test of each rule.

## Scope (in)

1. The query `CheckAssemblyOrder` with `bodyIds` and `groups`, its answer and one new code (ADR-0200 items 1 to 3).
2. The rule of a touch by an exact intersection between two events of the sweep, and the sweep in a shared file (item 4).
3. The limit of the work (item 5).

## Scope (out)

- The screw axes (after P19), a turn or another direction, the window and the phone, and the lamp case of K10b (K24 first).

## Acceptance criteria

- [x] The ADR and the query are in one commit, with a test of each rule.
- [x] No change of `Engine.Contracts`.
- [x] The new code is in `docs/diagnostics.md`.
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass locally.
- [x] Continuous integration passes.

## Outcome

Status: Done · commit (the merge of the branch k19-assembly-order) · v0.482

## Method

Mechanical: the sweep moved with no change; the list of the bodies is the list of `CheckInterference`.
Judgement:  the exact intersection at the middle of each interval between two events, in place of a test of the normals; the
            greedy order.
Weakest:    the claim that the solids keep their contact between two events of the sweep comes from ADR-0196 item 2; a test of a
            curved body with many facets is not in the slice.

## Progress

- 2026-11-29: opened under the standing order of 2026-11-28, after P0.203 on main at 276cb2d1. ADR-0200, `ExactSweep`,
  `CheckAssemblyOrder`, one code, and 4 tests in `Engine.Tests/Queries/CheckAssemblyOrderTests.cs`. Two injections each made a
  test fail: each touch stops a move, and no groups. Ledger v0.482.
- 2026-11-29: the coordinating session gave v0.483, because K13 (TASK-0500) merges after R23 at v0.482. The ledger entry counts
  4 product milestones and 5 entries since the review of v0.478.
- 2026-11-29: the order is K13 at v0.481, K19 at v0.482, then R23. This merge brings K13 into the branch; the ledger entry
  is v0.482 again and counts 3 product milestones and 4 entries since the review of v0.478.
- 2026-11-29: run 46206615057 of `0e95e59e` passed on each job. Closed at v0.482.
