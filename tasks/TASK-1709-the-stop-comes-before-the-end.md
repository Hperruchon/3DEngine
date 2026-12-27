---
id: 1709
title: The test of a stopped calculation stops it at its start
status: Done
phase: P0.540
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614]
writes:
  create:
    - tasks/TASK-1709-the-stop-comes-before-the-end.md
  modify:
    - Design.Tests/Mechanics/CheckStrengthTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - tasks/TASK-1709-the-stop-comes-before-the-end.md
  forbid:
    - Design.Contracts/**
---

# TASK-1709 — The test of a stopped calculation stops it at its start

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The job of Windows on GitHub was red at v0.853. The test waited for a first partial answer before it stopped the calculation, and the calculation could end before the stop.

## Acceptance criteria

- [x] The test stops the calculation when it starts to run, and passes many times under load.

## Progress

- 2026-12-27 · The run of `d879f9d9` gave "Done" in place of "Stopped".

## Outcome

Status: Done · the commit that closes this task · v0.854

## Method

Self-review: one condition of one test changed. The test still proves that a stop keeps the old file and writes no new one.
