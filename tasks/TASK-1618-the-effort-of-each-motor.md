---
id: 1618
title: Linked parts give the effort of each motor and the force in each joint
status: Done
phase: S2.3
opened: 2026-12-25
depends-on: [1610, 1612, 1615, 1616]
governed-by: [0275, 0289, 0290, 0291, 0292, 0801]
writes:
  create:
    - tasks/TASK-1618-the-effort-of-each-motor.md
    - Design.Mechanics/Motion/LinkedParts.cs
    - Design.Mechanics/Motion/MotorAtJoint.cs
    - Design.Tests/Mechanics/LinkedPartsTests.cs
    - Design.Tests/Mechanics/MassPointJudge.cs
    - Design.Tests/Mechanics/MotionCase.cs
  modify:
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/InertiaTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/sheets/pieces-reliees.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Mechanics/Bars/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1618 — Linked parts give the effort of each motor and the force in each joint

## Context

The row S2.3 of `docs/design/order.md`. The rows S2.4 to S2.6 use it for the motion, the friction and the motor. It is also useful alone: it says which
motor a wanted motion needs.

## Goal

`Design.Mechanics` calculates, from a wanted motion, where each linked part is, the effort of each motor and the force in each joint.

## Scope (in)

- The tree of `docs/design/sheets/pieces-reliees.md`, section 3.2: fixed joint, pivot and slider. Any part can be the held one.
- The needed effort of section 3.5, from the tips to the held part, with the weight and the outside forces (ADR-0801).
- The rotor of a motor and the friction against the speed: the case MOT-25 has them in its peaks.
- The force in each joint, in the one form of a force. A fixed joint has its force too.
- One fixed hash of the results in a unit test.

## Scope (out)

- The mass matrix, the step in time and the springs: S2.4. Friction at rest and stops: S2.5.
- The orders, the ratio, the loss, the words and the shortest time: S2.6.
- The numbers of a project, and the bodies that no joint links: S3.4.
- A free part with six numbers: S7.2. A loop of joints: the sheet keeps it for later.

## Acceptance criteria

- [x] MOT-16, MOT-27, MOT-43 and the two peaks of MOT-25 have each answer, and no planted number.
- [x] A second calculation, with points in place of bodies, gives the same efforts, forces and motions on random trees.
- [x] The place of a child is the one that the drawing gives.
- [x] A loop, a part with no link and a fixed joint that moves are refused.
- [x] One fixed hash holds the bits.
- [x] Each planted error makes a test fail.

## Progress

- 2026-12-25: the tree, the effort, the forces, the four cases and the judge exist. Left: the planted errors, the review, the lists, the checks.
- 2026-12-25: the review found 1 high, 2 medium and 5 low findings, and no false number in the tree. A gate failed on a citation. At the end of a motion,
  the friction had the sign of a start. Corrected. Left: the second look, the planted errors, the lists, the checks.
- 2026-12-25: the second look found 2 low findings. Two points in one part were refused, because a turn rounds their inertia to a little less than 0. The
  two are corrected. Of 86 planted faults, 85 made a test fail. A test of a constant speed now sees the last one. Left: the lists, the checks.
- 2026-12-25: the task is done.

## Outcome
Status: Done · commits 6f5c5701, ec395a60, 8161daae and the commit that closes this task · v0.680

## Method
Mechanical: the formulas of the sheet, the tests of the cases, the lists, the roadmap, the ledger.
Judgement:  a fixed joint keeps its two parts, so the force in it is known. The sheet merged them, and it says the new form now. Any joint can go the other
way: its two frames change places and its value changes its sign, so any part can be the held one with no other rule. The friction in motion is in this row,
because the peaks of MOT-25 have it. At the speed 0 with an acceleration it makes the effort larger, because one instant does not say if the motion starts or
ends. The state "unknown" also covers a number that is not finite. The mass matrix is not here: the row does not name it, and S2.4 has its section of the sheet.
Weakest:    `MotorAtJoint` holds two plain numbers with no state. A rotor that nobody knows and that a caller gives as 0 makes the effort of the knee of
MOT-25 0.07 in place of 1.80 N.m. The comment forbids it, and MOT-26 is the test of S2.6. The effort of a joint is a plain number too: a reader must look at
the status of its force. An outside force that names a missing part gives a general error of the system, and this low finding stays, because the error is loud.
S3.4 needs the constant 9.81, which is still inside `Design.Mechanics/Bars/Catch.cs`.
Self-review: a fresh agent reviewed the diff and calculated MOT-16, the peaks of MOT-25, MOT-27 and MOT-43 again with its own method, and 300 random trees in space:
its numbers agree. It found 1 high, 2 medium and 5 low findings. The high one was a citation that a gate refuses. The first medium one gave too small an effort
at the end of a lift. Its second look, at the correction only, found 2 low findings, and they are corrected. Nobody else read this last correction, which
changes the check of the inertia and one test.
