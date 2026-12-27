---
id: 1720
title: A motor that the person types gets a real answer
status: Done
phase: P0.543
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1720-a-typed-motor-gets-its-word.md
  modify:
    - Design.Tests/Governance/unused-known-cases.txt
    - eng/test-floor.txt
    - Client.App.Tests/DriveToolTests.cs
    - Client.App/**
    - Design.Core/Mechanics/MotionCheck.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/arret-machines-1.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1720 — A motor that the person types gets a real answer

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The card of a typed motor did not ask for each value that `CheckMotion` needs. A typed motor always gave « Pas vérifié ». The charter says that a person can do everything by hand.

## Acceptance criteria

- [x] A window test types a motor, plays the motion, and gets « Bon » on a good motor and « Refusé » on a weak one.
- [x] With one missing value, the answer is « Pas vérifié » and it names this value.
- [x] The card fits on a PC and at 360 x 640. The pictures were read at both sizes.
- [x] The motion card shows the share of the weakest motor of the series beside the share of the average one.

## Progress

- 2026-12-27 · The commands already accepted the values. The card now asks for the exact model, the spread and the missing values; the rare ones are under « Plus ».
- 2026-12-27 · Found and corrected: « Jouer » gave no card when a part with a joint stayed selected (`AppWindow.cs`).

## Outcome

Status: Done · the commit that closes this task · v0.861

## Method

Self-review: no rule that gives a word changed. `MotionCheck` has one more number. The spread gives the two sides of a typed number, and the typed voltage is exact. Typed springs and transmissions still have no sides.
