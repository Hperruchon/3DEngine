---
id: 1706
title: An answer never covers the buttons of the camera on a phone
status: Done
phase: P0.537
opened: 2026-12-26
depends-on: []
governed-by: [0289, 0614]
writes:
  create:
    - tasks/TASK-1706-the-window-tests-wait-for-the-reading.md
  modify:
    - Client.App/SessionMotion.cs
    - Client.App/WindowDispatch.cs
    - Client.App/WindowDispatch.Motion.cs
    - Client.App.Tests/**
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - tasks/TASK-1706-the-window-tests-wait-for-the-reading.md
  forbid:
    - Design.Contracts/**
    - docs/reviews/**
---

# TASK-1706 — An answer never covers the buttons of the camera on a phone

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The job of Linux on GitHub was red two times for two causes. On a phone, the answer of a motion came over the card of the camera and took its tap: a real fault of the window. A helper of the tests also waited a fixed time for a reading. The task corrects both.

## Acceptance criteria

- [x] The test of the view that follows a part passes with one, two and four processors.
- [x] On a phone, the answer of a motion waits while the card of the camera is open.
- [x] No wait of a fixed time decides in the helper of the orders.

## Progress

- 2026-12-26 · The fault showed on this PC with two processors, five runs of six.
- 2026-12-27 · The lost tap came back 51 times in 815 runs under load. After the correction: none in three runs of 30 seconds.

## Outcome

Status: Done · the commit that closes this task · v0.848

## Method

Self-review: the diff changes one condition of the window, one property and three files of tests. The answer keeps its state while it is hidden, as with the list of the orders. No planted fault: the repetition showed the fault before the correction.
