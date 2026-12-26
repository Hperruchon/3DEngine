---
id: 0822
title: The marks of two joints in a test are no part of an identifier
status: Done
phase: P0.517
opened: 2026-12-26
depends-on: []
governed-by: []
writes:
  create:
    - tasks/TASK-0822-the-marks-of-two-joints.md
  modify:
    - Design.Tests/Mechanics/CheckMotionTests.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
  delete: []
  forbid:
    - Design.Core/**
    - Design.Mechanics/**
---

# TASK-0822 — The marks of two joints in a test are no part of an identifier

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`A_Contact_Between_Two_Equal_Places_Is_Seen` failed one time in the quick check of S4.2, with `E-MOTION-ORDER-INVALID`. The test replaces the text
`joint:1` with the first identifier, and then `joint:2` with the second one. When the first identifier starts with 2, the second replacement damages it.
An identifier is random, so the test fails in 1 run of 16 on each system.

## Goal

The test gives the same result with each identifier.

## Scope (in)

- The two marks of one test.

## Scope (out)

- The calculation of the motion. The fault was in the test only.

## Acceptance criteria

- [x] The two marks hold a character that no identifier has.
- [x] The quick check passes.

## Progress

- 2026-12-26: the message of the failure shows the two identifiers in one text, and the marks are changed.

## Outcome
Status: Done · the commit that closes this task · v0.760

## Method
Mechanical: the two marks.
Judgement:  no test for the test. The mark `@` cannot be in an identifier.
Weakest:    the search for the same form in the other tests was by text.
Self-review: read again. No other reviewer, because no calculation changes.
