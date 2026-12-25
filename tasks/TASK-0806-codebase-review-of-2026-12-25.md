---
id: 0806
title: The codebase review of 2026-12-25 is a record
status: Active
phase: P0.500
opened: 2026-12-25
depends-on: []
governed-by: []
writes:
  create:
    - tasks/TASK-0806-codebase-review-of-2026-12-25.md
    - docs/reviews/2026-12-25-codebase-review.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-0806 — The codebase review of 2026-12-25 is a record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The review gate is red when more than 15 product rows follow the last review. `docs/design/order.md`, section 6, says to start the review at 9 rows. Twelve rows
followed it when this task started, and four lanes add more.

## Goal

`docs/reviews/2026-12-25-codebase-review.md` gives the state of the code at v0.667, and each finding that is open.

## Scope (in)

- The review, with the state of each finding that was open.
- The doubled lines of two lists (T221), and two false sentences of `docs/limits.md` (T227).

## Scope (out)

- Each correction of the code. The review gives the order of the repairs.

## Acceptance criteria

- [x] Each finding that was open has a line with its evidence.
- [x] Each new finding has a place, an example, an evidence and a correction.

## Progress

- 2026-12-25: four readers examined `b096d4e7`. The session read the lines of the five high findings again, and each one is true.
- 2026-12-25: `main` at v0.669 is in the branch. The ledger and the roadmap had a conflict, and each one keeps the text of the two sides.
- 2026-12-25: the task is done.

## Outcome
Status: Done · the commit that closes this task · v0.670

## Method
Mechanical: the measures, with the methods of the last review.
Judgement:  the readers looked for faults between two changes, because each change had its own review. The review names only the 26 findings that were
open, because `git show` gives each closed one.
Weakest:    the readers ran no phone. V251, V252 and V253 rest on programs that use the built assemblies and on the code of the phone host.
Self-review: four agents that did not write the code gave the findings. Two of them found E278 apart, and two found V251 apart. The session read the lines of
each high finding again before it wrote them.
