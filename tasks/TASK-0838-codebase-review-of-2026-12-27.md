---
id: 838
title: The codebase review of 2026-12-27 is a record
status: Active
phase: P0.552
opened: 2026-12-27
depends-on: []
governed-by: [0288, 0293]
writes:
  create:
    - tasks/TASK-0838-codebase-review-of-2026-12-27.md
    - docs/reviews/2026-12-27-codebase-review.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - docs/limits.md
    - docs/fr/ce-que-l-app-sait-faire.md
  delete: []
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-0838 — The codebase review of 2026-12-27 is a record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Twenty-five entries of product rows follow v0.836, which the last review examined. `docs/design/order.md`, section 6, asks for a review
at 23, because the other lanes add rows while it runs.

## Goal

`docs/reviews/2026-12-27-codebase-review.md` gives the state of the code at v0.881, and each finding that is open.

## Scope (in)

- The review of `958e9913..320d9e11`, with the state of each finding that was open.
- The two pages that count the commands and the queries, if their numbers are false.

## Scope (out)

- Each correction of the code.

## Acceptance criteria

- [ ] Each open finding of the last review has a line with its evidence.
- [ ] The record says what the review read when it found no fault, and what it did not read.

## Progress

- 2026-12-27: the row is open.
- 2026-12-27: two agents read the range by risk, and one ran the case of E309. The record is written.
