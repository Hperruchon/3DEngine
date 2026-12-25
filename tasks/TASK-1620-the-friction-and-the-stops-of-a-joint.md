---
id: 1620
title: A joint holds, slides and comes to its stop at the true instant
status: Done
phase: S2.5
opened: 2026-12-25
depends-on: [1615, 1618, 1619]
governed-by: [0275, 0289, 0290, 0291, 0292, 0801]
writes:
  create:
    - tasks/TASK-1620-the-friction-and-the-stops-of-a-joint.md
    - Design.Mechanics/Motion/BoundedPushes.cs
    - Design.Mechanics/Motion/JointLimits.cs
    - Design.Tests/Mechanics/FrictionAndStopsTests.cs
    - Design.Tests/Mechanics/LimitedMotionJudge.cs
  modify:
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Mechanics/Motion/SettledMotion.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/LinkedPartsTests.cs
    - Design.Tests/Mechanics/MotionInTimeTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/sheets/pieces-reliees.md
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

# TASK-1620 — A joint holds, slides and comes to its stop at the true instant

## Context

The row S2.5 of `docs/design/order.md`. S2.4 moves linked parts in time, but an effort that jumps gives a false number when nobody gives its instant. The
friction jumps when a joint turns back, and a stop jumps when a joint comes to it.

## Goal

The step finds these instants itself and cuts itself there, or it says why it gives no number.

## Scope (in)

- The dry friction of a joint, with one value at rest and one in motion (`docs/design/sheets/pieces-reliees.md`, section 3.8).
- The two stops of a joint, with the shock and the energy that it takes.
- The cuts of a step, and one answer for the joints that hold and the joints that move.
- The work of the friction and of the shocks in the check of the energy (section 3.12).

## Scope (out)

- The motor on a line, the orders, the gears and the words: S2.6.
- A friction that changes with the force in the joint: section 3.8 does not have it.
- The contact between two parts: S7.1 and S7.2. The query: S3.6.

## Acceptance criteria

- [x] MOT-04, 05, 17, 20, 21, 22 and 49 have each answer, and no planted number.
- [x] The step finds the instant of a turn, of a stop and of a start, or it gives its reason.
- [x] A second calculation with another method gives the same motion on random machines with frictions and stops.
- [x] A friction or a stop that nobody knows gives no number.
- [x] One fixed hash holds the bits.
- [x] Each planted error that changes an answer makes a test fail.

## Progress

- 2026-12-25: the task is open. The step, its cuts, the pushes, the shocks, the seven cases and the judge exist. 700 random machines agree with the judge. In one of them the judge had too long steps, and with short ones it agrees too. One other gave no number. Left: the planted errors, the review, the lists, the checks.
- 2026-12-25: the list of code that waits for S3.6 has the limits of a joint.
- 2026-12-25: the review found two false numbers and one drift of the time. The rate of an effort did not move the speeds, a peak between the two ends of a part was not seen, and the time of the steps added up. The three are corrected with their tests. The comparison program of the reviewer runs again: 600 carts, 1,800 peaks and 1,600 machines give no false number.
- 2026-12-25: a test of one step with two blocks found a peak that this step did not see: the effort changed its sign, and the search used the nearest limit only. Each limit of a held joint now has its own search.
- 2026-12-25: the second look of the review found no critical and no high finding. Its medium finding stays open: a peak almost equal to the hold value can give a false number. The sheet said that it gives none, and it now says the truth and what the query must do.
- 2026-12-25: the task is done, on the main of v0.688.

## Outcome
Status: Done · commits 8bec76b0, bfbb9de5, 72126d4e, c31e65c9, d5917c62 and the commit that closes this task · v0.689

## Method
Mechanical: the formulas of the sheet, the tests of the cases, the lists, the roadmap, the ledger. Of 166
planted faults, 130 make a test fail. The other 36 change only a rounding, the speed of a search, or a check that another check repeats.
Nine of the 130 make only the fixed hash fail.
Judgement:  the module does not use the solver of the contacts of S7.1: its speeds are near 0 and not 0, and it has one friction value. The tests use it as a judge.
Weakest:    a peak within 1e-4 of the hold value can give the number of the other side. This medium finding stays: S3.6 must use the two limits of the friction.
The search between the ends of a part supposes a curve with one bend. Only the smaller steps see a curve with some bends.
Self-review: Another agent reviewed the row and calculated MOT-20 and MOT-21 again. It found 2 high and 2 low findings: a joint stayed when it had to start, because the
rate of an effort left out the speeds; a peak between the two ends of a step was not seen; the time of the steps added up; and hits that come faster and faster
give no number. The first three are corrected. A test of this correction then found that an effort that changes its sign in the step hid its peak, and this is
corrected too. The second look found no critical and no high finding, and 1 medium one.
