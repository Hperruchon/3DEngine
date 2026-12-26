---
id: 1696
title: The fifth codebase review of 2026-12-26 is a record
status: Done
phase: P0.533
opened: 2026-12-26
depends-on: []
governed-by: [0288, 0293]
writes:
  create:
    - tasks/TASK-1696-codebase-review-of-2026-12-26-e.md
    - docs/reviews/2026-12-26-e-codebase-review.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/fr/ce-que-l-app-sait-faire.md
  delete: []
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1696 — The fifth codebase review of 2026-12-26 is a record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A codebase review follows each group of product rows (`docs/design/order.md`, section 5.1).

## Goal

`docs/reviews/2026-12-26-e-codebase-review.md` gives the state of the code at v0.836, and each finding that is open.

## Scope (in)

- The review of `92939fea..958e9913`, with the state of each finding that was open.
- The two pages that count the commands and the queries: their numbers were false.

## Scope (out)

- Each correction of the code.

## Acceptance criteria

- [x] Each open finding of the last review has a line with its evidence.
- [x] The record says what the review read when it found no fault, and what it did not read.

## Progress

- 2026-12-26: one agent read the range by risk, ran two cases and wrote the record.

## Outcome
Status: Done · the commit that closes this task · v0.838

## Method
Mechanical: the measures, with the methods of the last review. A script counted the commands and the queries.
Judgement:  E308 is medium: its limit is written in ADR-0315, but the card does not tell it.
Weakest:    most states are read and not run. A tongue with a union is not tested.
Self-review: the agent read the diff again. The row has no other reviewer, because it changes no code.
