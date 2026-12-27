---
id: 1712
title: Ten faulty machines and three good ones
status: Done
phase: S6.7
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1712-ten-faulty-machines.md
    - Design.Tests/Scenarios/Machines/**
    - Design.Tests/Scenarios/FaultyMachines.cs
    - Design.Tests/Scenarios/FaultyMachinesTests.cs
  modify:
    - docs/**
    - tasks/TASK-1712-ten-faulty-machines.md
    - Design.Tests/Scenarios/Machines/**
    - Design.Tests/Scenarios/FaultyMachines.cs
    - Design.Tests/Scenarios/FaultyMachinesTests.cs
    - eng/scenario-run/Program.cs
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1712 — Ten faulty machines and three good ones

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S6.7. A fresh agent writes thirteen machines with sensors, moving wires and electricity, with the right word and the place of each fault. Then it runs them.

## Scope (out)

- A correction of the calculations.

## Acceptance criteria

- [x] The answers are committed before the first question to the program.
- [x] Each fault is found with the right word and place, no fault is "good", and each good machine is accepted.

## Outcome

Status: Done · the commit that closes this task · v0.883

## Method

Self-review: the frozen commit 42052335 holds the machines, the answers and the judge; before it, only the commands ran. The second commit changes inputs, answers and the judge, and no calculation.
- Score of the frozen files: 6 of 10 faults with the right word and place, 0 of 3 good machines, no fault "good". After the corrections: 10 of 10, 2 of 3, no fault "good". The program was visible then, so this second score is a weaker proof.
- First, the second criterion stayed open: `CheckWireMotion` said "it depends" for the bend of good-moving-wire. The stop condition of the row names this case (R-0715).
- Changed answers: `CheckElectric` is "not verified" with a motor by design (the two good arms, and the battery, whose time is judged by `CheckMotion`). Two lines name the motor D1 and not its component M1 (voltage too low, missing number). good-moving-wire and fuse-too-small kept the right word, with the word of that day beside it, until TASK-1714 and TASK-1721.
- Changed inputs: the direction of J2; the two sides of each value and mass; the filling; the pin `in` of the card; the order of the fast turn; the motor at 13 V; the fuse of 4 A and the wire of the good arm; the card of 2.5 A and the 14 s of the small fuse; a fuse behind the battery.
- After TASK-1714: good-moving-wire is "good" with no second word, so 3 of 3 good machines are accepted. After TASK-1721: `CheckElectric` refuses fuse-too-small. The 13 machines have their right word with no second word, so the criterion is met.
