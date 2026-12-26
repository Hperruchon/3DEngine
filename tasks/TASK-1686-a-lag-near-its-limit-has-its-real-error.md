---
id: 1686
title: A lag near its limit has its real error
status: Done
phase: P0.532
opened: 2026-12-26
depends-on: [1677]
governed-by: [0289, 0408, 0605, 0815, 0824]
writes:
  create:
    - tasks/TASK-1686-a-lag-near-its-limit-has-its-real-error.md
  modify:
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Mechanics/Motion/SettledMotion.cs
    - Design.Mechanics/Motors/FollowedOrder.cs
    - Design.Tests/Mechanics/**
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

# TASK-1686 — A lag near its limit has its real error

## Goal

Finding E307: the last calculation of a motion can have an error above its margin. So a word near the limit can be wrong.

## Scope

- The cause: a late motor starts to brake at the limit of a step. Half steps have the same instants, so the last change is small and the lag is false.
- Two small changes in a row do not help: the known machine has five, and then its lag moves by 1.6 margins.
- `SettledMotion` makes one more run, with 11/32 of the steps, when a number is above its margin. Its steps do not have the same instants.
- `FollowedOrder` leaves to a limit the largest of three: 10 times the last change, 5 times the gap to that run, 2 margins.
- `CheckMotion` shows this distance, "estimated error of these lags", in place of the last change.
- R-0702 (two stops in turn) does not change: it has another cause.

## Acceptance

1. The known machine has "depends" on the two sides of its limit, and "refused" far below it.
2. The machine with the opposite error has "depends" between its calculated lag and its real lag. A late motor never has "good".
3. The check of a motor with room does not become less strict.

## Progress

- 2026-12-26: 700 random machines against 16 times more steps. 12 of 650 had an error above 2 margins, the largest 60. With the new rule, 1 stays outside (an arm 80 degrees late, false by 0.3 degree).
- 2026-12-26: the reviewer searched wider: 25 of 7913 stay outside, all with a motor above its limit. No false "good" is possible. R-0710 holds the rest, and two of his arms are test cases.
- 2026-12-26: 531 machines, the same words before and after. The time goes from 5.6 s to 6.3 s (release build, the best of 5).

## Outcome

Status: Done · the commit that closes this task · v0.823

## Method

Planted: no other run and no floor in the error. The two new tests fail.
Three older tests used a margin as large as the limit or the lag, and "refused" was no longer sure there. They have a smaller margin.
Self-review: a larger error makes the check with no limit easier, so `CheckMotion` also asks for a lag that is only a rounding (finding of the reviewer: the smallest gap was too wide).
