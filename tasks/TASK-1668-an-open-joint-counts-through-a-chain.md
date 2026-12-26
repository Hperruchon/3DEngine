---
id: 1668
title: An open joint counts through each chain of joints
status: Done
phase: P0.529
opened: 2026-12-26
depends-on: [686]
governed-by: [0193, 0299, 0311]
writes:
  create:
    - tasks/TASK-1668-an-open-joint-counts-through-a-chain.md
    - Design.Core/Queries/OpenJoints.cs
  modify:
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Tests/Fits/LockTurnTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0311-a-lock-on-turning-is-judged-side-by-side-and-an-open-joint-has-no-word.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - eng/test-floor.txt
  delete: []
  forbid: []
---

# TASK-1668 — An open joint counts through each chain of joints

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context and goal

`CheckFits` knew an open joint only between its two bodies, so a joint through a third body hid an overlap (R-0503). Now it follows each chain.

## Acceptance criteria

- [x] One open joint of a chain of one, two or three joints gives "not verified", and `CheckMaking` gives no "good".
- [x] A closed chain, and an open joint that does not move the two bodies against each other, keep the word.

## Outcome

Status: Done · the commit that closes this task · v0.793

## Method

Mechanical: the set of pairs becomes `OpenJoints`.
Judgement:  a body that no joint places is on the ground. In a loop of joints, one open joint takes the word away.
Weakest:    two open joints that cancel each other also take the word away. A planar joint from two faces does it too, because its record keeps no start.
Self-review: I read the diff. A judge follows each way link by link on 400 small designs with loops. Two planted faults of two made a test fail.

## Progress

- 2026-12-26: opened on the branch `p0-529-chain`, and the rule and its tests are written.
- 2026-12-26: the review found one false "good": the joints of an excluded body were left out. Corrected, with three test cases.
