---
id: 0810
title: The second codebase review of 2026-12-25 is a record
status: Done
phase: P0.503
opened: 2026-12-25
depends-on: []
governed-by: [0288]
writes:
  create:
    - tasks/TASK-0810-codebase-review-of-2026-12-25-b.md
    - docs/reviews/2026-12-25-b-codebase-review.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-0810 — The second codebase review of 2026-12-25 is a record

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The review gate is red when more than 15 product rows follow the last review. `docs/design/order.md`, section 6, says to start the review at 9 rows. Eleven rows
followed v0.667 when this task started, and five more are open in the other lanes.

## Goal

`docs/reviews/2026-12-25-b-codebase-review.md` gives the state of the code at v0.682, and each finding that is open.

## Scope (in)

- The review, with the state of each finding that was open.
- The false sentences and the doubled lines of the documents in `writes`.

## Scope (out)

- Each correction of the code. The review gives the order of the repairs.

## Acceptance criteria

- [x] Each finding that was open has a line with its evidence.
- [x] Each new finding has a place, an example, an evidence and a correction.

## Progress

- 2026-12-25: four readers examined `fd40f981`. The session read the lines of the high finding and of each medium one again.
- 2026-12-25: the list of the choices for the owner had three old rows beside their new ones (T221), so this file is in `writes`.
- 2026-12-25: another agent read the record. Its 2 medium and 3 low findings are corrected.
- 2026-12-25: `main` at v0.684 is in the branch. The page of the owner had a conflict. Its old row left, and two sentences that a merge had dropped are back.

## Outcome
Status: Done · the commit that closes this task · v0.685

## Method
Mechanical: the measures, with the methods of the last review.
Judgement:  E290 is high, because the word "pass" is false for two parts that touch. E294 is medium, because no program calls these functions yet.
Weakest:    the readers ran no phone, and nobody ran `eng/long-cases`.
Self-review: an agent that did not write this record read it. It counted the findings, calculated E290 with its own program, and found 2 medium and 3 low
faults in the pages. All are corrected. No second look: no finding was critical or high.
