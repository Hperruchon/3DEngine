---
id: 0652
title: Five rules make the run fast and stop work that is done two times
status: Active
phase: P0.296
opened: 2026-12-25
depends-on: [0646]
governed-by: [0289, 0291]
writes:
  create:
    - tasks/TASK-0652-five-rules-to-be-fast.md
  modify:
    - tasks/TASK-0652-five-rules-to-be-fast.md
    - tasks/TASK-0645-no-slow-tests.md
    - Engine.Tests/Pipeline/LaneToolTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0291-four-lanes-two-for-each-list.md
    - docs/design/lane/order.template.md
    - docs/design/order.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/lane/lane.js
    - eng/test-floor.txt
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0652 — Five rules make the run fast and stop work that is done two times

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-25 the owner asked: « comment on fait pour etre rapide, faire beaucoup et eviter les taches redondante ». He then said
« oui » to four rules, with one change: two agents calculate the answers only where no other program judges them. He added a fifth one:
no task and no check that is not strictly necessary.

## Goal

A new session reads the five rules in the order of the run, and the tool holds the one that it can hold.

## Scope

In: `docs/design/order.md`, section 2, ADR-0291, and the limit of the tool for the answers of a far block.

Out: the review of each change by another agent before its merge. It stays.

## Acceptance criteria

- [x] `order.md` gives the five rules, and the steps 8 and 12 agree with them.
- [x] `lane.js next` and `lane.js start` refuse the answers of a block that is not one of the first three with work.

## Outcome

See the ledger entry v0.636.

## Method

- Self-review: another agent reviewed the change one time and played the real rows. 1 high, 2 medium and 1 low finding, all corrected:
  blocks that cannot move kept the three near places, two steps disagreed with rule 5, some answers were in no group, and answers
  that wait in a branch were refused.

## Progress

- 2026-12-25: opened on the branch `p0296-four-speed-rules`.
- 2026-12-25: `main` at v0.634 is in the branch, and the review is corrected.
