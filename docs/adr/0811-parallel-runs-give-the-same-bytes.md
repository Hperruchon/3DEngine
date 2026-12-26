---
id: 0811
title: Parallel runs give the same bytes
status: Amended
topic: Calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: [0822]
enforced-by: Design.Tests/Governance/DeterminismCallGateTests.cs
notes: Row S7.10, TASK-1646. The plan of the owner asks for this rule (docs/design/sheets/sol-chocs-marche.md, section 11).
---

# ADR-0811 — Parallel runs give the same bytes

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

60 runs of one motion are too slow on one processor. A sum in the order in which the threads end is not the same in two runs, because `+` rounds. The determinism rules did not speak about threads.

## Decision

1. Parallel runs are permitted. Each run is serial. Its result is stored by its run number, and no sum depends on the order in which the runs end.
2. `ParallelRuns.Of` is the place for this. The random numbers of all the runs come from one row, before the first run.
3. `DeterminismCallGateTests` refuses each other start of parallel work in the log path. Its list names five other files, each with its reason:
   `Solid/Front.cs` (its sums have one order, and its tests compare the bits), `CalculationRunner.cs` and `Proposals.Preview.cs` (they move one whole calculation to another thread), and `AssetStore.cs`
   (it waits before it writes a file again), and `DeepWalk.cs` (a new stack for a long walk, and the caller waits: ADR-0822).
4. The number of threads is an input that changes only the time.

## Alternatives considered

- **One thread only.** Refused: the 60 runs of a motion take minutes.
- **A gate that searches for sums in parallel loops.** Refused: a sum has many forms. A short list of files is simple to read.

## Consequences

Good: a new parallel loop fails the build until somebody writes its reason here.

Bad: the gate reads the names of the parallel tools of .NET. It does not read a new name.

## History

- 2026-12-26 · TASK-1646 · Accepted: the plan that the owner accepted has this rule.
- 2026-12-26 · TASK-1653 · Amended by ADR-0822: item 3 names `DeepWalk.cs`.
