---
id: 0694
title: Groove, hole, grid and copies left out in a repeat
status: Active
phase: B6.5
opened: 2026-12-26
depends-on: [0689]
governed-by: [0245, 0316, 0606, 0824]
writes:
  create:
    - Client.App/RepeatCopies.cs
    - Design.Tests/Repeat/GrooveHoleGridTests.cs
    - docs/adr/0316-grooves-holes-and-grids-of-a-repeat.md
    - tasks/TASK-0694-groove-hole-grid-copies-left-out.md
  modify:
    - Client.App.Tests/RepeatToolTests.cs
    - Client.App/RepeatArm.cs
    - Client.App/RepeatPlan.cs
    - Client.App/Texts/**
    - Client.App/Window/RepeatTool.cs
    - Client.App/WindowDispatch.Repeat.cs
    - Design.Core/Commands/**
    - Design.Core/ShapeSteps/**
    - Design.Kernel/RepeatLayout.cs
    - Design.Tests/Repeat/RepeatShapeTests.cs
    - Design.Tests/Repeat/SetRepeatTests.cs
    - docs/**
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  delete: []
  forbid:
    - Design.Tests/Repeat/Cases/**
---

# TASK-0694: Groove, hole, grid and copies left out in a repeat

## Acceptance criteria

- REP-9 (M6-9): a groove that leaves less than the limit gives the wall in millimetres.
- REP-17 (M6-17): a chosen copy is left out, and the count is correct.
- REP-23: a grid of 13 by 4 with two copies left out has 50 holes.
- The card makes a groove, a hole and a grid, and a tap takes one copy out.

## Outcome

Status: Done · the commit that closes this task · v0.819

## Method

- The window runs the same commands as the agent. The words of the wall come from the query of the walls.

- Another agent reviewed the range one time: no false "good". Its five findings are corrected, and it accepted ADR-0316.

Self-review: the author read the diff. The full window tests found plain spaces in twelve new French texts: corrected.
