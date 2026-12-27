---
id: 1711
title: One run on the floor has the same bits on each system, and its time on the PC is measured
status: Done
phase: S7.16
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614]
writes:
  create:
    - tasks/TASK-1711-speed-on-the-pc.md
  modify:
    - docs/design/lane/done.json
    - eng/test-floor.txt
    - docs/fr/ou-on-en-est.md
    - Design.Tests/Mechanics/SameBitsTests.cs
    - Design.Tests/Mechanics/Ground/WalkRobot.cs
    - docs/design/sheets/sol-chocs-marche.md
    - docs/CURRENT-STATE.md
  forbid:
    - Design.Contracts/**
---

# TASK-1711 — Speed on the PC

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S7.16, source S14 of `docs/design/sheets/sol-chocs-marche.md`. The real phone and the probe wait for S7.17.

## Acceptance criteria

- [x] One run on the floor has one expected hash in a unit test. Local result on Windows. The run of GitHub after the merge gives the other systems.
- [x] The time on the PC is the median of five runs: 2.3 s for the walk of 4 s (GND-27).

## Progress

- 2026-12-27 · The orders of the test robot used the angle functions of the system. They now use `PlaneAngle`. GND-27 keeps its numbers.
- 2026-12-27 · `eng/long-cases -- GND-27` in Release, five times: 2.6, 2.2, 2.3, 2.3, 2.3 s. The goal of 10 s holds.
- 2026-12-27 · The emulator did not run: this PC has none. The phone was not measured.

## Outcome

Status: Done · the commit that closes this task · v0.856

## Method

Self-review: no product code changed. The hashed walk is 1 s in 50 steps, and it takes 0.4 s. It gives the same hash in Debug and in Release on this PC.
`PhoneMeasure.cs` did not change: it measures frames on the phone, and the phone waits for S7.17.
