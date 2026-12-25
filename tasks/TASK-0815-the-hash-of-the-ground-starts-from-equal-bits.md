---
id: 0815
title: The hash of the ground starts from the same bits on each system
status: Done
phase: P0.509
opened: 2026-12-25
depends-on: []
governed-by: [0275, 0288, 0289, 0290, 0291, 0292]
writes:
  create:
    - tasks/TASK-0815-the-hash-of-the-ground-starts-from-equal-bits.md
  modify:
    - tasks/TASK-0815-the-hash-of-the-ground-starts-from-equal-bits.md
    - Design.Tests/Mechanics/Ground/GroundStepTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Mechanics/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0815 — The hash of the ground starts from the same bits on each system

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The runs 51843911420, 51846691803 and 51847673357 of `main` are red on macOS. `GroundStepTests.The_Steps_Give_The_Same_Bits_Everywhere` (row S7.2) gives
another hash there. The scene of the robot calculates its pose with `Math.Acos` and `Math.Atan2`. The last bit of these functions can differ between systems.

## Goal

The test starts from a pose with the same bits on each system. Then its hash judges the calculation of the ground only.

## Scope

In: the pose of this one test. Out: the calculation of the ground, and each other test.

## Acceptance criteria

- [x] The pose is a round number of 1e-9 rad, and the hash is new.
- [ ] The run of `main` after the merge passes this test on macOS.

## Progress

- 2026-12-25: opened.
- 2026-12-25: the pose is rounded. One last bit in one `Math.Acos` gives the hash of macOS, so the cause is proved on Windows.

## Outcome

Status: Done · the commit that closes this task · v0.717

The second criterion stays open until the next complete run of `main`. The session that reads this run looks at the macOS job.

## Method

Mechanical: 729 poses, each function result moved by one last bit. Six of them give the hash of macOS, and no change gives the old one.
Judgement:  none.
Weakest:    no Mac ran the new hash before the merge.
Self-review: the programmer read the diff. It changes one test and no calculation, so no other agent reads it (ADR-0614).
