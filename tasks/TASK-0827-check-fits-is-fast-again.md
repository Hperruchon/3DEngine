---
id: 0827
title: CheckFits takes the same time as before P0.519, with the same words
status: Done
phase: P0.528
opened: 2026-12-26
depends-on: [1650]
governed-by: [0289, 0290, 0299, 0614, 0824]
writes:
  create:
    - tasks/TASK-0827-check-fits-is-fast-again.md
  modify:
    - tasks/TASK-0827-check-fits-is-fast-again.md
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/TrueRoundSpace.cs
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/**
---

# TASK-0827 — CheckFits takes the same time as before P0.519, with the same words

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The run 51932101927 of `main` at v0.781 is red. `ObjectFileTests` ran longer than the limit of 2 minutes on Windows and on Linux. Since P0.519 (ADR-0299 item 6.2) `CheckFits` looks at each round face
between two flat faces to its end. On the hinge box, one check took 29 s in place of 4 s.

## Goal

`main` is green again, and each word stays.

## Scope (in)

- Each flat face is prepared one time for each body, and not one time for each facet.
- A box test with normal numbers comes before the exact one. It only leaves out pairs that the exact test leaves out too.
- The space of the true surface comes before the exact distance. The two answers must both be yes, so their order changes no word.

## Scope (out)

- Each change of a word.

## Acceptance criteria

- [x] One check of the hinge box takes less than 6 s on the PC.
- [x] No expected word changes.

## Progress

- 2026-12-26: Measured on the PC, with other programs at work: 28.9 s before the repair, 4.4 s after it. The whole test took 100 s, and it takes 48 s.

## Outcome

Status: Done · the commit that closes this task · v0.783

## Method

- Mechanical: the 287 tests of the fits and the two object files. No expected answer changed.
- Weakest: the time was measured while other programs worked on the PC.

Self-review: another agent read the change and accepts it. It found two low points, and the two comments are corrected: one was at a wrong place, and one did not give the limit of the quick box
test, which is 4e9 mm.
