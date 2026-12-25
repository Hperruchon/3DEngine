---
id: 1623
title: A machine moves on the ground, with contact and a free base
status: Done
phase: S7.2
opened: 2026-12-25
depends-on: [1621]
governed-by: [0275, 0289, 0290, 0291, 0292, 0402, 0801]
writes:
  create:
    - tasks/TASK-1623-a-machine-moves-on-the-ground.md
    - Design.Mechanics/Ground/GroundMachine.cs
    - Design.Mechanics/Ground/GroundRun.cs
    - Design.Mechanics/Ground/GroundStep.cs
    - Design.Tests/Mechanics/Ground/GroundScenes.cs
    - Design.Tests/Mechanics/Ground/GroundStepTests.cs
  modify:
    - Design.Mechanics/Motion/LinkedParts.cs
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Mechanics/Motion/SettledMotion.cs
    - Design.Mechanics/Vectors.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/sol-chocs-marche.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/long-cases/LongCases.csproj
    - eng/long-cases/Program.cs
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Mechanics/Motors/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1623 — A machine moves on the ground, with contact and a free base

## Context

The row S7.2 of `docs/design/order.md`. S7.1 finds the pushes of one instant. S2.4 to S2.6 move linked parts, but one part is always held. A robot has no held
part: its floor pushes on its feet.

## Goal

One step moves groups of linked parts on the ground, and one run says if its numbers settled. A number that did not settle has no value, and its word is "not
verified".

## Scope (in)

- A free group: its held part has six speeds more. One step of a quaternion, `UnitQuaternion.Turned`, which S11.7 uses again.
- A corner or a ball against a plane: the floor, a floor that moves, or the flat face of a part of the machine.
- The dry friction and the motor of a joint, in the same solve as the contacts.
- The instant when a point comes to its plane, and a landing with no bounce.
- The run at smaller and smaller steps, with the errors of the energy and of the corrections.

## Scope (out)

- The shapes that touch: S7.3 to S7.5. The caller gives the points and the planes, and a plane has no edge.
- A shock with a bounce, a shock on a machine, the force of a shock: S7.9. Until then, a run with a landing gives no number.
- The stops, the springs, an outside force and an order that jumps, in the step on the ground: S7.12, which joins it to `CheckMotion`.
- The low and the high friction: S7.6. The query, its record and its texts: S7.12.

## Acceptance criteria

- [x] GND-01, 02, 07, 11, 32 and 34 have each answer, and GND-09 too. The long ones run in `eng/long-cases`.
- [x] A second way explains the motion of a robot that falls: the momentum of its parts changes by its weight and the pushes of the floor only.
- [x] A free machine in the air keeps its momentum and its energy, and the errors become four times smaller with half the step.
- [x] A run that did not settle, an unknown number, a landing and an error of the energy give no number.
- [x] One fixed hash holds the bits.
- [x] Each planted error of the list below makes a test fail. The two rules with no test of their own are named.

## Progress

- 2026-12-25: the step, the run, the cases and the judges exist. Of 23 planted errors, each one makes a test fail.
- 2026-12-25: a fresh agent reviewed the range. Two high findings, one medium and one low, each corrected:
  - High: a run settled after one small change between two steps. Now it needs three runs, with the rule of `SettledMotion`.
  - High: a fast point went through the floor and out again inside one step. Now the step looks for the lowest gap inside the step.
  - Medium: some planted errors made no test fail. New tests hold the plane of the same group, the floor that turns, the place of the floor at the end, the
    command with an order, the two limits of a turn and the number of the steps.
  - Low: the speed of the whole machine hid the error of the energy. Now the margin uses the motion without that speed.
- 2026-12-25: 12 more planted errors, and each one makes a test fail. Two rules have no test of their own: the correction of a point that carries no load, and
  the check that a run with a fault gives no number to the comparison.
- 2026-12-25: the second look closed the four findings. It found an older high fault: when each push is almost 0, a point that lifts counted as loaded, and
  the correction held the body on the floor. A block on a floor that shakes with 1.1 g stayed on it, and its exact jump is 0.414 mm. The weight now also says what
  a load is. The reviewer tried this correction on 40 shaken floors, 800 machines and 2,500 random starts.
- 2026-12-25: four more planted errors, and each one makes a test fail: the load of rounding, the direction of a floor that turns, the lowest gap, the work in the
  limit of the energy.
- Limit: a free body that turns fast can touch the floor by less than 0.1 mm with no landing (3 of 175 random bodies). Section 6.4 of the sheet says it.

- 2026-12-25: the whole list, 40 planted errors, ran again on the last code. Each one makes a test fail. Only the fixed hash sees one of them, the open gap
  that a closed contact may still use.
- 2026-12-25: rebased on v0.702, then on v0.706. The lists and the ledger entry are written, and the row is marked as done.
- 2026-12-25: the quick check found two gates. `UnitQuaternion.Turned` has its line for S7.12, and a constant has another name than the type `FirstStep`.
- 2026-12-25: E295 is open in `LinkedParts.cs`: an inertia that no body can have is accepted. This task tried its correction and took it out. The check refuses
  the bodies of 43 tests of the motion and the motors, and a fixed hash must then change. The last review gives E295 to S3.6, before the first query.

## Outcome
Status: Done

The ledger entry of S7.2 in `docs/CURRENT-STATE.md` (v0.707) holds the result.

## Method
Mechanical: the cases, the lists, the roadmap, the ledger.
Judgement:  the friction acts on the speed at the end of the step, so its error is in proportion to the step. A floor that moves gives its speed at the end too.
Weakest:    a landing gives no bounce, so a run with a landing has no number before S7.9.
Self-review: the diff was read before the review. Another agent looked two times and found three high, one medium and one low finding. Each one is corrected.
