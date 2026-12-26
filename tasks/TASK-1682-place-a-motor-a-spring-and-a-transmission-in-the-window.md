---
id: 1682
title: Place a motor, a spring and a transmission in the window
status: Done
phase: S3.7
opened: 2026-12-26
depends-on: [1626, 1679]
governed-by: [0289, 0614, 0807, 0824]
writes:
  create:
    - tasks/TASK-1682-place-a-motor-a-spring-and-a-transmission-in-the-window.md
    - Design.Core/Mechanics/TransmissionKinds.cs
    - Client.App/DriveWords.cs
    - Client.App/SessionDrives.cs
    - Client.App/WindowDispatch.Drives.cs
    - Client.App/Window/DriveTool.cs
    - Client.App.Tests/DriveToolTests.cs
  modify:
    - tasks/TASK-1682-place-a-motor-a-spring-and-a-transmission-in-the-window.md
    - Client.App/**
    - Client.App.Tests/**
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/**
    - eng/test-floor.txt
---

# TASK-1682 — Place a motor, a spring and a transmission in the window

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S3.7 of `docs/design/order.md`. The window gives a joint its motor, its springs and its transmission. The commands
and the queries of S3.1 to S3.6 exist: the window sends them, and shows their words.

## Acceptance criteria

- [x] PC, 384 x 823 and 360 x 640. Each target of a phone has 48 units.
- [x] The card of « Transmission » has the five kinds: screw and nut, rack, worm, gear, belt.
- [x] The five kinds give the one formula `q = G * z + g0`, and the record holds the same ratio as the calculation.
- [x] A loss with no value is « Pas vérifié ».

## Progress

- 2026-12-26: the code, the texts and the tests.
- 2026-12-26: 30 pictures at three sizes. Corrections: a small phone shows the part above the sheet, « Appliquer » is whole.

## Outcome

Status: Done · the commit that closes this task · v0.815

## Method

- Mechanical: the test compares the ratio that the window sends for each of the five kinds with the formula of the calculation. It types the values by the targets of the window at three sizes.
- Weakest: nobody tried it on the real phone.
- The window has no field for the direction of the spring, a second motor of a joint, or the motor that a chain of transmissions drives.

Self-review: the page gives the word of the query, and "Pas vérifié" when the query did not answer.
