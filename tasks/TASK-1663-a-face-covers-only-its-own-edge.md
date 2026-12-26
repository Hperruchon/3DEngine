---
id: 1663
title: A face covers only an edge that is on its plane
status: Done
phase: P0.527
opened: 2026-12-26
depends-on: [1650]
governed-by: [0298, 0299]
writes:
  create:
    - tasks/TASK-1663-a-face-covers-only-its-own-edge.md
  modify:
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/TrueRoundSpace.cs
    - Design.Tests/Fits/CheckFitsTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - eng/test-floor.txt
  delete: []
  forbid: []
---

# TASK-1663 — A face covers only an edge that is on its plane

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`TrueRoundSpace` stops a true round surface at a flat face that covers an edge. It also accepted a polygon of the same name on another parallel plane.

## Goal

Only a polygon whose plane has the edge covers it.

## Acceptance criteria

- [x] A polygon on another plane does not make the space smaller, and the test fails without the rule.

## Outcome

Status: Done · the commit that closes this task · v0.789

## Method

Mechanical: one comment of `CheckFits` goes back above its class.
Judgement:  the rule can only take a "good" away.
Weakest:    no shape is known where the old rule gave a false "good": the test holds the space itself, not a check of two bodies.
Self-review: I read the diff of the two files. The test fails without the rule at height 15, and height 10 passes before and after.

## Progress

- 2026-12-26: opened on the branch `p0-527-slow`, and the rule and its test are written.
