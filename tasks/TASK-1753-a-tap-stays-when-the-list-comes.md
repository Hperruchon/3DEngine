---
id: 1753
title: A tap is not lost when the list of the checks comes at the same time
status: Done
phase: P0.559
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0884]
writes:
  create:
    - tasks/TASK-1753-a-tap-stays-when-the-list-comes.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - Client.App/Window/CheckList.cs
  forbid:
    - Design.*/**
---

# TASK-1753 — A tap is not lost when the list of the checks comes at the same time

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

GitHub found on v0.900 that a tap on « Équilibre » opened nothing. The open list took the focus of the window, and that ended the press.

## Acceptance criteria

- [x] The list waits for the end of a press before it takes the focus.
- [x] `FloorToolTests` passes 200 times on one or two processors. Before the change it failed at least 9 times in 240.

## Progress

- 2026-12-27 · The harness repeated the test on few processors, then the repetition left the code.
- 2026-12-27 · Limit: the test sees this fault only when the answer comes in the tap. `SaveNotice` takes the focus in the same way, and nobody saw a fault there.

## Outcome

Status: Done · the commit that closes this task · v0.901

## Method

Self-review: the diff of the one file was read again.
