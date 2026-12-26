---
id: 1707
title: One place for the common procedure
status: Done
phase: P0.538
opened: 2026-12-26
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1707-one-place-for-the-common-procedure.md
  modify:
    - CLAUDE.md
    - docs/design/lane/order.template.md
    - docs/design/order.md
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - tasks/TASK-1707-one-place-for-the-common-procedure.md
  forbid:
    - Design.Contracts/**
    - docs/reviews/**
---

# TASK-1707 — One place for the common procedure

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The owner asks on 2026-12-26 for a lower cost of the development. The common procedure has one place, `docs/design/order.md`, section 2. `CLAUDE.md` keeps the invariants, the decisions of the owner and a short start for each role.

## Acceptance criteria

- [x] A scheduled session runs `due` one time and never `take`.
- [x] Section 2 says how an agent verifies the lane before a commit.
- [x] One sequence of checks, in one place.
- [x] One person closes with `close.js`, with no `lane.js done` after it.
- [x] Five finished lines of the plan leave. `check.js` finds no fault.

## Progress

- 2026-12-26 · The audit is of v0.846. The owner gave the list of the corrections.

## Outcome

Status: Done · the commit that closes this task · v0.849

## Method

Self-review: the diff was read before the commit. Each rule that left `CLAUDE.md` is in section 2 of the order. No other agent reviewed it, because it changes no calculation, no gap and no saved file.
