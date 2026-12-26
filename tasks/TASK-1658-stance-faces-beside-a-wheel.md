---
id: 1658
title: The faces beside a given ball or wheel in the check of the stance
status: Done
phase: P0.526
opened: 2026-12-26
depends-on: [1648, 1652]
governed-by: [0614, 0818, 0821, 0824]
writes:
  create:
    - tasks/TASK-1658-stance-faces-beside-a-wheel.md
  modify:
    - Design.Core/Mechanics/RealShape.cs
    - Design.Core/Mechanics/StanceCheck.cs
    - Design.Core/Mechanics/StanceReader.cs
    - Design.Core/Queries/CheckStanceQueryHandler.cs
    - Design.Core/Queries/MeasureCurve.cs
    - Design.Mechanics/Ground/SolidShape.cs
    - Design.Mechanics/Ground/StandPlaces.cs
    - Design.Tests/Mechanics/CheckStanceTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

## Context
`CheckStance` puts a given ball or wheel in the place of the faces of its body. The rest of the body could go into the floor, and the word was "good" (R-0703).

## Goal
The faces beside a given ball or wheel count in `CheckStance`.

## Scope (in)
- The faces that are not inside the ball or the wheel. In the floor or not more than 1 mm over it, or not known: "not verified".
- Higher faces: a machine that rocks onto them does not "fall".

## Scope (out)
- `CheckMotion`: the machine that nobody holds is at most "it depends" there, and its answer names such a body.

## Acceptance criteria
- [x] A body whose faces go into the floor beside its wheel gives "not verified", and the line names it.
- [x] A wheel whose drawing touches the floor inside the wheel keeps its word.

## Progress
- 2026-12-26: with the old rule, a machine on four wheels with one box 20 mm in the floor was "good". The new test shows it.
- 2026-12-26: the review found no false "good" on a real machine. Corrected with a test each: a tread with a hole was always "not verified", and feet with an error could rock onto the faces.
- 2026-12-26: a half ball under a leg has the same correction. It was tried by hand only, because its Subtract takes 4 s. The try found R-0704.

## Outcome

Status: Done · the commit that closes this task · v0.784

## Method
Mechanical: the heights and the diagonals of the test are calculated by hand.
Judgement: the rule of `CheckMotion` (all faces over the floor) refuses each real wheel at rest, so the two queries share the reading of the faces and not the rule.
Weakest: a face with one corner outside the wheel counts with all its corners. The word is then too careful, never too good.
Self-review: the first version refused each wheel that is drawn as it is; an old test found it.
