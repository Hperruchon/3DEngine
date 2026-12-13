---
id: 0548
title: The codebase review of 2026-12-13 is a record
status: Done
phase: governance
opened: 2026-12-13
depends-on: [0547]
governed-by: []
writes:
  create:
    - tasks/TASK-0548-codebase-review-2026-12-13.md
    - docs/reviews/2026-12-13-codebase-review.md
  modify:
    - tasks/TASK-0548-codebase-review-2026-12-13.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - docs/register.md
    - tasks/TASK-0523-the-constraints-of-an-assembly-and-the-context-of-the-person.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0548 — The codebase review of 2026-12-13 is a record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Fifteen product milestones follow v0.513, the version that the review of 2026-12-06 examined. The last of them is P18
(TASK-0547, v0.531). So the next product milestone, P11d2, needs a review first (`docs/templates.md`, section 7). On
2026-12-13 the owner said "Start the review".

## Goal

A review of the code at the merge of P18 is in `docs/reviews/`, in the form of `docs/templates.md`, section 7.

## Scope (in)

1. `docs/reviews/2026-12-13-codebase-review.md`.
2. The line of this review in the list "Shipped" of the roadmap, and a line in the history of the order.

## Scope (out)

- A correction of a finding. A medium or low finding gets no task of its own (`docs/templates.md`, section 7); a task that
  changes its file corrects it.
- A new register entry and an ADR. The task corrects three false statements that the review found: the status of
  TASK-0523, the section of R-0098 and the hash in R-0090.

## Acceptance criteria

- [x] Each finding of the review has its place and its evidence, and the session read each finding of the agents in the code.
- [x] The measures use the method of the last review.
- [x] `CodebaseReviewGateTests`, `dotnet test`, the write-set check and `eng/repo-gates` pass; continuous integration passes on
      the branch and on `main` after the merge.

## Outcome

Status: Done · commit (the merge of the branch review-2026-12-13) · v0.532

## Method

Mechanical: the measures, from the script `measures.js` of the last review, which gives its values at `299e19f8`; the list of
            the previous findings, copied by a script, with a new state for each finding that was open and a line for each
            finding of the last review.
Judgement:  the severity of each finding. Four agents examined the range `299e19f8..dbf61c82` and changed no file; the session
            read each finding at its lines and ran the four probes of E271 and E272 again in the copy of reviewer A. E271 is high
            because a normal union of two members of a rigid group breaks the rule of one parent.
Weakest:    V242 is by reading only; nobody timed the window. The probes ran outside the repository. Reviewer C ran
            `sed -i` on a scratch file of the session outside the repository; no file of the repository changed.
Self-review: the session read the review against each report of the agents and each finding at its lines, the measures
            against the last review, and the counts of the open findings against the lists of the table.

## Progress

- 2026-12-13: opened after the merge of P18 (v0.531), before P11d2. The review, the roadmap, the three corrections and ledger entry v0.532. Closed at v0.532.
