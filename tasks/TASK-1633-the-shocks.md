---
id: 1633
title: The shocks of a machine on the ground
status: Done
phase: S7.9
opened: 2026-12-26
depends-on: [1630]
governed-by: [0275, 0289, 0290, 0291, 0292, 0402]
writes:
  create:
    - tasks/TASK-1633-the-shocks.md
    - Design.Mechanics/Ground/BounceRuns.cs
    - Design.Mechanics/Ground/GroundShock.cs
    - Design.Mechanics/Ground/ShockForce.cs
    - Design.Tests/Mechanics/Ground/GroundShockJudgeTests.cs
    - Design.Tests/Mechanics/Ground/GroundShockTests.cs
    - Design.Tests/Mechanics/Ground/RandomMachines.cs
    - Design.Tests/Mechanics/Ground/ShockLaw.cs
    - Design.Tests/Mechanics/Ground/ShockWordTests.cs
    - Design.Tests/Mechanics/Ground/SlopeWalkerTests.cs
  modify:
    - Design.Mechanics/Ground/ContactSolver.cs
    - Design.Mechanics/Ground/FrictionRuns.cs
    - Design.Mechanics/Ground/GroundMachine.cs
    - Design.Mechanics/Ground/GroundRun.cs
    - Design.Mechanics/Ground/GroundStep.cs
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CatchTests.cs
    - Design.Tests/Mechanics/Ground/GroundInstantJudgeTests.cs
    - Design.Tests/Mechanics/Ground/GroundScenes.cs
    - Design.Tests/Mechanics/Ground/GroundStepTests.cs
    - Design.Tests/Mechanics/Ground/RandomShocks.cs
    - Design.Tests/Mechanics/Ground/TouchingBodies.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/sheets/sol-chocs-marche.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - eng/long-cases/LongCases.csproj
    - eng/long-cases/Program.cs
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1633 — The shocks of a machine on the ground

## Context

The row S7.9 of `docs/design/order.md`. A landing had no bounce, and a run with a landing gave no number.

## Goal

A machine that hits the ground has a number, or a reason with no number. The energy never rises at a shock.

## Scope (in)

- The shock of section 6.5 of the sheet: press, return, last press. The shocks of one instant in three orders.
- The two ends of a bounce that nobody knows, and the low and the high force of a shock.

## Scope (out)

- Part on part: S7.8. The 60 runs: S7.10. The word in the app and the strength check of the force: S7.12.

## Acceptance criteria

- [x] GND-14 to GND-21, GND-36, GND-44 and GND-45 have each answer. GND-51 has no answer for this row.
- [x] `eng/long-cases` runs each shock of GND-20.
- [x] No shock of a random machine gives energy, with friction, joints and two groups, in each order.
- [x] Each planted fault makes a test fail.
- [x] A shock that can have another answer gives no number.
- [x] Another agent reviewed the range, two times.

## Progress

- 2026-12-26: the code and the judge exist. 24,000 random machines had 17,753 shocks, 15,052 of them with joints. The energy never rose. `ShockLaw` found no
  shock against the law. The five planted faults are caught: a closed contact that is forgotten, a return that is not made smaller, a friction from the larger
  pushes, one end of the bounce only, and one order only.
- 2026-12-26: the reviewer found three grave faults, and they are corrected with a test for each one. A flat round face took a shock with all its places
  together: it has no number now. The high end of the force had no weight and was too low for a slow shock: 2.5 m g is added. A bounce below 0.01 m/s was
  forgotten where no weight presses: the motion is done again with these bounces. The sheet, section 6.5, holds its three low findings as limits.
- 2026-12-26: the second look found no wrong number. A round foot that stands keeps its number at a shock elsewhere. Slow bounces no longer count in the
  comparison of the runs: 24 more of 800 random machines have a number. A press with friction needs a proof of one answer: 6 of 263 numbers left. The other
  numbers are the same. A box that stands on four corners and leans by 0.00001 rad has no number at a shock elsewhere.

## Outcome
Status: Done · the commit that closes this task · v0.744

## Method
Mechanical: the cases, the lists, the ledger.
Judgement:  the friction of the return is calculated after the return is made smaller. The shocks of one instant change the whole run, and not one shock.
Weakest:    the proof of one answer refuses each rigid part that slides on four corners when it lands. It is safe, but a real machine often lands so.
            No agent read the changes after the second look.
Self-review: the diff was read before the review. The first form of two planted faults failed no test. The bounce got two new tests, and the first
             fault got a form that the wheel of GND-16 sees.
