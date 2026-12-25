---
id: 1228
title: CheckMaking gives the surfaces in the air of each printed part
status: Done
phase: B7.10
opened: 2026-12-26
depends-on: [1224]
governed-by: [0206, 0288, 0289, 0299, 0604, 0613, 0614, 0615]
writes:
  create:
    - Design.Tests/Making/SurfacesInAirTests.cs
    - tasks/TASK-1228-the-surfaces-in-the-air-of-a-part.md
  modify:
    - Design.Core/Queries/CheckMakingQuery.cs
    - Design.Core/Queries/PartChecks.cs
    - Design.Making/SurfaceInAir.cs
    - Design.Tests/Making/MadeGapTests.cs
    - Design.Tests/Making/PlateAndWallTests.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Making/Cases/**
    - testdata/**
---

# TASK-1228 — CheckMaking gives the surfaces in the air of each printed part

## Context

The row B7.10 of `docs/design/order.md`. The rule of a surface in the air exists since B7.2, and only a gap used it.

## Goal

An agent sees which faces of a printed part hang in the air, and how large they are. It is information, never a refusal.

## Scope (in)

- `inAir` in each line of `parts`: the area in mm2 and the reference of each face.
- The cause of a `CheckMaking` that did not finish with two large tori, and its line in `docs/limits.md`.

## Scope (out)

- The marks in the view: no file of the window is in this row. B7.7 can use the references of the faces.
- The limit of the exact overlap test (ADR-0206): a change can change the word of a gap.

## Acceptance criteria

- [x] The three areas of M7-16 are 200, 428.56 and 431.36 mm2.
- [x] A surface at 45 degrees does not hang, for each turn of the part.
- [x] The words of `CheckMaking` are the same with a surface in the air and with none.
- [x] Three planted faults in the area each make a test fail.

## Progress

- 2026-12-26: the code, the tests and the documents exist.

## Outcome

Status: Done · the commit that closes this task · v0.729

## Method
Mechanical: the documents.
Judgement:  the area is absent, and not 0, when the direction down, the layers or the shape is not known.
Weakest:    a round face has the area of its drawn facets, so its area is near the true one and not equal to it.
Self-review: the diff was read again. The area has a margin for the rounding of a turned part; the test of a gap has none, because it decides a word.
