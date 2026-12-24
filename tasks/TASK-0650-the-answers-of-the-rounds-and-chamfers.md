---
id: 0650
title: The expected answers of the rounds and the chamfers
status: Active
phase: B3.0
opened: 2026-12-25
depends-on: [0644]
governed-by: []
writes:
  create:
    - tasks/TASK-0650-the-answers-of-the-rounds-and-chamfers.md
    - Engine.Tests/Rounds/Cases/**
  modify:
    - tasks/TASK-0650-the-answers-of-the-rounds-and-chamfers.md
    - Engine.Tests/Rounds/Cases/**
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
---

# TASK-0650 — The expected answers of the rounds and the chamfers

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B3.0 of `docs/design/order.md`. Another agent writes the code of B3.1 to B3.4 later. It must meet these answers and it cannot
change them. The source is `docs/design/annex.md`, section 7.

## Goal

Each case of milestone 3 has its answer and its calculation in `Engine.Tests/Rounds/Cases/`.

## Scope (in)

The cases of a chamfer, of a round, of the corners, of the edits and of the refusals. One JSON file for each group.

## Scope (out)

- The code, the tests that read the cases, and the names of new commands.
- The largest radius on box 1 (`docs/design/objects.md`, section 4.1): it needs the wall check and box 1 of B5.
- The wall of 1.586 mm of a hollow part: row B4.0.

## Acceptance criteria

- [ ] Each number has its formula and its numbers beside it.
- [ ] A second agent calculates 50, 57.942, 58.283 and 178,568.28 mm³ again, and each other number.
- [ ] Each case names a planted error that a wrong program would give.
- [ ] Each reading of an unclear sentence is written in its case.

## Progress

- 2026-12-25: opened on the branch `b3-0-answers`.
