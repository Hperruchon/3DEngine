---
id: 1621
title: A motor follows its order, or the calculation says why it cannot
status: Done
phase: S2.6
opened: 2026-12-25
depends-on: [1620]
governed-by: [0275, 0289, 0290, 0291, 0292, 0801]
writes:
  create:
    - tasks/TASK-1621-a-motor-follows-its-order-or-says-why-not.md
    - Design.Mechanics/Motion/GearedPushes.cs
    - Design.Mechanics/Motors/EffortInTime.cs
    - Design.Mechanics/Motors/FollowedOrder.cs
    - Design.Mechanics/Motors/JointMotor.cs
    - Design.Mechanics/Motors/JointOrder.cs
    - Design.Mechanics/Motors/LimitSearch.cs
    - Design.Mechanics/Motors/LowAndHighRuns.cs
    - Design.Mechanics/Motors/MotorLoad.cs
    - Design.Mechanics/Motors/MotorSheet.cs
    - Design.Mechanics/Motors/OutsideTimes.cs
    - Design.Mechanics/Motors/SpeedLine.cs
    - Design.Mechanics/Motors/Transmission.cs
    - Design.Tests/Mechanics/GearedPushesTests.cs
    - Design.Tests/Mechanics/MotorLimitsTests.cs
    - Design.Tests/Mechanics/MotorTests.cs
    - Design.Tests/Mechanics/MotorWordTests.cs
  modify:
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Mechanics/Motion/MotorAtJoint.cs
    - Design.Mechanics/Motion/SettledMotion.cs
    - Design.Tests/Governance/unused-known-cases.txt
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

# TASK-1621 — A motor follows its order, or the calculation says why it cannot

## Context

The row S2.6 of `docs/design/order.md`. S2.5 moves joints with friction and stops, but nothing drives them. A motor has a line of effort and speed, a rotor, a
transmission with a loss, and a protection that acts after a time.

## Goal

The calculation says if a motor follows its order, with the word of section 4 of `docs/design/sheets/pieces-reliees.md`. It never says "good" when a limit, a
missing value or an unknown decides.

## Scope (in)

- The row of a data sheet of a motor, its numbers at another voltage, and its line of effort and speed.
- The transmissions, with their loss in the two senses, and the screw that holds alone.
- The orders of a joint, and a driver that follows them as far as the motor can.
- The effort of a motor in time: rated effort, protections, an effort that the person typed for a time, the curve of a stepper.
- The low and the high runs, and the number that decides.
- The search of a limit: the shortest time, the largest rotor.

## Scope (out)

- The query, its record and its texts: S3.6.
- An order that waits for a part that is late, a line that waits for a sensor, and a program with several motors: S3.6.
- One motor that drives several joints with a loss: S3.6 refuses it until a list of states exists.
- The outside judge: S2.7.

## Acceptance criteria

- [x] MOT-08 to 14, 23 to 26, 28, 32 (its motor), 35 to 42, 46, 48 and 50 have each answer, and no planted number.
- [x] DAT-101 to DAT-103 have each answer. A voltage with no row has no row, and no word.
- [x] The search with a loss finds the answer that a list of all the states finds, on 9,000 random machines.
- [x] The words agree with a second way on random efforts and on all the corners of random numbers.
- [x] A motor that nobody knows gives no number.
- [x] One fixed hash holds the bits.
- [x] Each planted error that changes an answer makes a test fail.

## Progress

- 2026-12-25: the task is open. The motors, their orders, the words, the cases and the judges exist. Case 42 found a fault of the driver: at a corner of an order inside a step, it aimed at a wrong place. It is corrected. Of 30 planted errors, 30 make a test fail.
- 2026-12-25: a reviewer found four high, four medium and two low errors. A short push from outside was not seen, the state of the numbers was lost, « all values bad together » can miss the bad side, and a peak of the effort could fall between two points. All ten are corrected, and each has a test. Of 48 planted errors, 48 make a test fail. Left: the second look, the lists, the checks.
- 2026-12-25: the second look found one medium error: a release at the end of the program gave no word. It is corrected, with a test. The slow tests are shorter. Of 50 planted errors, 50 make a test fail.

## Outcome
Status: Done · commits dfafdc6d, 7e3068b5, 0c516ea2, b669e649 and the commit that closes this task · v0.698

## Method
Mechanical: the formulas of the sheet, the tests of the cases, the lists, the roadmap, the ledger.
Judgement:  the driver of a motor aims once in each step. Each combination of low and high values has its run, not the two that the sheet gave.
Weakest:    the lag of a motor that is too weak settles slowly.
Open for S3.6: the query must read the times of the outside forces in the forces themselves. With no time given for a force that changes, the word can be a false "good".
Self-review: Another agent reviewed the row and calculated two of its cases again. It found 4 high, 4 medium and 2 low findings, and all are corrected with a test. The second
look found 1 medium one: a release at the end of the program gave no word. It is corrected too. When only some motors are released, the word stays "not verified": to leave out
the hold of the other motors can give a false "good".
