---
id: 0646
title: Four lanes work at the same time, two for each list of rows
status: Active
phase: P0.294
opened: 2026-12-24
depends-on: [0642, 0644]
governed-by: [0173, 0275, 0289, 0291]
writes:
  create:
    - tasks/TASK-0646-four-lanes.md
    - docs/adr/0291-four-lanes-two-for-each-list.md
  modify:
    - tasks/TASK-0646-four-lanes.md
    - CLAUDE.md
    - Engine.Tests/Pipeline/LaneToolTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0289-the-go-of-the-owner-and-the-rules-of-the-run.md
    - docs/adr/0291-four-lanes-two-for-each-list.md
    - docs/adr/README.md
    - docs/design/annex.md
    - docs/design/lane/check.js
    - docs/design/lane/order.template.md
    - docs/design/lane/packages-b.js
    - docs/design/lane/packages-s.js
    - docs/design/lane/render.js
    - docs/design/order.md
    - docs/design/registry.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - docs/templates.md
    - eng/lane/lane.js
    - eng/lane/store.js
    - eng/test-floor.txt
  forbid:
    - Engine.Core/**
    - Engine.Contracts/**
---

# TASK-0646 — Four lanes work at the same time, two for each list of rows

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner found the work slow for the resources that he has. On 2026-12-24 he asked for four lanes: « 4 files ».

## Goal

Four sessions take rows at the same time, and no two of them take one row, one folder or one shared file.

## Scope

In: the lanes B2 and S2 in the tool, the play of the four lanes in `check.js`, the rules and the numbers of each lane in the order.

Out: the two new scheduled tasks and the two worktrees. They are settings of the PC, and a session makes them after the merge.

## Acceptance criteria

- [x] Two lanes of one list take two different rows, and each rule on the needs, the shared files and the folder holds for four lanes.
- [x] The play of the real rows with four lanes ends with no blocked row.
- [x] The order gives the numbers of each lane and the date of the two new lanes.

## Outcome

See the ledger entry v0.630.

## Method

A test for each rule of ADR-0291, and a planted fault for each test.

Self-review: another agent reviewed the first commit, drove the real tool through the 338 rows and planted 15 faults. It gave 9
findings, and each one is corrected. The two worst: the tool saw the preparations of the two lists as one block, so lane B left its
own preparations for later, and a review of the code started so late that its gate stopped each lane. 11 of its 15 faults made no
test fail. The new tests see them: 20 planted faults of 20 made a test fail. An old tool in an old worktree does not know the lanes
B2 and S2: the tool now stops until the worktree takes `main`. The same agent then checked the corrections and drove the real tool
through the 338 rows four times with no fault. It found two wrong texts, which are corrected: the groups of the visits put a stop
beside the stop that it waits for, and the message that the owner accepted had a changed number.

## Progress

- 2026-12-24: opened on the branch `p0294-four-lanes`.
- 2026-12-24: two reviews by another agent, and each finding is corrected. Done at v0.630.
