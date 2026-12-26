---
id: 1667
title: The forces of a motion on one part, and a part that nothing holds
status: Done
phase: S8.8
opened: 2026-12-26
depends-on: [1652, 1666]
governed-by: [0402, 0404, 0801, 0809, 0815, 0821, 0824, 0832]
writes:
  create:
    - Design.Core/Mechanics/PartForces.cs
    - Design.Tests/Mechanics/PartForcesTests.cs
    - docs/adr/0832-the-forces-of-a-motion-on-one-part.md
    - tasks/TASK-1667-forces-of-a-motion-on-a-part.md
  modify:
    - Design.Mechanics/Solid/**
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/adr/0831-a-print-with-its-layers.md
    - Design.Tests/Mechanics/Solids/LayersTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/order.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

## Goal
A strength check can read the forces of a motion on one part, and calculate the part with no support.

## Scope (in)
- The forces of the joints, the contacts and the air in the frame of the part, at ten instants at most.
- The forces of the mass of a free part (`FreePart.cs`, in the first commit of TASK-1666).

## Scope (out)
- The question and the word: S8.10. A change of `CheckMotion`: none.

## Acceptance criteria
- [x] A thrown bar that turns has reactions of zero within 1e-6 and the known inner force.
- [x] A joint gives opposite forces to its two parts, each in its own frame.
- [x] An unknown force or a shock gives no number.

## Progress
- 2026-12-26: the code and its tests.
- 2026-12-26: the review found that the state of a spring or a friction did not reach the answer. It is corrected, with a test case.
- 2026-12-26: `MachineInstant` has this name because row S6.5 brought a `MotionInstant` for the motors.

## Outcome
Status: Done · the commit that closes this task · v0.796

## Method
Mechanical: the inner force of a turning bar, by hand, and a link on a pivot, by hand.
Judgement: the ten instants are a choice and not a proof (ADR-0832 item 3).
Self-review: another agent found one high fault, the lost state of a spring or a friction. It is corrected, with a test case. It calculated the thrown bar again.
Weakest: no agent read the correction, and no judge of a second way ran the free part on cut bricks.
