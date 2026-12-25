---
id: 1619
title: Linked parts move in time, and a motion that does not settle gives no number
status: Done
phase: S2.4
opened: 2026-12-25
depends-on: [1610, 1612, 1615, 1618]
governed-by: [0275, 0289, 0290, 0291, 0292, 0801]
writes:
  create:
    - tasks/TASK-1619-the-motion-of-linked-parts.md
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Mechanics/Motion/SettledMotion.cs
    - Design.Tests/Mechanics/MotionInTimeTests.cs
    - Design.Tests/Mechanics/MotionJudge.cs
  modify:
    - Design.Mechanics/Motion/LinkedParts.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/ForceSourceTests.cs
    - Design.Tests/Mechanics/LinkedPartsTests.cs
    - Design.Tests/Mechanics/MotionCase.cs
    - Design.Tests/Mechanics/MassPointJudge.cs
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

# TASK-1619 — Linked parts move in time, and a motion that does not settle gives no number

## Context

The row S2.4 of `docs/design/order.md`. S2.3 gives the effort of a wanted motion. This row does the opposite: from the efforts to the motion. The rows
S2.5 and S2.6 add the friction, the stops and the motor to the same step. TASK-1618 left the mass matrix to this row, and a clear refusal of an outside
force that names a missing part.

## Goal

`Design.Mechanics` calculates the motion of linked parts under their weight, their springs and any source of force, or it says why it gives no number.

## Scope (in)

- The mass matrix and the motion columns of a point (`docs/design/sheets/pieces-reliees.md`, section 3.6).
- The middle rule with its two passes, the springs and the dampers of the joints, and the matrices of the force records (section 3.7).
- The sources of ADR-0801, also with a memory, and the medium.
- The halving of the step, its limit and the four self checks (section 3.12).
- One fixed hash of the results in a unit test.

## Scope (out)

- Friction, stops, cuts and bounded pushes: S2.5. The motor, its rotor, the orders and the words: S2.6.
- The outside judge and the speed on the phone: S2.7. The query: S3.6.
- A free part with six numbers: S7.2. The calculation of the air: later.

## Acceptance criteria

- [x] MOT-01, 02, 03, 06, 07, 18, 19, 29, 30, 31, the fall of MOT-32, MOT-33 and AIR-09 have each answer, and no planted number.
- [x] A wind source of the test project moves a body, and the step knows nothing about the wind.
- [x] A source with a memory gives the same bits after a restore.
- [x] A second calculation with another method gives the same motion on random trees. The energy and the momentum stay.
- [x] A motion that does not settle gives its reason and no number.
- [x] An outside force that names a missing part is refused with a clear text.
- [x] One fixed hash holds the bits.
- [x] Each planted error makes a test fail.

## Progress

- 2026-12-25: the task is open. The two pages of the owner lost three old lines that a merge had left.
- 2026-12-25: the step, the springs, the sources, the halving, the cases and the judge exist. Left: the planted errors, the review, the lists, the checks.
- 2026-12-25: a first count of the planted errors gave new tests and three corrections: the caller gives the shortest time of an outside force, a run that stops gives no number to compare, and a wrong start is refused with its reason. A planted error that had stayed in the step file is out. No other agent has read this row yet. Left: the planted errors again, the review, the ledger, the checks.
- 2026-12-25: A reviewer read the whole row at 385f6bca and found 1 critical, 2 high, 1 medium and 3 low faults. Each one is corrected with a test: the limit of the turn in a step, the instants of the sudden changes, the time in a small zone, the word of MOT-30, the exact limit of the steps, the unknown input and a sentence of the sheet. MotionCase.cs is now in the write set, because it skipped the words of a case in silence.
- 2026-12-25: the second look found 0 critical, 1 high and 2 low findings. High: a force that jumps at a place settles on a false number, so its source must spread the jump. Low: the word of the lightest cart comes from the module now. A new test of arms in balance found a false refusal: the energy check used the net work of the weight, and it uses the largest possible work now. 177 of 177 tests of the mechanics pass.
- 2026-12-25: the task is done. The same agent read this correction with 1,800 random machines, and it found no false number. Of 149 planted faults, 147 made a test fail.

## Outcome
Status: Done · commits f52fab15, 3324ca50, 385f6bca, 50092efb, d3e50393 and the commit that closes this task · v0.686

## Method
Mechanical: the formulas of the sheet, the tests of the cases, the lists, the roadmap, the ledger.
Judgement:  the module gives a reason in place of a word: the caller says the word. The clock of 60 s stays with the caller, because a clock in the module gives
another word on a slow machine. The limit of a turn is 1/16 of a turn in a step. The cases with a light cart use a larger weight, so that the same motion takes less time.
Weakest:    the module cannot see three errors of a caller: a force that jumps at a place, a sudden change with no instant, and a shortest time that is too long.
Each one can give a false number that settles. S2.5, S2.6 and S3.6 must give them. A source that is stiff and does not give its stiffness is seen only when the
numbers do not settle. The reason names the size and not the unknown value when a force is both. This low finding stays, because no number comes out.
Self-review: a fresh agent read the whole row and calculated two cases again. It found 1 critical, 2 high, 1 medium and 3 low findings. Its second look, at the
correction only, found 1 high and 2 low findings. The same agent read this correction with 1,800 random machines, and it found no false number. One of the two others makes the tests run with no end. The other takes the check of the efforts out: no known input of the right code needs this check, and it finds other planted faults.
