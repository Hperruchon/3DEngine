---
id: 0834
title: A machine that walks, in the window
status: Done
phase: S7.15
opened: 2026-12-26
depends-on: [1665, 1688, 1693]
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-0834-a-walk-in-the-window.md
    - Design.Core/Mechanics/**
    - Client.App/**
    - Client.App.Tests/**
    - Design.Tests/Mechanics/FloorMotionTests.cs
  modify:
    - docs/**
    - tasks/TASK-0834-a-walk-in-the-window.md
    - Design.Core/Mechanics/**
    - Design.Core/Persistence/CalculationResult.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/Persistence/ResultStore.cs
    - Design.Tests/Mechanics/FloorMotionTests.cs
    - eng/test-floor.txt
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0834 — A machine that walks, in the window

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S7.15 of `docs/design/order.md`. A machine on its floor plays the motion that the calculation found, with the marks of its feet.
The card gives the distance, the slip, the tilt, the motor margin, the count of 60 runs, and two kept runs.

## Scope (out)

- The word of a walk does not change. A walk with motors stays "it depends" (ADR-0849, R-0711).
- « Accepter cet écart »: it changes no word while a walk cannot be "good". « Corriger » is row S3.10. The list « Essais » is row S6.1.

## Acceptance criteria

- [x] `CheckMotion` gives the places of the bodies and the feet for each 10 ms of the calculated motion, the longest slip in one step, and the part of each motor.
- [x] After the calculation, « Jouer » plays these places. The marks of the feet follow: holds, slips with its mm, in the air.
- [x] The card gives the distance, the slip, the tilt, the motor margin and the 60 runs, at 1440 x 900, 384 x 823 and 360 x 640.
- [x] A person keeps two runs, and the card compares them. They stay after the project opens again.

## Progress

- 2026-12-26: The calculation gives the places and the feet of its middle run. The window plays them, and the card has the numbers and two kept runs.
- 2026-12-26: The view that goes away from a card moved the part in the test of S8.11. Its tap now goes to a point that a person sees.

## Outcome

Status: Done · the commit that closes this task · v0.839

## Method

- Mechanical: `FloorMotionTests` compares the slip with the closed form of a slide, and the part of the motor with the calculation of the held machine. `WalkTests` plays, keeps two runs, and replaces the oldest one.
- Pictures: the answer, the play and the kept runs, at the three sizes. They showed a label over its arrow, and a card that hid the part on a phone after it grew. Both are corrected.
- The two new numbers are given only when the last two runs of the calculation agree to 1 mm and to 5 points of the motor.
- Weakest: the window plays one run with the middle of each value. The word of the card counts all the runs, so the two can look different.
- V266 is open in `WindowAction.cs`. The branch of P0.279 already holds its correction, so this task does not change this comment.
- Not verified: the real phone, and the robot with six legs in the window. No project has it yet.
Self-review: the diff was read. No verdict changes: the new code only reads the middle run and adds numbers and places. So no planted fault and no reviewer (ADR-0824).
