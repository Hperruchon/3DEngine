---
id: 0495
title: The third codebase review of 2026-11-28 is a record
status: Done
phase: governance
opened: 2026-11-28
depends-on: [0494]
governed-by: []
writes:
  create:
    - tasks/TASK-0495-codebase-review-2026-11-28-c.md
    - docs/reviews/2026-11-28-c-codebase-review.md
    - tasks/TASK-0498-the-findings-of-the-review-of-2026-11-28-c.md
  modify:
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0495 — The third codebase review of 2026-11-28 is a record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Four product milestones (P11b, K12a, K12b and P14) follow v0.470, the version that the review of 2026-11-28 (b) examined. So the
next product milestone needs a review first (`docs/templates.md`, section 7). The owner answered "Yes, review now" on 2026-11-28.
Two lanes of the owner, K23 and R23, wait on their branches for this review.

## Goal

A review of the code at the merge of P14 (v0.477) is in `docs/reviews/`, and a task holds each new finding in the order of
section 7.

## Scope (in)

1. `docs/reviews/2026-11-28-c-codebase-review.md`, in the form of `docs/templates.md`, section 7.
2. TASK-0498 (P0.203) for the two medium and four low findings, and T207, after the next product phase.
3. The roadmap row of P0.203, its place in the order, and the line of this review in the list "Shipped".

## Scope (out)

- A correction of a finding: TASK-0498 holds them.
- The answer to Q1: the first commit of TASK-0498 records it (section 7).
- A register entry: no finding needs one, because TASK-0498 holds each finding. The register holds 11 open entries of 15.
- An ADR: the next free number stays ADR-0198, which the engine lane holds for K23.

## Acceptance criteria

- [x] Each finding of the review has its place and its evidence, and the session read each finding of the agents in the code.
- [x] The measures use the method of the last review.
- [x] `CodebaseReviewGateTests`, `dotnet test`, the write-set check and `eng/repo-gates` pass; continuous integration passes on
      the branch and on `main` after the merge.

## Outcome

Status: Done · commit (the merge of the branch review-2026-11-28-c) · v0.478

## Method

Mechanical: the measures, from the script `measures.js` of the last review; the list of the previous findings, copied by a script
            with new lines for E6, E13, E17, E19, E21 and E24, and a line for each finding of the last review.
Judgement:  the severity of each finding. Two agents examined the range `f75ee752..499a7e12` and changed no file; the session
            read each finding at its lines. The probes ran outside the repository: a console project for P11b and P0.201, and
            tests in a copy of the tree from `git archive` for K12 and P14.
Weakest:    the HTTP status of the route for E256 and the behaviour of Windows 10 for E260 are not verified. The probes ran
            outside the repository, so P0.203 must add each as a test.

## Progress

- 2026-11-28: opened after the answer "Yes, review now" of the owner, after the merge of P14 (v0.477). The review, TASK-0498, the
  row P0.203, and ledger entry v0.478.
- 2026-11-29: run 46199268936 of `6c17226b` passed on each job. Closed at v0.478.
