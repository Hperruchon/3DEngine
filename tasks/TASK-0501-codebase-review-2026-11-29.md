---
id: 0501
title: The codebase review of 2026-11-29 is a record
status: Done
phase: governance
opened: 2026-11-29
depends-on: [0497]
governed-by: []
writes:
  create:
    - tasks/TASK-0501-codebase-review-2026-11-29.md
    - docs/reviews/2026-11-29-codebase-review.md
    - tasks/TASK-0502-the-findings-of-the-review-of-2026-11-29.md
  modify:
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Contracts/**
    - Engine.Kernel/**
    - Engine.Core/**
    - 3DEngine.App/**
---

# TASK-0501 — The codebase review of 2026-11-29 is a record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Four product milestones (K23, K13, K19 and R23) follow v0.477, the version that the review of 2026-11-28 (c) examined. So the
next product milestone needs a review first (`docs/templates.md`, section 7). The owner answered "Yes, review after R23" on
2026-11-29.

## Goal

A review of the code at the merge of R23 (v0.483) is in `docs/reviews/`, and a task holds each new finding in the order of
section 7.

## Scope (in)

1. `docs/reviews/2026-11-29-codebase-review.md`, in the form of `docs/templates.md`, section 7.
2. TASK-0502 (P0.204) for the two medium and ten low findings, and T207 and T208, after the next product phase.
3. The roadmap row of P0.204, its place in the order, and the line of this review in the list "Shipped".
4. A correction of the roadmap: the line of R23 in the list "Shipped" said that the envelope waits for K13, but K13 merged
   before R23.

## Scope (out)

- A correction of a finding: TASK-0502 holds them.
- The answers to Q1 and Q2: the first commit of TASK-0502 records them (section 7).
- A register entry: no finding needs one, because TASK-0502 holds each finding. The register holds 11 open entries of 15.
- An ADR: the next free number stays ADR-0202.

## Acceptance criteria

- [x] Each finding of the review has its place and its evidence, and the session read each finding of the agents in the code.
- [x] The measures use the method of the last review.
- [x] `CodebaseReviewGateTests`, `dotnet test`, the write-set check and `eng/repo-gates` pass; continuous integration passes on
      the branch and on `main` after the merge.

## Outcome

Status: Done · commit (the merge of the branch review-2026-11-29) · v0.484

## Method

Mechanical: the measures, from the script `measures.js` of the last review; the list of the previous findings, copied by a script
            with new lines for E19, E21, V15 and V29, and a line for each finding of the last review.
Judgement:  the severity of each finding. Three agents examined the range `499a7e12..d583b84a` and changed no file; the session
            read each finding at its lines. The probes ran as tests in a copy of the tree from `git archive 466f57b4`, outside the
            repository.
Weakest:    V242 is inferred from a read, because nobody ran the window; the cause of E263 is inferred from the code. The probes
            ran outside the repository, so P0.204 must add each as a test.

## Progress

- 2026-11-29: opened after the answer "Yes, review after R23" of the owner, after the merge of R23 (v0.483). The review,
  TASK-0502, the row P0.204, and ledger entry v0.484.
- 2026-11-29: run 46239715412 of `c8af9992` passed on each job. Closed at v0.484.
