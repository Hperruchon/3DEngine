---
id: 0833
title: CheckWireMotion says if a wire is long enough, bends enough and stays free during the whole travel of a joint
status: Done
phase: S6.3
opened: 2026-12-26
depends-on: [1670]
governed-by: [0289, 0290, 0414, 0614, 0813, 0824, 0834]
writes:
  create:
    - tasks/TASK-0833-a-wire-through-a-joint.md
    - docs/adr/0414-the-wire-through-a-joint.md
    - Design.Core/Queries/CheckWireMotionQuery.cs
    - Design.Core/Queries/CheckWireMotionQueryHandler.cs
    - Design.Core/Wiring/WireMotion.cs
    - Design.Core/Wiring/WireSection.cs
    - Design.Electric/MovingWire.cs
    - Design.Electric/WireArcs.cs
    - Design.Tests/Electric/MovingWireTests.cs
    - Design.Tests/Wiring/WireMotionTests.cs
    - Design.Values/PlaneAngle.cs
  modify:
    - tasks/TASK-0833-a-wire-through-a-joint.md
    - Design.Core/Commands/WirePathResults.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/Queries/MeasureCurve.cs
    - Design.Core/Wiring/WireClearance.cs
    - Design.Tests/Queries/BodyWithAFaultTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Electric/Cases/**
---

# TASK-0833 — A wire through a joint

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

A person knows if a wire between two parts of a joint is too short, bends too much or can touch a part, during the whole travel (row S6.3; sheet `electronique`, 4.15).

## Scope (out)

- The window: S6.4. A wire that passes several joints between two clamps. The line of the wire at one pose.

## Acceptance criteria

- [x] ELE-37 and ELE-39: a wire that is too short is refused, with the angle and the missing length.
- [x] ELE-38: a wire that can touch a body is not good, with the body and the range of the angles.
- [x] ELE-40: the word on the bend agrees with the natural shape of the wire in each layout.

## Progress

- 2026-12-26: The query, its calculation blocks and its tests exist.
- 2026-12-26: The two findings of the review are corrected.
- 2026-12-26: `main` at v0.832 is taken. Six lists had a conflict: both sides stay, and the count of queries is 66.
- 2026-12-26: The full quick check passes on the merged content, on Windows. The count of `Design.Tests` has 35 more tests.

## Outcome

Status: Done · the commit that closes this task · v0.833

## Method

- Mechanical: random joints, clamps and walls. 721 poses of each one are compared with the word.
- Judgement: which word a missing free length gives (ADR-0414).
- Weakest: the rule of the bend is a rule in one plane, and it is careful.
- Planted faults: two, the turn of the held clamp and the direction of the clamp that turns. The second one passed at first, so the scene "clamp turned back" is new. A test fails now for each.

Self-review: the author read the diff. Another agent reviewed it: no false "good". It found a joint with equal stops that counted as a full turn, and a very large length that stopped the query. Both are corrected, with a test case.
