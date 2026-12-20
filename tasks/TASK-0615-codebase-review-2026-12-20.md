---
id: 0615
title: The codebase review of 2026-12-20 is a record
status: Done
phase: governance
opened: 2026-12-20
depends-on: [0614]
governed-by: []
writes:
  create:
    - tasks/TASK-0615-codebase-review-2026-12-20.md
    - docs/reviews/2026-12-20-codebase-review.md
  modify:
    - tasks/TASK-0615-codebase-review-2026-12-20.md
    - tasks/TASK-0614-some-tests-run-on-linux-only.md
    - docs/register.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0615 — The codebase review of 2026-12-20 is a record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Thirteen ledger entries (v0.586 to v0.598) follow v0.585, the version that the review of 2026-12-19 (b) examined. `CLAUDE.md`
makes a review due when more than twelve entries follow the last review, so the next entry needs one. The owner answered six
questions on 2026-12-20; this review records the four that have no task yet.

## Goal

A review of the code at the merge of P0.247 is in `docs/reviews/`, in the form of `docs/templates.md`, section 7.

## Scope (in)

1. `docs/reviews/2026-12-20-codebase-review.md`.
2. The answers of the owner for E13, E19 and E21 in R-0028 and R-0033.
3. The line of this review in the list "Shipped" of the roadmap.

## Scope (out)

- The corrections of E275, E21, E13, E19 and V250. Each one gets a task of its own.

## Acceptance criteria

- [x] Each finding of the previous review has a line with its state and its evidence, and T220 of that review has its line.
- [x] The measures use the method of the last review.
- [x] `CodebaseReviewGateTests`, `dotnet test`, the write-set check and `eng/repo-gates` pass; continuous integration passes on
      the branch.

## Outcome

Status: Done · v0.599

## Method

Mechanical: the measures, from the script of the last review; the list of the previous findings, from a script that keeps each
            line, writes the state of each finding that a task of the range fixed or that the owner answered, and keeps "no
            change" for each other open finding.
Judgement:  V250 and its severity (low: the test proves the new engine, and only the run on a device is missing).
Weakest:    one session wrote the review alone, and it reviewed its own code of the range. No probe of the window ran.
Self-review: the session read the review against the diff of the range and the counts of the open findings against the lists
            of the table; it found the wrong count of the low findings in the entries v0.592 to v0.598.

## Progress

- 2026-12-20: opened after P0.247. The review, two progress lines of the register, and ledger entry v0.599. Records the green
  run of TASK-0614. Closed at v0.599.
- 2026-12-20: run 50559738980 of the branch (`0ff8c67d`) passed on each job at attempt 1, and run 50560406271 of the merge
  `c60be715` on `main` passed. Entry v0.600 records them.
