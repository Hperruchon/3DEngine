---
id: 0835
title: A leg and a held robot get their word in the window
status: Done
phase: S4.4
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0290, 0614, 0808, 0809, 0824]
writes:
  create:
    - tasks/TASK-0835-a-held-machine-in-the-window.md
    - Client.App.Tests/HeldMachineTests.cs
    - Design.Mechanics/Motion/KeptEfforts.cs
  modify:
    - Client.App/MotionCard.cs
    - Client.App/SessionMotion.cs
    - Client.App/Texts/fr.json
    - Client.App/Texts/en.json
    - Client.App.Tests/MotionCardTests.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Mechanics/Motors/LimitSearch.cs
    - Design.Mechanics/Motors/MotorLoad.cs
    - Design.Mechanics/Motors/Transmission.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/MotorTests.cs
    - Design.Tests/Mechanics/MotorWordTests.cs
    - Design.Tests/Mechanics/SeveralMotorsTests.cs
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0835 — A leg and a held robot get their word in the window

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

A person plays a leg with two motors, then a robot of 28 bodies that its base holds. The card names the worst motor first.
It says that the base holds the machine and that no part touches the floor.

## Acceptance criteria

- [x] The card of a held machine with no floor says « Tenu par son socle, sans toucher le sol ». The card of a machine on a floor does not.
- [x] The leg of cases 25 to 28 and 50 gets its word in the window, with the knee first.
- [x] A motor with no rotor inertia stays « pas vérifié ». The card gives the largest inertia with which this motor still follows (case 50).
- [x] The test robot of 28 bodies gets its word in the window, on the PC and at the size of the phone.
- [x] `ENGINE_ROBOT_FILES` is not set: "pas essayé sur son robot".
- [x] No code of `unused-known-cases.txt` waits for this row.

## Progress

- 2026-12-27 · Branch opened.
- 2026-12-27 · `Transmission.Then` leaves: no project can put two transmissions in line, and the check says "several transmissions". Git keeps it.
- 2026-12-27 · The check of a machine with 6 motors took more than 60 s. Each load run looked at the peaks of each motor and made a mass matrix that nobody read.
  A run now looks at one motor, and it keeps the efforts of the parts for the next run (`KeptEfforts`). The last digits of a kept result can change, so the method has the number 9.
- 2026-12-27 · The planted error "orders not compared" was not found at first: each step had its own vacuum, so nothing was kept between two steps. Corrected, and both planted errors are found.
- 2026-12-27 · Review: no false "good". Corrected: the two sides of the efficiency and the limits that act at once count for the largest rotor, and the card compares the identifiers of
  the motors. Kept as limits: a motor that is too weak with each rotor has no sentence of its own, and a joint that carries more than three masses with a range gets no number.

## Outcome

Status: Done · the commit that closes this task · v0.865

## Method

Self-review: a fresh agent (engine-review) read the changed calculations and the card with no tests. Three medium findings and two of the five low ones are corrected, and the input of each
medium one is a case of a test. Four planted errors were caught at the end: two in the kept efforts, two in the search for the rotor. The first try of the kept efforts was not caught, and the
test and the code were corrected. The pictures of the robot (1440 x 900) and of the leg (384 x 823) were read: they showed a sign that the font does not have.
