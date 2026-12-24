---
id: 0642
title: Two scheduled tasks of the Claude app start the lanes again
status: Done
phase: P0.291
opened: 2026-12-24
depends-on: [0641]
governed-by: [0173, 0275, 0289]
writes:
  create:
    - tasks/TASK-0642-the-claude-app-starts-the-lanes-again.md
  modify:
    - tasks/TASK-0642-the-claude-app-starts-the-lanes-again.md
    - tasks/TASK-0640-rules-and-tools-of-the-run.md
    - tasks/TASK-0641-a-gate-does-not-read-other-worktrees.md
    - Engine.Tests/Pipeline/LaneToolTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0289-the-go-of-the-owner-and-the-rules-of-the-run.md
    - docs/design/lane/order.template.md
    - docs/design/lane/packages-b.js
    - docs/design/order.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - docs/templates.md
    - eng/lane/lane.js
    - eng/lane/restart.js
    - eng/lane/store.js
    - eng/test-floor.txt
  forbid:
    - Engine.Core/**
    - Engine.Contracts/**
---

# TASK-0642 — Two scheduled tasks of the Claude app start the lanes again

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A look at the PC of the owner showed that a scheduled task of Windows cannot start a session: the program of Claude is not signed
in there, and the name of its folder changes at each update of the app. On 2026-12-24 the owner said yes to two scheduled tasks of
the Claude app (Q82).

## Goal

A session that a scheduled task starts knows with one command if it must work, and it then holds the lane.

## Scope

In: the command `lane.js due`, the removal of `eng/lane/restart.js` and of its tests, the texts on the restart, and the findings of
the review of another agent on the tool.

Out: the two scheduled tasks. They are settings of the PC, and a session makes them after the merge.

## Acceptance criteria

- [x] `lane.js due` takes a lane with no live session. It takes no lane that is alive.
- [x] A lane that waits gets one session each 24 hours, until a row is free or the owner answers.
- [x] No file names `restart.js` as a program that exists.
- [x] A row starts only when its needs are on main, and no row starts before P0.286 when P0.286 can start.
- [x] A lane works in one folder only, and the two lanes never work in the same folder.
- [x] The real tool plays the real rows to the end.

## Outcome

See the ledger entry v0.627.

## Method

A test of the tool runs it in a small Git repository with linked worktrees. The session holds the lane when `due` ends, so two sessions that start at the same time cannot both work. A planted fault for each
rule of the command made a test fail.

Self-review: the diff was read line by line, and three reviews by other agents gave 53 findings. The list `create` of TASK-0640 no longer names `restart.js`, because
`WriteSetGateTests` looks for each file of a Done task.

## Progress

- 2026-12-24: opened on the branch `p0290-old-worktrees`. Another agent gave 12 findings, and the task was active again for them. Three
  other agents gave 24 findings on the corrected tool, and three more tried to refute each one. The tool was written again. Two
  other agents gave 17 findings on it, and two more tried to refute each one.
- 2026-12-24: closed. Each finding is corrected, with one exception that the ledger names.
