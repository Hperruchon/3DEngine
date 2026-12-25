---
id: 1615
title: The motion of linked parts has its small maths
status: Active
phase: S2.1
opened: 2026-12-25
depends-on: [1610, 1612, 1614]
governed-by: [0275, 0289, 0290, 0291, 0292, 0801]
writes:
  create:
    - tasks/TASK-1615-the-small-maths-of-the-motion.md
    - Design.Mechanics/SymmetricSolver.cs
    - Design.Tests/Mechanics/SmallMathsTests.cs
  modify:
    - Design.Mechanics/Vectors.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/Determinism/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1615 — The motion of linked parts has its small maths

## Context

The row S2.1 of `docs/design/order.md`. The row S2.2 waits for it. S1.1 made a vector, a symmetric matrix and a turn with no operation.

## Goal

`Design.Mechanics` turns vectors and inertias, and it solves the equations of the joints, with the same bits on each platform.

## Scope (in)

- The operations that S2.2 to S2.4 name (`docs/design/sheets/pieces-reliees.md`, sections 3.2 to 3.7) on the three forms that exist: sum, product,
  length, direction, turn about an axis, two turns as one, the opposite turn, an inertia turned into the world.
- The factor L D LT of a symmetric matrix of any size, and its solve.
- One fixed hash of the results in a unit test.

## Scope (out)

- The move of an inertia to another centre: S2.2, with its first use.
- The tree, the needed effort and the mass matrix: S2.3. The step: S2.4.
- The probe `Design.Core/Determinism/CrossPlatformProbe.cs`: S3.12 changes it, and the phone runs then.

## Acceptance criteria

- [x] Known numbers and a second formula judge each operation, and the turned box of MOT-15 has its side term with its sign.
- [x] The solver gives the exact answer of a known system, and the answers of systems of 1 to 30 joints.
- [x] A matrix whose rounding can move the answer by more than 1e-4, and a number that is not finite, give no answer.
- [x] One fixed hash holds the bits.
- [x] Each planted error makes a test fail.

## Progress

- 2026-12-25: the operations, the solver and their tests exist. Left: the planted errors, the review, the lists, the checks.
- 2026-12-25: the findings of the review are corrected. The solver now estimates the error of the whole answer, a turn that does not have the length 1
  is refused, and the test reads MOT-15. Of 49 planted faults, 48 made a test fail. The other one changes no result. Left: the second look at this
  correction, the lists, the checks.
- 2026-12-25: the second look accepts the estimate and found four low findings. They are corrected. Of 54 planted faults, 53 made a test fail.
