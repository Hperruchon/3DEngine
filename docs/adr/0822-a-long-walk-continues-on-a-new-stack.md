---
id: 0822
title: A long walk over the steps of a body continues on a new stack
status: Accepted
topic: Geometry
date: 2026-12-26
supersedes: []
superseded-by: []
amends: [0811]
amended-by: []
enforced-by: Design.Tests/Features/LongChainTests.cs
notes: Task P0.521, TASK-1653. It closes R-0106.
---

# ADR-0822 — A long walk over the steps of a body continues on a new stack

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Each step of a body asks the step before it for its answer, so a walk calls itself one time for each step. 1500 moves of one box filled the stack, and .NET stopped the program. ADR-0811 refuses a new thread in the log path, because parallel sums can change the bytes.

## Decision

1. `DeepWalk` continues a walk on the stack of a new thread after each 32 steps. The caller waits at once, so one thread works at a time. No sum and no order can change.
2. The list of `DeterminismCallGateTests` names `DeepWalk.cs` for the type `Thread` only. It starts no other work.
3. No caller holds a lock that a step of the walk takes. A lock of .NET belongs to one thread, and the walk would then wait without end.

## Alternatives considered

- **A list in place of the calls.** Refused: each kind of step then needs a second form of its calculation, and an answer can change.
- **A limit on the number of steps.** Refused: the design is good, and the app would refuse it.
- **One thread with a very large stack.** Refused: a longer chain fills it too.

## Consequences

Good: a chain has no fixed limit, and each step keeps its code.

Bad: a very long chain has one waiting thread for each 32 steps. Item 3 is a rule in text only.

## History

- 2026-12-26 · TASK-1653 · Written during the run (ADR-0289). The agent that merges the task accepts it.
