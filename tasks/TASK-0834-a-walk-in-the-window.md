---
id: 0834
title: A machine that walks, in the window
status: Active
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
    - Design.Tests/Mechanics/**
  modify:
    - docs/**
    - tasks/TASK-0834-a-walk-in-the-window.md
    - Design.Core/Mechanics/**
    - Design.Core/Persistence/CalculationResult.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Client.App/**
    - Client.App.Tests/**
    - Design.Tests/Mechanics/**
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

- [ ] `CheckMotion` gives the places of the bodies and the feet for each 10 ms of the calculated motion, the longest slip in one step, and the part of each motor.
- [ ] After the calculation, « Jouer » plays these places. The marks of the feet follow: holds, slips with its mm, in the air.
- [ ] The card gives the distance, the slip, the tilt, the motor margin and the 60 runs, at 1440 x 900, 384 x 823 and 360 x 640.
- [ ] A person keeps two runs, and the card compares them. They stay after the project opens again.

## Progress

- 2026-12-26: The calculation gives the places and the feet of its middle run. The window plays them, and the card has the numbers and two kept runs.
