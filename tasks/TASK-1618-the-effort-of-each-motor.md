---
id: 1618
title: Linked parts give the effort of each motor and the force in each joint
status: Active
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

- [ ] MOT-16, MOT-27, MOT-43 and the two peaks of MOT-25 have each answer, and no planted number.
- [ ] A second calculation, with points in place of bodies, gives the same efforts, forces and motions on random trees.
- [ ] The place of a child is the one that the drawing gives.
- [ ] A loop, a part with no link and a fixed joint that moves are refused.
- [ ] One fixed hash holds the bits.
- [ ] Each planted error makes a test fail.

## Progress

- 2026-12-25: the tree, the effort, the forces, the four cases and the judge exist. Left: the planted errors, the review, the lists, the checks.
- 2026-12-25: the review found 1 high, 2 medium and 5 low findings, and no false number in the tree. A gate failed on a citation. At the end of a motion,
  the friction had the sign of a start. Corrected. Left: the second look, the planted errors, the lists, the checks.
- 2026-12-25: the second look found 2 low findings. Two points in one part were refused, because a turn rounds their inertia to a little less than 0. The
  two are corrected. Of 86 planted faults, 85 made a test fail. A test of a constant speed now sees the last one. Left: the lists, the checks.
