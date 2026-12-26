---
id: 0846
title: The marks of the floor in the window come from a query
status: Accepted
topic: Clients, queries
date: 2026-12-26
supersedes: []
superseded-by: []
amends: []
amended-by: []
enforced-by: Design.Tests/Queries/StanceMarksTests.cs
notes: Row S7.13, TASK-1688.
---

# ADR-0846 — The marks of the floor in the window come from a query

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The window shows where the machine touches the floor, the outline of its feet and the point below its mass centre. `CheckStance` gives the word, the margin and the reasons, but no point.
A client keeps no rule of the design. The shape of the answers in `Design.Contracts` does not change without the owner.

## Decision

1. A new query, `GetStanceMarks`, gives the points that touch, the outline, the point below the mass centre, and the lowest height of the parts. It uses the same calculation as `CheckStance`.
2. It gives no word. The word comes from `CheckStance` only.
3. The window turns a slope in degrees into the direction of the floor. The command records the direction (determinism rule 2).

## Alternatives considered

- **More fields in the answer of `CheckStance`.** Refused: each agent that asks for the word would read a list of points.
- **The window calculates the points from its triangles.** Refused: a second calculation can disagree with the word.

## Consequences

Good: the marks and the word cannot disagree. An agent can ask for the marks also.
Bad: the window asks two queries after each change.

## History

- 2026-12-26 · TASK-1688 · Written.
