---
id: 0817
title: A test of the kept results changes only the angle of its order
status: Done
phase: P0.511
opened: 2026-12-26
depends-on: []
governed-by: [0275, 0288, 0289, 0290, 0291, 0292]
writes:
  create:
    - tasks/TASK-0817-a-test-changes-only-the-angle-of-its-order.md
  modify:
    - tasks/TASK-0817-a-test-changes-only-the-angle-of-its-order.md
    - Design.Tests/Mechanics/MotionInputsTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Mechanics/**
    - Design.Core/**
---

# TASK-0817 — A test of the kept results changes only the angle of its order

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The quick check of TASK-0816 failed one time in `MotionInputsTests` (row S3.5), and passed one time with the same code. The message was "the project has no joint",
with an identifier that the test did not make. Each failure had "31" where the identifier of the joint had "30".

## Goal

The test gives the same result with each random identifier.

## Scope

In: the one line that changes the angle. Out: the program, and each other test.

## Acceptance criteria

- [x] The test changes the angle with its quotation marks, so it cannot change an identifier.

## Progress

- 2026-12-26: opened, repaired.

## Outcome

Status: Done · the commit that closes this task · v0.733

## Method

Mechanical: the test failed 2 times in 8 runs before the repair, and 0 times in 24 runs after it. A random identifier holds a "30" about one time in ten.
Judgement:  none.
Weakest:    the failure is random, so runs alone do not prove the repair. The message with the changed identifier does.
Self-review: the programmer read the diff. It changes one line of a test and no calculation, so no other agent reads it (ADR-0614).
