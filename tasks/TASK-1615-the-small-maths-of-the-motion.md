---
id: 1615
title: The motion of linked parts has its small maths
status: Done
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
- 2026-12-25: the task is done.

## Outcome
Status: Done · commits dfca6c33, 7bd2fbed, 25ce2953 and the commit that closes this task · v0.667

## Method
Mechanical: the operations, the factor, the lists, the roadmap, the ledger.
Judgement:  the refusal of the solver. The sheet gives none. The estimate is size x 2^-52 x the sum of A_ii (A^-1)_ii, and its limit is 1e-4, ten times
below the 0.1 % that S2.7 permits on an effort. Against exact numbers, the error was at most 0.57 of the estimate, in 2,040 machines and 36,455 matrices.
The scripts of this measure are not in the repository. The sheet says "Do not hide" the factor: `Solve` gives A^-1 times any column, and this is what
the ground needs.
Weakest:    the estimate is measured and not proved. A number that is very small beside the others can have a larger error of its own: 11 % in one machine,
beside a number 100 million times larger. `The_Error_Of_One_Joint_Counts_In_The_Next_Ones` holds the estimate. The move of an inertia to another centre
is not here: S2.2 makes it with its first use.
Self-review: a fresh agent reviewed the diff, compared the solver with exact numbers, and calculated the turned box of MOT-15 and the two bars of MOT-16
again by its own method: its numbers agree. It found 1 high, 2 medium and 5 low findings. The high one: a limit on each number of D alone accepted a machine
with an error of 1.2 %. Its second look, at the correction only, tried to break the estimate and did not succeed. It found 4 low findings in the tests
and in the comments. All are corrected, except one low one that stays by choice: a matrix with two different halves is an error of the caller, and the
comment says how to avoid it. The planted fault that no test sees is a number of D equal to 0 that passes the first test: the estimate refuses it.
