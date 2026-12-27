---
id: 1717
title: The end of the ribs, the repeats and the mirrors
status: Active
phase: B6.8
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0316, 0606, 0614, 0617, 0824]
writes:
  create:
    - tasks/TASK-1717-end-of-ribs.md
    - Design.Tests/Scenarios/RibsSetTests.cs
  modify:
    - docs/**
    - tasks/TASK-1717-end-of-ribs.md
    - Design.Tests/Scenarios/**
    - eng/scenario-run/**
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1717 — The end of the ribs, the repeats and the mirrors

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row B6.8. A fresh agent judges the ribs, the repeats and the mirrors with ten faulty parts and five good parts of its own.

## Scope (out)

- A correction of the product code. The ribs along an outline and around an axis (row B6.7, skipped).

## Acceptance criteria

- [ ] Ten faulty parts: zero "good".
- [ ] The good parts are accepted, and one of them has 72 ribs. Its time is measured.
- [ ] The good parts are the same after undo, redo, save and open (REP-15).
- [ ] The five tasks of the mock-up: each one has a test, or this file says why not.

## Method

- The answers come from the design sheet and from a calculation by hand. The agent did not read the code of the checks or the expected words of the old cases.
- The first commit of this task freezes the answers. No run came before it.

Self-review: to do at the end.

## Outcome

Status: Active
